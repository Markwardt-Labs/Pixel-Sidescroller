namespace Markwardt.PixelSidescroller.Tests;

/// <summary>The handshake and messages of a shared game, over real UDP on this machine.</summary>
internal sealed class CoopSessionTests(Node testScene) : TestClass(testScene)
{
    private readonly Dictionary<CoopSession, List<CoopEvent>> events = new();
    private readonly List<Transport> raw = [];
    private CoopSession host = null!;

    /// <summary>Starts a host on any free port.</summary>
    [Setup]
    public void Listen()
    {
        events.Clear();
        raw.Clear();
        host = Make();
        host.Listen(0).ShouldBeTrue();
        (host.Role, host.Self).ShouldBe((CoopRole.Host, 1));
        host.Port.ShouldBeGreaterThan(0);
    }

    /// <summary>Closes everything.</summary>
    [Cleanup]
    public void Close()
    {
        foreach (CoopSession session in events.Keys)
        {
            session.Leave();
        }

        foreach (Transport transport in raw)
        {
            transport.Close();
        }
    }

    /// <summary>A joiner is let in with a number, and their messages carry it whatever they claim.</summary>
    [Test]
    public async Task AdmitsAJoinerAndCarriesMessagesBothWays()
    {
        CoopSession guest = await Admitted();

        (guest.Role, guest.Self, guest.Welcome!.World).ShouldBe((CoopRole.Guest, 2, "world"));
        host.Guests.ShouldBe([2]);

        guest.Send(new Packet { From = 99, Moved = new Moved { Location = (int)Location.Cave } });
        host.Send(new Packet { Departure = new Departure { Player = 3 } });
        await Until(() => Messages(host).Count > 0 && Messages(guest).Count > 0);

        (Messages(host)[0].Player, Messages(host)[0].Packet!.From).ShouldBe((2, 2));
        Messages(guest)[0].Packet!.From.ShouldBe(1);
    }

    /// <summary>What arrives along with the welcome is kept for the next poll, when the game is listening.</summary>
    [Test]
    public async Task KeepsWhatFollowsTheWelcome()
    {
        CoopSession guest = Joiner();
        await Until(() => events[host].Count > 0, guest);
        host.Admit(2, new Welcome { World = "world" });
        host.Send(new Packet { To = 2, Look = new Look() });
        host.Poll(0);
        await Task.Delay(60);

        IReadOnlyList<CoopEvent> first = guest.Poll(0);
        IReadOnlyList<CoopEvent> second = guest.Poll(0);

        first.ShouldHaveSingleItem().Kind.ShouldBe(CoopEventKind.Joined);
        second.ShouldHaveSingleItem().Packet!.BodyCase.ShouldBe(Packet.BodyOneofCase.Look);
    }

    /// <summary>Each side hears when the other leaves.</summary>
    [Test]
    public async Task ReportsLeaving()
    {
        CoopSession guest = await Admitted();
        CoopSession other = await Admitted();

        guest.Leave();
        await Until(() => events[host].Any(happened => happened.Kind == CoopEventKind.Departed));
        host.Guests.ShouldBe([3]);

        host.Leave();
        await Until(() => events[other].Any(happened => happened.Kind == CoopEventKind.Ended));
        (other.Role, host.Role).ShouldBe((CoopRole.Alone, CoopRole.Alone));
        events[other][^1].Reason.ShouldContain("closed");
    }

    /// <summary>A fourth joiner is told that the game is full.</summary>
    [Test]
    public async Task TurnsAwayOneTooMany()
    {
        for (int i = 0; i < 3; i++)
        {
            await Admitted();
        }

        CoopSession extra = Joiner();
        await Until(() => events[extra].Count > 0);

        events[extra][0].Reason.ShouldContain("full");
        host.Guests.Count.ShouldBe(3);
    }

    /// <summary>Another version is turned away, and what cannot be read is ignored.</summary>
    [Test]
    public async Task TurnsAwayAnotherVersionAndIgnoresNoise()
    {
        Transport stranger = new();
        raw.Add(stranger);
        stranger.Connect("127.0.0.1", host.Port);
        List<TransportEvent> heard = [];
        await Until(() => Hear(stranger, heard).Count > 0);

        stranger.Send(heard[0].Peer, 0, Delivery.Reliable, new byte[] { 0xFF, 0xFF, 0xFF });
        stranger.Send(heard[0].Peer, 0, Delivery.Reliable, new Packet { Moved = new Moved() }.ToByteArray());
        stranger.Send(heard[0].Peer, 0, Delivery.Reliable, new Packet { Hello = new Hello { Version = 99 } }.ToByteArray());
        await Until(() => Hear(stranger, heard).Any(happened => happened.Kind == TransportEventKind.Received));

        Packet.Parser.ParseFrom(heard.First(happened => happened.Kind == TransportEventKind.Received).Data.Span).Refusal.Reason.ShouldContain("version");
        events[host].ShouldBeEmpty();
    }

    /// <summary>A world id that could not name a file ends the attempt.</summary>
    [Test]
    public async Task RejectsAWorldThatCannotBeSaved()
    {
        CoopSession guest = Joiner();
        await Until(() => events[host].Count > 0, guest);

        host.Admit(2, new Welcome { World = "../elsewhere" });
        await Until(() => events[guest].Count > 0);

        (events[guest][0].Kind, guest.Role, guest.Welcome).ShouldBe((CoopEventKind.Ended, CoopRole.Alone, null));
    }

    /// <summary>An unanswered attempt gives up.</summary>
    [Test]
    public void GivesUpOnSilence()
    {
        int port = host.Port;
        host.Leave();
        CoopSession guest = Joiner(port);

        guest.Poll(1).ShouldBeEmpty();
        CoopEvent ended = guest.Poll(8).ShouldHaveSingleItem();

        (ended.Kind, guest.Role).ShouldBe((CoopEventKind.Ended, CoopRole.Alone));
        ended.Reason.ShouldBe($"No answer from 127.0.0.1 on port {port}");
    }

    private List<TransportEvent> Hear(Transport transport, List<TransportEvent> heard)
    {
        heard.AddRange(transport.Poll());
        return heard;
    }

    private CoopSession Make()
    {
        CoopSession session = new(new Transport());
        events[session] = [];
        return session;
    }

    private CoopSession Joiner(int? port = null)
    {
        CoopSession guest = Make();
        guest.Join("127.0.0.1", port ?? host.Port).ShouldBeTrue();
        guest.Role.ShouldBe(CoopRole.Joining);
        return guest;
    }

    private async Task<CoopSession> Admitted()
    {
        int arrived = events[host].Count(happened => happened.Kind == CoopEventKind.Arrived);
        CoopSession guest = Joiner();
        await Until(() => events[host].Count(happened => happened.Kind == CoopEventKind.Arrived) > arrived);
        host.Admit(events[host].Last(happened => happened.Kind == CoopEventKind.Arrived).Player, new Welcome { World = "world" });
        await Until(() => events[guest].Any(happened => happened.Kind == CoopEventKind.Joined));
        return guest;
    }

    private List<CoopEvent> Messages(CoopSession session) => events[session].Where(happened => happened.Kind == CoopEventKind.Message).ToList();

    private async Task Until(Func<bool> done, params CoopSession[] only)
    {
        for (int i = 0; i < 600 && !done(); i++)
        {
            foreach (CoopSession session in events.Keys.Where(session => only.Length == 0 || session == host || only.Contains(session)).ToList())
            {
                events[session].AddRange(session.Poll(0.005));
            }

            await Task.Delay(5);
        }

        done().ShouldBeTrue();
    }
}
