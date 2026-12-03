namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the powder kegs: what lights them, what their blast does and how they are shared.</summary>
internal sealed class KegTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> down = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Vitals vitals = null!;

    /// <summary>Loads the Wilds with only one skeleton in it.</summary>
    [Setup]
    public async Task Load()
    {
        down.Clear();
        level = GD.Load<PackedScene>("res://Scenes/Wilds.tscn").Instantiate<Level>();
        foreach (Enemy enemy in level.Enemies.ToList())
        {
            if (enemy.Name == "Skeleton")
            {
                enemy.Brain = new EnemyBrain();
                continue;
            }

            enemy.Free();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Move = new Mock<IInputAxis>().Object;
        player.Jump = new Mock<IInput>().Object;
        player.Attack = Held("attack");
        player.Secondary = Held("secondary");
        player.Crouch = Held("crouch");
        vitals = new Vitals();
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(vitals);
        field = new Battlefield { Perception = new Perception() };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(new Vector2(150, 358));
        await Frames(10);
    }

    /// <summary>Removes the scene.</summary>
    [Cleanup]
    public void Unload()
    {
        field.Free();
        player.Free();
        level.Free();
    }

    /// <summary>A swing lights the fuse, and there is time to get clear before it goes up.</summary>
    [Test]
    public async Task LightsAtABlowAndGoesUpLater()
    {
        Keg keg = level.Kegs.First();
        player.Respawn(keg.Position + new Vector2(-26, 0));
        player.Motor!.Face(true);
        await Frames(10);

        down.Add("attack");
        await Frames(25);
        down.Clear();

        keg.State.ShouldBe(KegState.Lit);
        keg.Lighter.ShouldBe(field.Self);
        keg.GetNode<Sprite2D>("Sprite").Frame.ShouldBeGreaterThan(0);
        player.Respawn(keg.Position + new Vector2(-150, 0));
        await Frames(80);

        keg.State.ShouldBe(KegState.Gone);
        keg.GetNode<Sprite2D>("Sprite").Visible.ShouldBeFalse();
        vitals.Health.ShouldBe(vitals.Max);
    }

    /// <summary>The blast hurts whoever stays and whatever else is near, and sets off the keg beside it.</summary>
    [Test]
    public async Task TakesEverythingNearWithIt()
    {
        List<Keg> kegs = [.. level.Kegs];
        Keg keg = kegs[2];
        Keg beside = kegs[3];
        Urn urn = level.Urns.Single(urn => urn.Name == "Urn2");
        Enemy skeleton = level.Enemies.Single();
        skeleton.Brain!.Snare(60);
        float health = skeleton.Brain.Health;
        Vector2 near = skeleton.Position + new Vector2(30, 0);
        Vector2 shift = near - keg.Position;
        keg.Position += shift;
        beside.Position += shift;
        urn.Position = beside.Position + new Vector2(24, 0);
        player.Respawn(keg.Position + new Vector2(16, 0));
        await Frames(10);
        float full = vitals.Health;

        keg.Light(field.Self, player.Position.X, true).ShouldBeTrue();
        await Frames(60);

        keg.State.ShouldBe(KegState.Gone);
        beside.State.ShouldBe(KegState.Gone);
        urn.Whole.ShouldBeFalse();
        skeleton.Brain.Health.ShouldBeLessThan(health);
        vitals.Health.ShouldBeLessThan(full);
    }

    /// <summary>An arrow lights one from across the way.</summary>
    [Test]
    public async Task LightsAtAnArrow()
    {
        Keg keg = level.Kegs.First();
        player.Respawn(keg.Position + new Vector2(-90, 0));
        player.Motor!.Face(true);
        await Frames(10);

        Perform(CombatEventKind.Arrow, HitKind.Arrow, 5, 380);
        await Frames(30);

        keg.State.ShouldBe(KegState.Lit);
    }

    /// <summary>A bolt of fire leaves hardly a moment.</summary>
    [Test]
    public async Task GoesUpAlmostAtOnceToFire()
    {
        Keg keg = level.Kegs.First();
        player.Respawn(keg.Position + new Vector2(-110, 0));
        player.Motor!.Face(true);
        await Frames(10);

        Perform(CombatEventKind.Firebolt, HitKind.Fire, 18, 330);
        await Frames(35);

        keg.State.ShouldBe(KegState.Gone);
    }

    /// <summary>Frost puts a burning fuse out.</summary>
    [Test]
    public async Task IsSnuffedByFrost()
    {
        Keg keg = level.Kegs.First();
        player.Respawn(keg.Position + new Vector2(-50, 0));
        await Frames(10);
        keg.Light(field.Self, player.Position.X);

        field.Perform(field.Local(), new Deed { Move = new Move { Kind = (int)CombatEventKind.FrostNova, Damage = 12, Reach = 96, Hit = (int)HitKind.Frost } });
        await Frames(90);

        keg.State.ShouldBe(KegState.Standing);
        keg.GetNode<Sprite2D>("Sprite").Frame.ShouldBe(0);
    }

    /// <summary>Another is stood in its place in time.</summary>
    [Test]
    public void IsReplaced()
    {
        Keg keg = level.Kegs.First();
        keg.Light(1, 0);
        keg.Advance(2).ShouldBeTrue();
        keg.State.ShouldBe(KegState.Gone);
        keg.Light(1, 0).ShouldBeFalse();

        keg.Advance(100).ShouldBeFalse();

        keg.State.ShouldBe(KegState.Standing);
    }

    /// <summary>Those mirroring a level are shown its kegs as the simulating player has them.</summary>
    [Test]
    public void IsReported()
    {
        Keg keg = level.Kegs.First();
        keg.Light(1, 0);
        double left = keg.Remaining;

        WorldUpdate world = field.Capture();
        keg.Restore();
        field.Mirrored = true;
        field.Reflect(world);

        world.Kegs.Count.ShouldBe(level.Kegs.Count());
        keg.State.ShouldBe(KegState.Lit);
        keg.Remaining.ShouldBe(left, 0.01);
    }

    /// <summary>Every keg stands on solid ground, clear of chests, doors and waystones.</summary>
    [Test]
    public void IsPlacedSensibly()
    {
        List<Keg> kegs = [.. level.Kegs];
        kegs.ShouldNotBeEmpty();
        foreach (Keg keg in kegs)
        {
            level.Covered(keg.Position + new Vector2(0, 4)).ShouldBeTrue(keg.Name);
            level.ChestAt(keg.Position).ShouldBeNull(keg.Name);
            level.DoorAt(keg.Position).ShouldBeNull(keg.Name);
            level.WaystoneAt(keg.Position).ShouldBeNull(keg.Name);
        }
    }

    private void Perform(CombatEventKind kind, HitKind hit, float damage, float speed)
        => field.Perform(field.Local(), new Deed { Move = new Move { Kind = (int)kind, Damage = damage, Speed = speed, Hit = (int)hit } });

    private IInput Held(string name)
    {
        Mock<IInput> input = new Mock<IInput>();
        input.Setup(i => i.IsJustPressed()).Returns(() => down.Contains(name));
        input.Setup(i => i.IsPressed()).Returns(() => down.Contains(name));
        return input.Object;
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
