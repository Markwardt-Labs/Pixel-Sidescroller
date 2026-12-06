namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Holds trials in the real pit scene.</summary>
internal sealed class PitTests(Node testScene) : TestClass(testScene)
{
    private readonly List<Sound> heard = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;

    /// <summary>Loads the pit and stands the player at its gong.</summary>
    [Setup]
    public async Task Load()
    {
        heard.Clear();
        level = GD.Load<PackedScene>("res://Scenes/Pit.tscn").Instantiate<Level>();
        foreach (Enemy enemy in level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Move = new Mock<IInputAxis>().Object;
        player.Jump = new Mock<IInput>().Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(new Vitals());
        Sounds sounds = new();
        sounds.Played += heard.Add;
        field = new Battlefield { Perception = new Perception(), Sounds = sounds, Gauntlet = new Gauntlet() };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(level.GetNode<Station>("Stations/Gong").Position);
        await Frames(5);
    }

    /// <summary>Removes the scene.</summary>
    [Cleanup]
    public void Unload()
    {
        field.Free();
        player.Free();
        level.Free();
    }

    /// <summary>Its challengers wait out of sight, in numbered waves, and it has its keeper, gong and way up.</summary>
    [Test]
    public void KeepsItsChallengersWaiting()
    {
        new[] { 1, 2, 3, 4 }.Select(level.Waves).ShouldBe([3, 4, 4, 4]);
        level.Enemies.ShouldAllBe(enemy => enemy.Dormant && enemy.Sleeping && !enemy.Visible && enemy.Trial > 0 && enemy.Wave > 0);
        foreach (int tier in new[] { 1, 2, 3, 4 })
        {
            Enumerable.Range(1, level.Waves(tier)).ShouldAllBe(wave => level.Enemies.Any(enemy => enemy.Trial == tier && enemy.Wave == wave));
        }

        level.Npcs.Select(npc => npc.Character).ShouldBe(["pit_master"]);
        level.GetNode<Station>("Stations/Gong").Kind.ShouldBe(StationKind.Gong);
        level.Hostile.ShouldBeTrue();
        field.CanTrial.ShouldBeTrue();

        Door up = level.Door("Exit");
        Level tavern = GD.Load<PackedScene>("res://Scenes/Tavern.tscn").Instantiate<Level>();
        (up.Destination, up.DestinationDoor).ShouldBe((Location.Tavern, "Cellar"));
        (tavern.Door("Cellar").Destination, tavern.Door("Cellar").DestinationDoor).ShouldBe((Location.Pit, "Exit"));
        tavern.Free();
    }

    /// <summary>The gong starts the waves, each comes only when the one before has fallen, and the last wins it.</summary>
    [Test]
    public async Task RunsATrialWaveByWave()
    {
        field.StartTrial(1);

        heard.ShouldContain(Sound.Gong);
        (field.Trial.Stage, field.Trial.Waves, field.CanTrial).ShouldBe((TrialStage.Gathering, 3, false));
        for (int wave = 1; wave <= 3; wave++)
        {
            await Pass(3.1);
            (field.Trial.Stage, field.Trial.Wave).ShouldBe((TrialStage.Fighting, wave));
            Awake().ShouldBe(level.Enemies.Where(enemy => enemy.Trial == 1 && enemy.Wave == wave).ToList(), true);
            Fell();
            await Pass(0.1);
        }

        field.Trial.Stage.ShouldBe(TrialStage.Won);
        field.CanTrial.ShouldBeTrue();

        field.StartTrial(1);
        level.Enemies.ShouldAllBe(enemy => enemy.Sleeping && enemy.Brain!.Alive);
        field.Trial.Wave.ShouldBe(0);
    }

    /// <summary>Starting over after leaving finds the pit quiet again.</summary>
    [Test]
    public async Task EndsWhenThePlayerStartsOver()
    {
        field.StartTrial(2);
        await Pass(2.1);
        Awake().Count.ShouldBe(2);

        field.Enter(level, player);

        field.Trial.Stage.ShouldBe(TrialStage.Idle);
        await Frames(2);
        Awake().ShouldBeEmpty();
        field.CanTrial.ShouldBeTrue();
    }

    /// <summary>A trial there is no pit for, or a second one on top of the first, is not started.</summary>
    [Test]
    public void StartsOnlyOneTrial()
    {
        field.StartTrial(7);
        field.Trial.Stage.ShouldBe(TrialStage.Idle);

        field.StartTrial(1);
        field.StartTrial(2);

        field.Trial.Tier.ShouldBe(1);
    }

    /// <summary>A mirrored player asks for a trial, and sees it as the simulating player reports it.</summary>
    [Test]
    public void SharesTheTrial()
    {
        List<Deed> asked = [];
        field.Asked += asked.Add;
        field.Shared = true;
        field.Mirrored = true;

        field.StartTrial(2);

        asked.Select(deed => (deed.WhatCase, deed.Trial)).ShouldBe([(Deed.WhatOneofCase.Trial, 2)]);
        field.Trial.Stage.ShouldBe(TrialStage.Idle);

        WorldUpdate world = field.Capture();
        (world.TrialTier, world.TrialWave, world.TrialWaves, world.TrialStage, world.TrialSeconds) = (2, 3, 4, (int)TrialStage.Fighting, 21);
        field.Reflect(world);
        field.Trial.ShouldBe(new TrialState(2, 3, 4, TrialStage.Fighting, 21));

        field.Mirrored = false;
        WorldUpdate own = field.Capture();
        (own.TrialTier, own.TrialWave, own.TrialStage).ShouldBe((2, 3, (int)TrialStage.Fighting));
    }

    /// <summary>The simulating player strikes the gong for whoever asks.</summary>
    [Test]
    public void StrikesTheGongForAnother()
    {
        field.Perform(new Fighter { Id = 2 }, new Deed { Trial = 3 });

        (field.Trial.Tier, field.Trial.Stage).ShouldBe((3, TrialStage.Gathering));
    }

    /// <summary>What a fighter knows well, they hurt more.</summary>
    [Test]
    public async Task HurtsWhatIsWellKnownMore()
    {
        field.StartTrial(1);
        await Pass(2.1);
        Fell();
        await Pass(0.1);
        await Pass(3.1);
        List<Enemy> pair = [.. Awake().Where(enemy => enemy.Kind == EnemyKind.Skeleton).OrderBy(enemy => enemy.Position.X)];
        pair.Count.ShouldBe(2);
        Enemy near = pair[0];

        float plain = Strike(near, default);
        float practised = Strike(near, default(MasterySet).With(EnemyKind.Skeleton, 2));

        plain.ShouldBe(10, 0.001f);
        practised.ShouldBe(11.6f, 0.001f);
    }

    private float Strike(Enemy target, MasterySet mastery)
    {
        float before = target.Brain!.Health;
        Fighter actor = new() { Id = 2, Position = target.Position + new Vector2(-40, 0), Mastery = mastery };
        field.Perform(actor, new Deed { Move = new Move { Kind = (int)CombatEventKind.Lightning, Damage = 10, Reach = 100 } });
        return before - target.Brain.Health;
    }

    private List<Enemy> Awake()
        => [.. level.Enemies.Where(enemy => !enemy.Sleeping && enemy.Brain!.Alive)];

    private void Fell()
    {
        foreach (Enemy enemy in Awake())
        {
            enemy.Take(new Hit(10000, HitKind.Execution, 0));
        }
    }

    // Moves the fight on without waiting for it, which a whole trial would take too long over.
    private async Task Pass(double seconds)
    {
        field._PhysicsProcess(seconds);
        await Frames(1);
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
