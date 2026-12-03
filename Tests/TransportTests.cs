namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Real UDP between two transports on this machine.</summary>
internal sealed class TransportTests(Node testScene) : TestClass(testScene)
{
    private readonly List<TransportEvent> served = [];
    private readonly List<TransportEvent> received = [];
    private Transport server = null!;
    private Transport client = null!;

    /// <summary>Connects a client to a listener on any free port.</summary>
    [Setup]
    public async Task Connect()
    {
        served.Clear();
        received.Clear();
        server = new Transport();
        client = new Transport();
        server.Listen(0, 4).ShouldBeTrue();
        server.Port.ShouldBeGreaterThan(0);
        client.Connect("127.0.0.1", server.Port).ShouldBeTrue();
        await Until(() => served.Count > 0 && received.Count > 0);
    }

    /// <summary>Closes both.</summary>
    [Cleanup]
    public void Close()
    {
        client.Close();
        server.Close();
        server.Port.ShouldBe(0);
    }

    /// <summary>Both ways of delivery arrive on the channel they were sent on, whatever their size.</summary>
    [Test]
    public async Task CarriesReliableAndSequencedMessagesOnAnyChannel()
    {
        (served[0].Kind, received[0].Kind).ShouldBe((TransportEventKind.Connected, TransportEventKind.Connected));
        int host = received[0].Peer;
        byte[] large = new byte[6000];
        new Random(1).NextBytes(large);

        client.Send(host, 0, Delivery.Reliable, new byte[] { 1, 2, 3 });
        client.Send(host, 7, Delivery.Sequenced, new byte[] { 4 });
        client.Send(host, 254, Delivery.Sequenced, large);
        await Until(() => served.Count >= 4);

        List<TransportEvent> messages = served.Skip(1).OrderBy(message => message.Channel).ToList();
        messages.Select(message => message.Channel).ShouldBe([(byte)0, (byte)7, (byte)254]);
        messages[0].Data.ToArray().ShouldBe([1, 2, 3]);
        messages[2].Data.ToArray().ShouldBe(large);

        server.Send(served[0].Peer, 3, Delivery.Reliable, new byte[] { 9 });
        await Until(() => received.Count >= 2);
        (received[1].Channel, received[1].Data.Span[0]).ShouldBe(((byte)3, (byte)9));
    }

    /// <summary>Closing one end is heard at the other.</summary>
    [Test]
    public async Task ReportsADisconnection()
    {
        client.Close();

        await Until(() => served.Any(happened => happened.Kind == TransportEventKind.Disconnected));

        served[^1].Peer.ShouldBe(served[0].Peer);
        server.Send(served[0].Peer, 0, Delivery.Reliable, new byte[] { 1 });
    }

    /// <summary>A port already in use cannot be listened on.</summary>
    [Test]
    public void RefusesATakenPort()
    {
        Transport second = new();

        second.Listen(server.Port, 4).ShouldBeFalse();
        second.Port.ShouldBe(0);
        second.Poll().ShouldBeEmpty();
    }

    private async Task Until(Func<bool> done)
    {
        for (int i = 0; i < 600 && !done(); i++)
        {
            served.AddRange(server.Poll());
            received.AddRange(client.Poll());
            await Task.Delay(5);
        }

        done().ShouldBeTrue();
    }
}
