namespace Markwardt.PixelSidescroller;

/// <summary>
/// Messages over UDP between a listener and those who connect to it, each sent reliably or sequenced on any
/// channel. Nothing happens except while it is polled.
/// </summary>
internal interface ITransport
{
    /// <summary>Gets the UDP port in use, or zero while closed.</summary>
    int Port { get; }

    /// <summary>Starts accepting connections, closing anything already open.</summary>
    /// <param name="port">The UDP port, or zero for any free one.</param>
    /// <param name="peers">The most connections held at once.</param>
    /// <returns>Whether the port could be opened.</returns>
    bool Listen(int port, int peers);

    /// <summary>Starts connecting to a listener, closing anything already open.</summary>
    /// <param name="address">Its address or host name.</param>
    /// <param name="port">Its UDP port.</param>
    /// <returns>Whether the attempt could be started; its outcome is reported by <see cref="Poll"/>.</returns>
    bool Connect(string address, int port);

    /// <summary>Queues a message.</summary>
    /// <param name="peer">The connection.</param>
    /// <param name="channel">The channel, each ordered on its own.</param>
    /// <param name="delivery">What is promised about it.</param>
    /// <param name="data">The message.</param>
    void Send(int peer, byte channel, Delivery delivery, ReadOnlyMemory<byte> data);

    /// <summary>Sends what is queued and gathers what has happened.</summary>
    /// <returns>The events, oldest first.</returns>
    IReadOnlyList<TransportEvent> Poll();

    /// <summary>Ends one connection once what is queued for it has been sent.</summary>
    /// <param name="peer">The connection.</param>
    void Disconnect(int peer);

    /// <summary>Ends every connection and releases the port.</summary>
    void Close();
}

/// <summary>An <see cref="ITransport"/> over the engine's ENet.</summary>
[Transient]
internal sealed class Transport : ITransport
{
    private readonly int channels = 255;
    private readonly Dictionary<int, ENetPacketPeer> peers = new();
    private readonly Dictionary<ulong, int> ids = new();
    private ENetConnection? connection;
    private int latest;

    /// <inheritdoc />
    public int Port => connection?.GetLocalPort() ?? 0;

    /// <inheritdoc />
    public bool Listen(int port, int peers)
    {
        Close();
        ENetConnection opened = new();
        if (opened.CreateHostBound("*", port, peers, channels) != Error.Ok)
        {
            return false;
        }

        Use(opened);
        return true;
    }

    /// <inheritdoc />
    public bool Connect(string address, int port)
    {
        Close();
        ENetConnection opened = new();
        if (opened.CreateHost(1, channels) != Error.Ok)
        {
            return false;
        }

        Use(opened);
        ENetPacketPeer? peer = opened.ConnectToHost(address, port, channels);
        if (peer is null)
        {
            Close();
            return false;
        }

        Remember(peer);
        return true;
    }

    /// <inheritdoc />
    public void Send(int peer, byte channel, Delivery delivery, ReadOnlyMemory<byte> data)
    {
        if (peers.TryGetValue(peer, out ENetPacketPeer? target) && target.GetState() == ENetPacketPeer.PeerState.Connected)
        {
            // Without the second flag a sequenced message too large for one datagram would be sent reliably.
            long flags = delivery == Delivery.Reliable ? ENetPacketPeer.FlagReliable : ENetPacketPeer.FlagUnreliableFragment;
            target.Send(channel, data.ToArray(), (int)flags);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<TransportEvent> Poll()
    {
        List<TransportEvent> events = [];
        while (connection is not null)
        {
            Godot.Collections.Array next = connection.Service();
            ENetConnection.EventType kind = next[0].As<ENetConnection.EventType>();
            if (kind is ENetConnection.EventType.None or ENetConnection.EventType.Error)
            {
                break;
            }

            ENetPacketPeer peer = next[1].As<ENetPacketPeer>();
            int id = ids.TryGetValue(peer.GetInstanceId(), out int known) ? known : Remember(peer);
            switch (kind)
            {
                case ENetConnection.EventType.Connect:
                    // Notices a vanished player in seconds rather than half a minute.
                    peer.SetTimeout(32, 4000, 10000);
                    events.Add(new TransportEvent { Kind = TransportEventKind.Connected, Peer = id });
                    break;
                case ENetConnection.EventType.Disconnect:
                    peers.Remove(id);
                    ids.Remove(peer.GetInstanceId());
                    events.Add(new TransportEvent { Kind = TransportEventKind.Disconnected, Peer = id });
                    break;
                default:
                    events.Add(new TransportEvent { Kind = TransportEventKind.Received, Peer = id, Channel = (byte)next[3].AsInt32(), Data = peer.GetPacket() });
                    break;
            }
        }

        return events;
    }

    /// <inheritdoc />
    public void Disconnect(int peer)
    {
        if (peers.TryGetValue(peer, out ENetPacketPeer? target))
        {
            target.PeerDisconnectLater();
        }
    }

    /// <inheritdoc />
    public void Close()
    {
        if (connection is null)
        {
            return;
        }

        foreach (ENetPacketPeer peer in peers.Values.Where(peer => peer.IsActive()))
        {
            peer.PeerDisconnectNow();
        }

        connection.Flush();
        connection.Destroy();
        connection = null;
        peers.Clear();
        ids.Clear();
    }

    private void Use(ENetConnection opened)
    {
        // Both ends must agree on this.
        opened.Compress(ENetConnection.CompressionMode.RangeCoder);
        connection = opened;
    }

    private int Remember(ENetPacketPeer peer)
    {
        int id = ++latest;
        peers[id] = peer;
        ids[peer.GetInstanceId()] = id;
        return id;
    }
}
