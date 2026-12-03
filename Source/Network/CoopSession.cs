namespace Markwardt.PixelSidescroller;

/// <summary>
/// The connection of a shared game, which outlives scenes: who is in it and the messages between them. A
/// joiner talks only to the host.
/// </summary>
internal interface ICoopSession
{
    /// <summary>Gets this machine's part.</summary>
    CoopRole Role { get; }

    /// <summary>Gets this player's number; the host's is one.</summary>
    int Self { get; }

    /// <summary>Gets the port listened on or connected to.</summary>
    int Port { get; }

    /// <summary>Gets the address connected to, as a joiner.</summary>
    string Address { get; }

    /// <summary>Gets the most players a game holds, the host included.</summary>
    int Capacity { get; }

    /// <summary>Gets the admitted joiners, as the host.</summary>
    IReadOnlyCollection<int> Guests { get; }

    /// <summary>Gets what the host answered with, as a joiner who has been let in.</summary>
    Welcome? Welcome { get; }

    /// <summary>Gets or sets why the last shared game ended, until it has been shown.</summary>
    string Farewell { get; set; }

    /// <summary>Starts listening for players, leaving any shared game first.</summary>
    /// <param name="port">The UDP port, or zero for any free one.</param>
    /// <returns>Whether the port could be opened.</returns>
    bool Listen(int port);

    /// <summary>Starts asking a host to be let in, leaving any shared game first.</summary>
    /// <param name="address">The host's address or name.</param>
    /// <param name="port">The host's UDP port.</param>
    /// <returns>Whether the attempt could be started; its outcome is reported by <see cref="Poll"/>.</returns>
    bool Join(string address, int port);

    /// <summary>Lets in a player who has arrived.</summary>
    /// <param name="player">The player.</param>
    /// <param name="welcome">What to tell them; their number is filled in.</param>
    void Admit(int player, Welcome welcome);

    /// <summary>
    /// Sends a message: a joiner's goes to the host; the host's goes to the player in <see cref="Packet.To"/>,
    /// or to every joiner when there is none.
    /// </summary>
    /// <param name="packet">The message; its channel and delivery follow from what it holds.</param>
    void Send(Packet packet);

    /// <summary>Does the connection's work and gathers what has happened.</summary>
    /// <param name="delta">Seconds since the previous call.</param>
    /// <returns>The events, oldest first.</returns>
    IReadOnlyList<CoopEvent> Poll(double delta);

    /// <summary>Ends the shared game, telling the others.</summary>
    void Leave();
}

/// <inheritdoc cref="ICoopSession" />
internal sealed class CoopSession(ITransport transport) : ICoopSession
{
    private readonly int version = 10;
    private readonly int largest = 65536;
    private readonly double patience = 8;

    // Connections by their player's number, once they have said hello.
    private readonly Dictionary<int, int> peers = new();
    private readonly HashSet<int> admitted = [];
    private readonly List<TransportEvent> held = [];
    private readonly Dictionary<int, double> silent = new();
    private int host;
    private int latest = 1;
    private double waited;

    /// <inheritdoc />
    public CoopRole Role { get; private set; }

    /// <inheritdoc />
    public int Self { get; private set; } = 1;

    /// <inheritdoc />
    public int Port { get; private set; }

    /// <inheritdoc />
    public string Address { get; private set; } = string.Empty;

    /// <inheritdoc />
    public int Capacity { get; } = 4;

    /// <inheritdoc />
    public IReadOnlyCollection<int> Guests => admitted;

    /// <inheritdoc />
    public Welcome? Welcome { get; private set; }

    /// <inheritdoc />
    public string Farewell { get; set; } = string.Empty;

    /// <inheritdoc />
    public bool Listen(int port)
    {
        Leave();

        // A few connections to spare, so that one too many can be told why.
        if (!transport.Listen(port, Capacity + 3))
        {
            return false;
        }

        Role = CoopRole.Host;
        Port = transport.Port;
        return true;
    }

    /// <inheritdoc />
    public bool Join(string address, int port)
    {
        Leave();
        if (!transport.Connect(address, port))
        {
            return false;
        }

        Role = CoopRole.Joining;
        Address = address;
        Port = port;
        waited = 0;
        return true;
    }

    /// <inheritdoc />
    public void Admit(int player, Welcome welcome)
    {
        if (Role != CoopRole.Host || !peers.ContainsKey(player))
        {
            return;
        }

        admitted.Add(player);
        welcome.You = player;
        Deliver(peers[player], new Packet { From = Self, To = player, Welcome = welcome });
    }

    /// <inheritdoc />
    public void Send(Packet packet)
    {
        if (Role == CoopRole.Guest)
        {
            Deliver(host, packet);
            return;
        }

        if (Role != CoopRole.Host)
        {
            return;
        }

        // What the host passes on keeps the name of whoever it came from.
        if (packet.From == 0)
        {
            packet.From = Self;
        }

        foreach (int player in packet.To == 0 ? admitted.Where(player => player != packet.From) : admitted.Where(player => player == packet.To))
        {
            Deliver(peers[player], packet);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<CoopEvent> Poll(double delta)
    {
        List<CoopEvent> events = [];
        if (Role == CoopRole.Alone)
        {
            return events;
        }

        List<TransportEvent> arrived = [.. held, .. transport.Poll()];
        held.Clear();
        foreach (TransportEvent happened in arrived)
        {
            // What follows being let in is for the game, which only listens once it has been opened.
            if (events.Any(told => told.Kind == CoopEventKind.Joined))
            {
                held.Add(happened);
            }
            else if (Role == CoopRole.Host)
            {
                Serve(happened, events);
            }
            else if (Role != CoopRole.Alone)
            {
                Follow(happened, events);
            }
        }

        foreach (int peer in silent.Keys.ToList())
        {
            silent[peer] += delta;
            if (silent[peer] >= patience)
            {
                silent.Remove(peer);
                transport.Disconnect(peer);
            }
        }

        waited += delta;
        if (Role == CoopRole.Joining && waited >= patience)
        {
            End(events, $"No answer from {Address} on port {Port}");
        }

        return events;
    }

    /// <inheritdoc />
    public void Leave()
    {
        transport.Close();
        Role = CoopRole.Alone;
        Self = 1;
        Port = 0;
        Address = string.Empty;
        Welcome = null;
        peers.Clear();
        admitted.Clear();
        silent.Clear();
        held.Clear();
        host = 0;
        latest = 1;
    }

    private void Serve(TransportEvent happened, List<CoopEvent> events)
    {
        int player = peers.FirstOrDefault(pair => pair.Value == happened.Peer).Key;
        switch (happened.Kind)
        {
            case TransportEventKind.Connected:
                silent[happened.Peer] = 0;
                break;
            case TransportEventKind.Disconnected:
                silent.Remove(happened.Peer);
                if (player != 0)
                {
                    peers.Remove(player);
                    if (admitted.Remove(player))
                    {
                        events.Add(new CoopEvent { Kind = CoopEventKind.Departed, Player = player });
                    }
                }

                break;
            default:
                if (Read(happened.Data) is not Packet packet)
                {
                    return;
                }

                if (admitted.Contains(player))
                {
                    // Never taken on the sender's word.
                    packet.From = player;
                    events.Add(new CoopEvent { Kind = CoopEventKind.Message, Player = player, Packet = packet });
                }
                else if (player == 0 && packet.BodyCase == Packet.BodyOneofCase.Hello && silent.Remove(happened.Peer))
                {
                    Greet(happened.Peer, packet.Hello, events);
                }

                break;
        }
    }

    private void Greet(int peer, Hello hello, List<CoopEvent> events)
    {
        string? refusal = hello.Version != version ? "The host is running a different version of the game"
            : peers.Count >= Capacity - 1 ? "The host's game is full"
            : null;
        if (refusal is not null)
        {
            Deliver(peer, new Packet { Refusal = new Refusal { Reason = refusal } });
            transport.Disconnect(peer);
            return;
        }

        int player = ++latest;
        peers[player] = peer;
        events.Add(new CoopEvent { Kind = CoopEventKind.Arrived, Player = player });
    }

    private void Follow(TransportEvent happened, List<CoopEvent> events)
    {
        switch (happened.Kind)
        {
            case TransportEventKind.Connected:
                host = happened.Peer;
                Deliver(host, new Packet { Hello = new Hello { Version = version } });
                break;
            case TransportEventKind.Disconnected:
                End(events, Role == CoopRole.Guest ? "The host closed the game, or the connection was lost" : $"Could not connect to {Address} on port {Port}");
                break;
            default:
                if (Read(happened.Data) is not Packet packet)
                {
                    return;
                }

                if (packet.BodyCase == Packet.BodyOneofCase.Refusal)
                {
                    End(events, packet.Refusal.Reason);
                }
                else if (Role == CoopRole.Joining && packet.BodyCase == Packet.BodyOneofCase.Welcome)
                {
                    // The world's id names the file the character is saved in.
                    if (!packet.Welcome.World.IsCampaignId || !Enum.IsDefined((Location)packet.Welcome.Location))
                    {
                        End(events, "The host sent something this game cannot read");
                        return;
                    }

                    Role = CoopRole.Guest;
                    Welcome = packet.Welcome;
                    Self = packet.Welcome.You;
                    events.Add(new CoopEvent { Kind = CoopEventKind.Joined, Player = Self });
                }
                else if (Role == CoopRole.Guest)
                {
                    events.Add(new CoopEvent { Kind = CoopEventKind.Message, Player = packet.From, Packet = packet });
                }

                break;
        }
    }

    private void End(List<CoopEvent> events, string reason)
    {
        Leave();
        events.Add(new CoopEvent { Kind = CoopEventKind.Ended, Reason = reason });
    }

    // Whatever arrives is from outside, and may be anything at all.
    private Packet? Read(ReadOnlyMemory<byte> data)
    {
        if (data.Length > largest)
        {
            return null;
        }

        try
        {
            return Packet.Parser.ParseFrom(data.Span);
        }
        catch (InvalidProtocolBufferException)
        {
            return null;
        }
    }

    private void Deliver(int peer, Packet packet)
    {
        (byte channel, Delivery delivery) = packet.BodyCase switch
        {
            Packet.BodyOneofCase.Player => (Channels.Players, Delivery.Sequenced),
            Packet.BodyOneofCase.World => (Channels.World, Delivery.Sequenced),
            Packet.BodyOneofCase.Deed or Packet.BodyOneofCase.Blow or Packet.BodyOneofCase.Feedback
                or Packet.BodyOneofCase.Defeat or Packet.BodyOneofCase.Gathering => (Channels.Events, Delivery.Reliable),
            Packet.BodyOneofCase.Cues => (Channels.Cues, Delivery.Reliable),
            _ => (Channels.Session, Delivery.Reliable),
        };
        transport.Send(peer, channel, delivery, packet.ToByteArray());
    }
}
