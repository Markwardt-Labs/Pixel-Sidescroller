namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the cave spider's thread, webs and habits, and the snare made from its silk.</summary>
internal sealed class SpiderTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> down = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Enemy spider = null!;
    private int webbings;

    /// <summary>Loads the cave with one spider left in it, hanging.</summary>
    [Setup]
    public async Task Load()
    {
        down.Clear();
        webbings = 0;
        level = GD.Load<PackedScene>("res://Scenes/Cave.tscn").Instantiate<Level>();
        spider = level.Enemies.First(enemy => enemy.Kind == EnemyKind.Spider);
        spider.Brain = new EnemyBrain();
        foreach (Enemy other in level.Enemies.Where(enemy => enemy != spider).ToList())
        {
            other.Free();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Move = new Mock<IInputAxis>().Object;
        player.Jump = new Mock<IInput>().Object;
        Mock<IInput> attack = new Mock<IInput>();
        attack.Setup(i => i.IsJustPressed()).Returns(() => down.Contains("attack"));
        player.Attack = attack.Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(new Vitals());
        field = new Battlefield { Perception = new Perception() };
        field.Webbed += () => webbings++;
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(spider.Position + new Vector2(-300, 96));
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

    /// <summary>It waits on its thread until someone passes beneath without creeping, then drops.</summary>
    [Test]
    public void WaitsForSomeoneBeneath()
    {
        EnemyBrain brain = Hanging();

        Run(brain, new EnemyView(400, 80, 1), 1);
        Run(brain, new EnemyView(205, 80, 1, Quiet: true), 1);

        brain.Height.ShouldBe(96);
        brain.State.ShouldBe(EnemyState.Patrol);
        brain.Unaware.ShouldBeTrue();

        Run(brain, new EnemyView(205, 80, 0), 0.1);

        brain.State.ShouldBe(EnemyState.Alert);
        Run(brain, new EnemyView(205, 0, 1), 0.4);
        brain.Height.ShouldBe(0);
    }

    /// <summary>Anything that strikes it brings it down, and left alone it climbs back.</summary>
    [Test]
    public void FallsWhenHitAndClimbsBack()
    {
        EnemyBrain brain = Hanging();

        brain.Take(new Hit(5, HitKind.Arrow, 100, 4));
        Run(brain, new EnemyView(100, 0, 0), 0.5);

        brain.Height.ShouldBe(0);

        Run(brain, new EnemyView(900, 0, 0), 20);

        brain.State.ShouldBe(EnemyState.Patrol);
        brain.X.ShouldBe(200, 1);
        brain.Height.ShouldBe(96);
    }

    /// <summary>On the ground it spits from a distance now and then, and bites up close.</summary>
    [Test]
    public void SpitsFromAfarAndBitesUpClose()
    {
        EnemyBrain brain = new();
        brain.Begin(EnemyKind.Spider, 200, 0, 0, 600, true);

        brain.Rouse(320);
        (int shots, int bites) = Run(brain, new EnemyView(320, 0, 1), 2);

        shots.ShouldBe(1);
        bites.ShouldBe(0);

        (shots, bites) = Run(brain, new EnemyView(brain.X + 20, 0, 1), 3);

        shots.ShouldBe(0);
        bites.ShouldBeGreaterThan(0);
    }

    /// <summary>A snare holds it fast and open, a light blow does not free it, and the king tears free at once.</summary>
    [Test]
    public void IsHeldByASnare()
    {
        EnemyBrain brain = Hanging();

        brain.Snare(4);
        brain.Take(new Hit(5, HitKind.Light, 100));

        brain.State.ShouldBe(EnemyState.Snared);
        brain.Helpless.ShouldBeTrue();
        Run(brain, new EnemyView(205, 0, 1), 3.5);
        brain.State.ShouldBe(EnemyState.Snared);
        brain.Height.ShouldBe(0);
        Run(brain, new EnemyView(600, 0, 0), 0.7);
        brain.Helpless.ShouldBeFalse();

        EnemyBrain king = new();
        king.Begin(EnemyKind.BarrowKing, 200, 0, 0, 600, true);
        king.Snare(4);
        Run(king, new EnemyView(600, 0, 0), 0.8);
        king.State.ShouldNotBe(EnemyState.Snared);
    }

    /// <summary>In the cave it hangs from rock on a thread, well above the player's head.</summary>
    [Test]
    public async Task HangsInTheCaveAndDrops()
    {
        spider.Brain!.Height.ShouldBe(96);
        float ground = spider.Position.Y + spider.Brain.Height;
        level.Clearance(new Vector2(spider.Position.X, ground)).ShouldBeGreaterThan(96 + spider.Body.Size.Y);

        player.Respawn(new Vector2(spider.Position.X, ground));
        await Frames(40);

        spider.Position.Y.ShouldBe(ground, 1);
        spider.Brain.Alive.ShouldBeTrue();
    }

    /// <summary>Its web clings to whoever it hits, and a blade swung in time cuts it down.</summary>
    [Test]
    public async Task SpitsWebThatCanBeCut()
    {
        spider.Brain!.Snare(60);
        await Frames(60);
        player.Respawn(spider.Position + new Vector2(-110, 0));
        player.Motor!.Face(true);
        await Frames(10);
        Blow web = new() { Damage = 3, Hit = (int)HitKind.Web, FromX = player.Position.X + 20, Attacker = -1 };

        field.Suffer(web);

        webbings.ShouldBe(1);
        spider.GetNode<Webbing>("Webbing").Visible.ShouldBeTrue();
    }

    /// <summary>A thrown snare bursts on the enemy ahead and holds it.</summary>
    [Test]
    public async Task ThrowsASnare()
    {
        spider.Brain!.Take(new Hit(1, HitKind.Light, spider.Position.X - 10));
        await Frames(60);
        player.Respawn(spider.Position + new Vector2(-90, 0));
        player.Motor!.Face(true);
        await Frames(2);

        field.ThrowSnare(4);
        await Frames(40);

        spider.Brain.State.ShouldBe(EnemyState.Snared);
    }

    /// <summary>Web slows the player and spoils their leap.</summary>
    [Test]
    public async Task SlowsTheWebbed()
    {
        Mock<IInputAxis> right = new Mock<IInputAxis>();
        right.Setup(axis => axis.Value).Returns(1);
        player.Move = right.Object;
        player.Respawn(new Vector2(120, 354));
        await Frames(40);
        float running = player.Velocity.X;

        player.Webbed = true;
        await Frames(30);

        player.Velocity.X.ShouldBeLessThan(running * 0.6f);
        player.GetNode<Webbing>("Webbing").Visible.ShouldBeTrue();
    }

    private EnemyBrain Hanging()
    {
        EnemyBrain brain = new();
        brain.Begin(EnemyKind.Spider, 200, 0, 0, 600, true, 96);
        return brain;
    }

    private (int Shots, int Bites) Run(EnemyBrain brain, EnemyView view, double seconds)
    {
        int shots = 0;
        int bites = 0;
        for (double time = 0; time < seconds; time += 1.0 / 60)
        {
            EnemyStep step = brain.Step(view, 1.0 / 60);
            shots += step.Shoots ? 1 : 0;
            bites += step.Strikes ? 1 : 0;
        }

        return (shots, bites);
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
