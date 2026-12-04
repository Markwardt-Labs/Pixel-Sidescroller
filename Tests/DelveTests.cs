namespace Markwardt.PixelSidescroller.Tests;

/// <summary>
/// Checks the Old Workings: the haul and boons of a trip down, the stone that offers them, the companies that hold each
/// chamber and the gates that wait on them.
/// </summary>
internal sealed class DelveTests(Node testScene) : TestClass(testScene)
{
    private readonly Satchel satchel = new();
    private Vitals vitals = null!;
    private Delve delve = null!;
    private Level? level;
    private Player? player;
    private Battlefield? field;

    /// <summary>Sets up rules that always offer the first boons going.</summary>
    [Setup]
    public void Create()
    {
        satchel.Restore(new SatchelState());
        vitals = new Vitals();
        delve = new Delve(satchel, vitals) { Roll = _ => 0 };
    }

    /// <summary>Removes whatever scene a test set up.</summary>
    [Cleanup]
    public void Unload()
    {
        field?.Free();
        player?.Free();
        level?.Free();
        (field, player, level) = (null, null, null);
    }

    /// <summary>Each chamber cleared adds to the haul and lets a boon be chosen from an offer that holds still.</summary>
    [Test]
    public void FillsTheHaulChamberByChamber()
    {
        delve.Begin(false);
        (delve.Depth, delve.Picks, delve.Haul.Empty, delve.Offer.Count).ShouldBe((0, 0, true, 0));

        delve.Clear(1, false).Coins.ShouldBe(20);
        delve.Offer.ShouldBe([DelveBoon.Whetted, DelveBoon.Hardened, DelveBoon.Tireless]);
        delve.Take(DelveBoon.Greedy).ShouldBeFalse();
        delve.Clear(2, false);

        (delve.Depth, delve.Picks, delve.Haul.Coins).ShouldBe((2, 2, 50));
        delve.Haul.Items.Keys.ShouldBe(["iron", "crystal"], true);
        delve.Offer.ShouldBe([DelveBoon.Whetted, DelveBoon.Hardened, DelveBoon.Tireless]);

        delve.Take(DelveBoon.Tireless).ShouldBeTrue();
        delve.Take(delve.Offer[0]).ShouldBeTrue();

        (delve.Picks, delve.Offer.Count, delve.Held.Count).ShouldBe((0, 0, 2));
        delve.Take(DelveBoon.Whetted).ShouldBeFalse();
    }

    /// <summary>Only a haul brought up reaches the satchel, and the deepest chamber reached is remembered.</summary>
    [Test]
    public void KeepsOnlyWhatIsBroughtUp()
    {
        delve.Begin(false);
        delve.Clear(1, false);
        delve.Clear(2, false);
        delve.Clear(3, false);

        delve.Lose().Coins.ShouldBe(95);

        (satchel.Coins, satchel.Count("starmetal"), delve.Depth, delve.Deepest).ShouldBe((0, 0, 0, 3));
        delve.Begin(false);
        delve.Clear(1, false);

        delve.Bank().Coins.ShouldBe(20);

        (satchel.Coins, satchel.Count("iron"), delve.Haul.Empty, delve.Deepest).ShouldBe((20, 1, true, 3));
    }

    /// <summary>The lamp and a taste for risk both fatten the coins, and the lamp can start a trip with a boon.</summary>
    [Test]
    public void GrowsRicherForTheGreedyAndTheLamp()
    {
        delve.Begin(true);
        delve.Picks.ShouldBe(1);
        delve.Clear(1, true).Coins.ShouldBe(25);

        delve.Roll = count => count - 2;
        delve.Restore(new DelveRun { Picks = 1, Offer = [DelveBoon.Greedy] });
        delve.Take(DelveBoon.Greedy).ShouldBeTrue();

        delve.Clear(2, false).Coins.ShouldBe(45);
        delve.Clear(3, true).Coins.ShouldBe(79);
    }

    /// <summary>Boons change the fight for as long as they are held, and one that mends does it at once.</summary>
    [Test]
    public void StrengthensWhoeverHoldsThem()
    {
        delve.Restore(new DelveRun { Boons = [DelveBoon.Whetted, DelveBoon.Whetted, DelveBoon.Hardened, DelveBoon.Kindled, DelveBoon.Thirsting, DelveBoon.Springheeled] });

        Boons boons = delve.Enhance(Boons.None);

        boons.Melee.ShouldBe(1.3225f, 0.001f);
        boons.Spells.ShouldBe(boons.Melee);
        boons.Taken.ShouldBe(0.88f, 0.001f);
        boons.Leap.ShouldBe(1.12f, 0.001f);
        (boons.Coating, delve.Leech).ShouldBe((Coating.Cinder, 6));
        delve.Enhance(Boons.None with { Coating = Coating.Rime }).Coating.ShouldBe(Coating.Rime);

        vitals.Damage(60);
        delve.Restore(new DelveRun { Picks = 1, Offer = [DelveBoon.Mended] });
        delve.Take(DelveBoon.Mended);

        vitals.Health.ShouldBe(vitals.Max);
    }

    /// <summary>A boon that does nothing twice over is not offered again.</summary>
    [Test]
    public void OffersNothingWastedOnTop()
    {
        delve.Restore(new DelveRun { Boons = [DelveBoon.Tireless, DelveBoon.Whetted], Picks = 1 });

        delve.Offer.ShouldBe([DelveBoon.Whetted, DelveBoon.Hardened, DelveBoon.Fervent]);
    }

    /// <summary>A saved trip is taken up as it was left.</summary>
    [Test]
    public async Task SavesATripPartWayDown()
    {
        delve.Begin(false);
        delve.Clear(1, false);
        delve.Take(DelveBoon.Hardened);
        delve.Clear(2, false);
        string root = Path.Combine(Path.GetTempPath(), $"delve-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        CampaignStore store = new(new CampaignFolder
        {
            Path = Path.Combine(root, "saves"),
            Visits = Path.Combine(root, "joined"),
            EarlierSatchel = Path.Combine(root, "satchel.json"),
            EarlierAppearance = Path.Combine(root, "appearance.json"),
        });
        Campaign campaign = store.Begin() with { Location = Location.Workings, Delve = delve.Snapshot() };

        await store.Save(campaign);
        DelveRun run = (await store.List()).Single().Delve!;
        Directory.Delete(root, true);

        Delve resumed = new(satchel, vitals);
        resumed.Restore(run);
        (resumed.Depth, resumed.Picks, resumed.Haul.Coins, resumed.Haul.Items["crystal"]).ShouldBe((2, 1, 50, 1));
        resumed.Held.ShouldBe([DelveBoon.Hardened]);
        resumed.Offer.ShouldBe(delve.Offer);
    }

    /// <summary>The stone lists what is on offer, and choosing one takes it.</summary>
    [Test]
    public void OffersItsBoonsAtTheStone()
    {
        DelveMenu menu = new(delve);
        delve.Begin(true);

        menu.Rows.Select(row => row.Label).ShouldBe(["Whetted", "Hardened", "Tireless", "Close"]);
        menu.Rows[1].Choose!().ShouldStartWith("Hardened:");

        delve.Held.ShouldBe([DelveBoon.Hardened]);
        menu.Rows.ShouldHaveSingleItem().Label.ShouldBe("Close");
    }

    /// <summary>A quest for depth counts the deepest single trip made while it is under way.</summary>
    [Test]
    public void CountsDepthForAQuest()
    {
        Quest quest = new()
        {
            Id = "shift",
            Name = "Shift",
            Giver = "winchwright",
            Objective = new QuestObjective { Kind = ObjectiveKind.Delve, Target = "Workings", Count = 3 },
            Summary = "s",
            Goal = "g",
            Report = "r",
            Offer = ["o"],
            Accept = "a",
            Accepted = ["a"],
            Waiting = ["w"],
            Thanks = ["t"],
            Reward = new QuestReward(),
        };
        QuestLog log = new(satchel, new Workshop(satchel, new Buffs())) { List = new QuestList { Quests = [quest] } };
        log.Delved(2);
        log.Accept("shift");
        log.Progress(quest).ShouldBe(0);

        log.Delved(2);
        log.Delved(1);

        (log.Progress(quest), log.State(quest)).ShouldBe((2, QuestState.Active));
        log.Delved(5);
        (log.Progress(quest), log.State(quest)).ShouldBe((3, QuestState.Ready));
    }

    /// <summary>One company comes out in each chamber, and its gate rises once all of it has fallen.</summary>
    [Test]
    public async Task SealsEachChamberUntilItsCompanyFalls()
    {
        await Open(0, packs => packs - 1);

        level!.Chambers.ShouldBe(5);
        foreach (IGrouping<int, Enemy> chamber in level.Enemies.GroupBy(enemy => enemy.Chamber))
        {
            chamber.Where(enemy => !enemy.Sleeping).Select(enemy => enemy.Pack).Distinct().ShouldBe([2], $"chamber {chamber.Key}");
            chamber.Where(enemy => !enemy.Sleeping).Count().ShouldBe(chamber.Count(enemy => enemy.Pack == 2));
            level.Held(chamber.Key).ShouldBeTrue();
            level.Cleared(chamber.Key).ShouldBeFalse();
        }

        List<Gate> gates = [.. level.Gates.OrderBy(gate => gate.Seals)];
        gates.Select(gate => gate.Seals).ShouldBe([1, 2, 3, 4, 5]);
        gates.ShouldAllBe(gate => gate.Bars);

        foreach (Enemy enemy in level.Enemies.Where(enemy => enemy.Chamber == 1 && !enemy.Sleeping))
        {
            enemy.Take(new Hit(10000, HitKind.Execution, enemy.Position.X));
        }

        await Frames(60);

        (level.Cleared(1), level.Held(1), level.Cleared(2)).ShouldBe((true, false, false));
        gates.Select(gate => gate.Bars).ShouldBe([false, true, true, true, true]);

        field!.Enter(level, player!);
        await Frames(5);

        level.Held(1).ShouldBeTrue();
        gates.ShouldAllBe(gate => gate.Bars);
    }

    /// <summary>Chambers a trip had cleared before it was saved are found fallen, with their gates up.</summary>
    [Test]
    public async Task FindsClearedChambersFallen()
    {
        await Open(2, _ => 0);

        await Frames(60);

        (level!.Cleared(1), level.Cleared(2), level.Held(3)).ShouldBe((true, true, true));
        level.Gates.OrderBy(gate => gate.Seals).Select(gate => gate.Bars).ShouldBe([false, false, true, true, true]);
    }

    /// <summary>Every company stands within its chamber, short of the gate, and cannot be pelted from outside.</summary>
    [Test]
    public void KeepsEachCompanyInItsChamber()
    {
        level = GD.Load<PackedScene>("res://Scenes/Workings.tscn").Instantiate<Level>();
        Dictionary<int, float> gates = level.Gates.ToDictionary(gate => gate.Seals, gate => gate.Position.X);

        foreach (Enemy enemy in level.Enemies)
        {
            string what = enemy.Name;
            (float minimum, float maximum) = level.GroundSpan(enemy.Position, enemy.Footing);
            minimum.ShouldBeGreaterThan(enemy.WardedWestOf, what);
            maximum.ShouldBeLessThan(gates[enemy.Chamber], what);
            enemy.Warded(enemy.WardedWestOf - 1).ShouldBeTrue(what);
            enemy.Dormant.ShouldBeTrue(what);
        }
    }

    private async Task Open(int settled, Func<int, int> company)
    {
        level = GD.Load<PackedScene>("res://Scenes/Workings.tscn").Instantiate<Level>();
        foreach (Enemy enemy in level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Move = new Mock<IInputAxis>().Object;
        player.Jump = new Mock<IInput>().Object;
        player.Attack = new Mock<IInput>().Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(vitals);
        field = new Battlefield { Perception = new Perception(), Company = company };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        field.Settle(settled);
        player.Respawn(level.SpawnPoint);
        await Frames(5);
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
