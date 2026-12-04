namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Keeping a game in step with others, over a stand-in connection.</summary>
internal sealed class CoopSyncTests(Node testScene) : TestClass(testScene)
{
    private readonly List<string> said = [];
    private readonly List<string> ended = [];
    private readonly Appearance look = new() { Hat = Hat.Crown };
    private Location at;
    private SharedGame shared = null!;
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private CoopSync sync = null!;

    /// <summary>Loads the Wilds with a fight that does not run by itself.</summary>
    [Setup]
    public void Load()
    {
        said.Clear();
        ended.Clear();
        shared = new SharedGame();
        level = GD.Load<PackedScene>("res://Scenes/Wilds.tscn").Instantiate<Level>();
        foreach (Enemy enemy in level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.SetPhysicsProcess(false);
        field = new Battlefield();
        sync = new CoopSync { Session = shared, Roster = new LevelRoster() };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        TestScene.AddChild(sync);
        field.Enter(level, player);
        foreach (Enemy enemy in level.Enemies)
        {
            enemy.Revive(level);
        }

        sync.Bind(player, field, location => location == Location.Wilds ? level : null);
        sync.Said += said.Add;
        sync.Ended += ended.Add;
    }

    /// <summary>Removes the scene.</summary>
    [Cleanup]
    public void Unload()
    {
        sync.Free();
        field.Free();
        player.Free();
        level.Free();
    }

    /// <summary>Alone, nothing is sent and nothing changes.</summary>
    [Test]
    public void DoesNothingAlone()
    {
        Step(Location.Wilds, 6);
        sync.Gathered(Location.Wilds, level.Gatherables.First());

        shared.Sent.ShouldBeEmpty();
        (sync.Shared, sync.Company, field.Shared).ShouldBe((false, false, false));
    }

    /// <summary>A broken pot is broken for everyone, and what was in it goes to whoever broke it.</summary>
    [Test]
    public void SharesBrokenPots()
    {
        List<Urn> mine = [];
        sync.Broke += mine.Add;
        Urn first = level.Urns.First();
        Urn second = level.Urns.Last();
        Host(2);
        Arrive(2, Location.Wilds);
        shared.Sent.Clear();

        shared.Receive(2, new Packet { Gathering = new Gathering { Location = (int)Location.Wilds, Plant = first.Name, Seconds = 90, Breaker = 2 } });
        shared.Receive(2, new Packet { Gathering = new Gathering { Location = (int)Location.Wilds, Plant = second.Name, Seconds = 90, Breaker = 1 } });
        Step(Location.Wilds);
        second.Smash();
        sync.Smashed(Location.Wilds, second, 2);

        first.Remaining.ShouldBe(90);
        mine.ShouldHaveSingleItem().ShouldBeSameAs(second);
        Gathering sent = shared.Of(Packet.BodyOneofCase.Gathering)[^1].Gathering;
        (sent.Plant, sent.Breaker).ShouldBe(((string)second.Name, 2));
    }

    /// <summary>A newcomer is told which world this is, where to arrive and what has been picked.</summary>
    [Test]
    public void WelcomesANewcomer()
    {
        Gatherable picked = level.Gatherables.First();
        picked.Pick();
        shared.Role = CoopRole.Host;
        Step(Location.Wilds);

        shared.Happen(new CoopEvent { Kind = CoopEventKind.Arrived, Player = 2 });
        Step(Location.Wilds);

        Welcome welcome = shared.Admitted.ShouldHaveSingleItem();
        (welcome.World, welcome.Location, welcome.X, welcome.Y).ShouldBe(("mine", (int)Location.Wilds, 80, 358));
        welcome.Gathered.ShouldHaveSingleItem().Plant.ShouldBe((string)picked.Name);
        shared.Of(Packet.BodyOneofCase.Look).ShouldContain(packet => packet.To == 2 && packet.Look.Hat == (int)Hat.Crown);
        shared.Of(Packet.BodyOneofCase.Owners)[^1].Owners.Levels.ShouldContain(owned => owned.Location == (int)Location.Wilds && owned.Player == 1);
        said.ShouldBe(["Player 2 joined"]);
        sync.Shared.ShouldBeTrue();
        sync.Company.ShouldBeFalse();
    }

    /// <summary>The first in a level simulates it, and sends it to those who join them there.</summary>
    [Test]
    public void SimulatesForThoseWhoJoinItsLevel()
    {
        Host(2);
        Arrive(2, Location.Wilds);
        shared.Sent.Clear();

        Step(Location.Wilds, 6);
        field.Perform(Other(2), new Deed { Vanish = true });
        field.Reward(0);
        Step(Location.Wilds, 3);

        (sync.Company, field.Shared, field.Mirrored, field.Self).ShouldBe((true, true, false, 1));
        field.Others.ShouldHaveSingleItem().Id.ShouldBe(2);
        sync.Occupied(Location.Wilds).ShouldBeTrue();
        sync.Occupied(Location.Cave).ShouldBeFalse();
        shared.Of(Packet.BodyOneofCase.Player).ShouldContain(packet => packet.Player.Location == (int)Location.Wilds);
        shared.Of(Packet.BodyOneofCase.World).ShouldAllBe(packet => packet.To == 2);
        shared.Of(Packet.BodyOneofCase.World).Count.ShouldBeGreaterThan(1);
        shared.Of(Packet.BodyOneofCase.Cues).ShouldHaveSingleItem().Cues.Items.Count.ShouldBe(2);
        shared.Of(Packet.BodyOneofCase.Defeat).ShouldHaveSingleItem().Defeat.Enemy.ShouldBe(0);
    }

    /// <summary>Blows and their weight are sent to the player they are for.</summary>
    [Test]
    public void TellsAPlayerHowTheirBlowFelt()
    {
        Host(2);
        Enemy target = level.Enemies.First();
        Arrive(2, Location.Wilds, target.Position.X - 24);

        field.Perform(Other(2), new Deed { Move = new Move { Kind = (int)CombatEventKind.Strike, Damage = 5, Reach = 40, Hit = (int)HitKind.Light } });

        // The instant's stop of the blow, and the resolve it earned them.
        List<Packet> felt = [.. shared.Of(Packet.BodyOneofCase.Feedback)];
        felt.Select(packet => packet.To).ShouldBe([2, 2]);
        felt.Count(packet => packet.Feedback.Stop > 0).ShouldBe(1);
        felt.Count(packet => packet.Feedback.Resolve > 0).ShouldBe(1);
    }

    /// <summary>Arriving where another already is, it mirrors them and asks them to carry out its moves.</summary>
    [Test]
    public void MirrorsWhoeverWasThereFirst()
    {
        shared.Role = CoopRole.Host;
        shared.Include(2);
        Step(Location.Village);
        Arrive(2, Location.Wilds);
        Step(Location.Wilds);
        shared.Sent.Clear();
        Enemy target = level.Enemies.First();
        WorldUpdate world = new() { Location = (int)Location.Wilds };
        world.Enemies.Add(new EnemyUpdate { Index = 0, X = 600, Y = target.Position.Y, Health = 7, State = (int)EnemyState.Alert });

        shared.Receive(2, new Packet { World = world });
        shared.Receive(2, new Packet { Cues = new Cues { Location = (int)Location.Wilds, Items = { new Cue { Picture = new Picture { Kind = (int)EffectKind.Spark } } } } });
        shared.Receive(2, new Packet { Defeat = new Defeat { Location = (int)Location.Wilds, Enemy = 0 } });
        shared.Receive(2, new Packet { To = 1, Blow = new Blow { Location = (int)Location.Wilds, Damage = 1, Hit = (int)HitKind.Light } });
        List<Enemy> fallen = [];
        field.EnemyDefeated += fallen.Add;
        Step(Location.Wilds, 3);
        field.ThrowFlask(20);

        field.Mirrored.ShouldBeTrue();
        (target.Position.X, target.Brain!.Health).ShouldBe((600, 7));
        field.GetChildren().OfType<Effect>().ShouldContain(effect => effect.Kind == EffectKind.Spark);
        fallen.ShouldBe([target]);
        shared.Of(Packet.BodyOneofCase.World).ShouldBeEmpty();
        Packet deed = shared.Of(Packet.BodyOneofCase.Deed).ShouldHaveSingleItem();
        (deed.To, deed.Deed.Location, deed.Deed.Flask).ShouldBe((2, (int)Location.Wilds, 20));

        shared.Happen(new CoopEvent { Kind = CoopEventKind.Departed, Player = 2 });
        Step(Location.Wilds, 2);

        (field.Mirrored, sync.Companions.Count).ShouldBe((false, 0));
        shared.Of(Packet.BodyOneofCase.Departure).ShouldHaveSingleItem().Departure.Player.ShouldBe(2);
        said[^1].ShouldBe("Player 2 left");
    }

    /// <summary>The host passes on what concerns others, and only from whoever may say it.</summary>
    [Test]
    public void RelaysBetweenJoiners()
    {
        Host(2, 3);
        Step(Location.Village);
        Arrive(2, Location.Cave);
        Arrive(3, Location.Cave);
        shared.Sent.Clear();

        shared.Receive(2, new Packet { World = new WorldUpdate { Location = (int)Location.Cave } });
        shared.Receive(3, new Packet { World = new WorldUpdate { Location = (int)Location.Cave } });
        shared.Receive(2, new Packet { Cues = new Cues { Location = (int)Location.Cave } });
        shared.Receive(2, new Packet { Defeat = new Defeat { Location = (int)Location.Cave } });
        shared.Receive(3, new Packet { Deed = new Deed { Location = (int)Location.Cave, Vanish = true } });
        shared.Receive(2, new Packet { To = 3, Blow = new Blow { Location = (int)Location.Cave } });
        shared.Receive(2, new Packet { To = 3, Feedback = new Feedback() });
        shared.Receive(3, new Packet { Gathering = new Gathering { Location = (int)Location.Wilds, Plant = level.Gatherables.First().Name, Seconds = 30 } });
        shared.Receive(3, new Packet { Moved = new Moved { Location = 404 } });
        Step(Location.Village);

        shared.Sent.Where(packet => packet.BodyCase != Packet.BodyOneofCase.Player)
            .Select(packet => (packet.BodyCase, packet.From, packet.To))
            .ShouldBe(
            [
                (Packet.BodyOneofCase.World, 2, 3),
                (Packet.BodyOneofCase.Cues, 2, 3),
                (Packet.BodyOneofCase.Defeat, 2, 3),
                (Packet.BodyOneofCase.Deed, 3, 2),
                (Packet.BodyOneofCase.Blow, 2, 3),
                (Packet.BodyOneofCase.Feedback, 2, 3),
                (Packet.BodyOneofCase.Gathering, 3, 0),
            ]);
        level.Gatherables.First().Remaining.ShouldBe(30);
    }

    /// <summary>A joiner takes up what the host says, tells it where it goes and what it picks.</summary>
    [Test]
    public void FollowsTheHostAsAJoiner()
    {
        Gatherable plant = level.Gatherables.First();
        shared.Role = CoopRole.Guest;
        shared.Self = 2;
        shared.Welcome = new Welcome { Gathered = { new Gathering { Location = (int)Location.Wilds, Plant = plant.Name, Seconds = 50 } } };
        shared.Receive(1, new Packet { Look = new Look { Hat = (int)Hat.Straw } });
        shared.Receive(1, new Packet { Player = Report(Location.Wilds, 100) });
        shared.Receive(1, new Packet { Owners = new Owners { Levels = { new Ownership { Location = (int)Location.Wilds, Player = 1 } } } });

        Step(Location.Wilds, 2);

        plant.Remaining.ShouldBe(50);
        (field.Self, field.Shared, field.Mirrored, sync.Company).ShouldBe((2, true, true, true));
        sync.Companions.ShouldHaveSingleItem().Title.ShouldBe("Host");
        sync.Companions.First().Appearance.Hat.ShouldBe(Hat.Straw);
        sync.Companions.First().Visible.ShouldBeTrue();
        shared.Of(Packet.BodyOneofCase.Moved)[0].Moved.Location.ShouldBe((int)Location.Wilds);
        shared.Of(Packet.BodyOneofCase.Look).ShouldNotBeEmpty();
        shared.Of(Packet.BodyOneofCase.Player).ShouldNotBeEmpty();

        sync.Moved(new Whereabouts { Location = Location.Cave, Appearance = look });
        sync.Gathered(Location.Cave, plant);

        shared.Of(Packet.BodyOneofCase.Moved)[^1].Moved.Location.ShouldBe((int)Location.Cave);
        shared.Of(Packet.BodyOneofCase.Gathering).ShouldHaveSingleItem().Gathering.Plant.ShouldBe((string)plant.Name);
        (field.Mirrored, sync.Companions.First().Visible).ShouldBe((false, false));

        shared.Receive(1, new Packet { Departure = new Departure { Player = 1 } });
        Step(Location.Cave);
        sync.Companions.ShouldBeEmpty();
        said.ShouldBe(["Host left"]);

        foreach (int stranger in new[] { 3, 4, 5, 6, 7 })
        {
            shared.Receive(stranger, new Packet { Player = Report(Location.Cave, 100) });
        }

        Step(Location.Cave);
        sync.Companions.Count.ShouldBe(3);
    }

    /// <summary>When the shared game ends the fight is the local player's own again.</summary>
    [Test]
    public void EndsWithTheConnection()
    {
        shared.Role = CoopRole.Guest;
        shared.Self = 2;
        shared.Receive(1, new Packet { Player = Report(Location.Wilds, 100) });
        shared.Receive(1, new Packet { Owners = new Owners { Levels = { new Ownership { Location = (int)Location.Wilds, Player = 1 } } } });
        Step(Location.Wilds);

        // As the real connection does when it ends.
        shared.Leave();
        shared.Role = CoopRole.Guest;
        shared.Self = 1;
        shared.Happen(new CoopEvent { Kind = CoopEventKind.Ended, Reason = "gone" });
        Step(Location.Wilds);

        ended.ShouldBe(["gone"]);
        (field.Shared, field.Mirrored, field.Self, field.Others.Count, sync.Companions.Count).ShouldBe((false, false, 1, 0, 0));
    }

    /// <summary>A player who is out of the fight is marked so, only while others are there to go on.</summary>
    [Test]
    public void MarksAPlayerAway()
    {
        shared.Role = CoopRole.Host;
        sync.Step(new Whereabouts { Location = Location.Wilds, Away = true }, 0.016);
        field.Away.ShouldBeFalse();

        shared.Include(2);
        sync.Step(new Whereabouts { Location = Location.Wilds, Away = true }, 0.016);
        field.Away.ShouldBeTrue();
    }

    private void Host(params int[] guests)
    {
        shared.Role = CoopRole.Host;
        foreach (int guest in guests)
        {
            shared.Include(guest);
        }

        Step(Location.Wilds);
    }

    private void Arrive(int who, Location location, float x = 100)
    {
        shared.Receive(who, new Packet { Moved = new Moved { Location = (int)location } });
        shared.Receive(who, new Packet { Player = Report(location, x) });
        Step(at);
    }

    private Fighter Other(int who) => sync.Companions.First(companion => companion.Player == who).Describe()!;

    private PlayerUpdate Report(Location location, float x)
        => new() { Location = (int)location, X = x, Y = 358, FacingRight = true, BodyWidth = 14, BodyHeight = 42, Melee = 1 };

    private void Step(Location location, int times = 1)
    {
        at = location;
        for (int i = 0; i < times; i++)
        {
            sync.Step(new Whereabouts { World = "mine", Location = location, Arrival = new Vector2(80, 358), Appearance = look }, 0.016);
        }
    }
}
