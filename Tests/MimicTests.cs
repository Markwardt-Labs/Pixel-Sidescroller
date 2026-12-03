namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the mimic's disguise and habits, and springs the one in the real wilds scene.</summary>
internal sealed class MimicTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> down = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Enemy mimic = null!;

    /// <summary>Loads the wilds with only the mimic left in it.</summary>
    [Setup]
    public async Task Load()
    {
        down.Clear();
        level = GD.Load<PackedScene>("res://Scenes/Wilds.tscn").Instantiate<Level>();
        mimic = level.Enemies.Single(enemy => enemy.Kind == EnemyKind.Mimic);
        mimic.Brain = new EnemyBrain();
        foreach (Enemy other in level.Enemies.Where(enemy => enemy != mimic).ToList())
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
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(mimic.Position + new Vector2(-300, 0));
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

    /// <summary>It sits as a chest does, but for a glint now and then, however near someone looks or loud they are.</summary>
    [Test]
    public void LiesInWait()
    {
        EnemyBrain brain = Lying();
        HashSet<(int Row, int Column)> frames = [];

        brain.Hear(140);
        for (int i = 0; i < 600; i++)
        {
            EnemyStep step = brain.Step(new EnemyView(140, 0, 5), 1.0 / 60);
            frames.Add((step.Row, step.Column));
        }

        brain.Disguised.ShouldBeTrue();
        brain.X.ShouldBe(100);
        brain.Awareness.ShouldBe(0);
        frames.ShouldBe([(0, 0), (0, 1)], ignoreOrder: true);
    }

    /// <summary>The frame it waits in is the treasure chest to the pixel.</summary>
    [Test]
    public void LooksExactlyLikeAChest()
    {
        Image sheet = GD.Load<Texture2D>("res://Assets/Enemies/Mimic.png").GetImage();
        Image chest = GD.Load<Texture2D>("res://Assets/Props/TreasureChest.png").GetImage();
        for (int y = 0; y < 56; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                Color expected = x is >= 12 and < 53 && y >= 12 ? chest.GetPixel(x - 12, y - 12) : Colors.Transparent;
                Color found = sheet.GetPixel(x, y);
                (found.A8 == 0 ? Colors.Transparent : found).ShouldBe(expected.A8 == 0 ? Colors.Transparent : expected);
            }
        }
    }

    /// <summary>Standing by it springs it, after which it never looks like a chest while it hunts.</summary>
    [Test]
    public void SpringsOnWhoeverStandsByIt()
    {
        EnemyBrain brain = Lying();

        brain.Step(new EnemyView(120, 0, 0), 1.0 / 60);

        brain.Disguised.ShouldBeFalse();
        brain.State.ShouldBe(EnemyState.Alert);
        HashSet<(int Row, int Column)> frames = [];
        bool struck = false;
        for (int i = 0; i < 240; i++)
        {
            EnemyStep step = brain.Step(new EnemyView(125, 0, 5), 1.0 / 60);
            frames.Add((step.Row, step.Column));
            struck |= step.Strikes;
        }

        struck.ShouldBeTrue();
        frames.ShouldNotContain((0, 0));
        frames.ShouldNotContain((0, 1));
    }

    /// <summary>It hops after its quarry, and settles back into a chest once it has lost them.</summary>
    [Test]
    public void HopsAndSettlesAgain()
    {
        EnemyBrain brain = Lying();
        brain.Rouse(300);
        List<(float Moved, int Column)> hops = [];

        for (int i = 0; i < 120; i++)
        {
            float before = brain.X;
            EnemyStep step = brain.Step(new EnemyView(300, 0, 5), 1.0 / 60);
            if (step.Row == 1)
            {
                hops.Add((brain.X - before, step.Column));
            }
        }

        brain.X.ShouldBeGreaterThan(150);
        hops.Where(hop => hop.Moved > 0).ShouldAllBe(hop => hop.Column >= 1 && hop.Column <= 4);
        for (int i = 0; i < 900; i++)
        {
            brain.Step(new EnemyView(900, 0, 0), 1.0 / 60);
        }

        brain.Disguised.ShouldBeTrue();
        brain.FacingRight.ShouldBeTrue();
    }

    /// <summary>Frozen in mid-chase it is still plainly a monster.</summary>
    [Test]
    public void ShowsItsTeethWhenFrozen()
    {
        EnemyBrain brain = Lying();

        brain.Take(new Hit(5, HitKind.Frost, 60));

        EnemyStep step = brain.Step(new EnemyView(60, 0, 0), 1.0 / 60);
        brain.Disguised.ShouldBeFalse();
        (step.Row, step.Column).ShouldBe((0, 2));
    }

    /// <summary>Walking up to it in the wilds gives it away with a shout.</summary>
    [Test]
    public async Task IsUnmaskedByWalkingUpToIt()
    {
        mimic.Brain!.Disguised.ShouldBeTrue();
        field.GetChildren().OfType<Effect>().ShouldNotContain(effect => effect.Text == "MIMIC!");

        player.Respawn(mimic.Position + new Vector2(-18, -2));
        await Until(() => !mimic.Brain.Disguised);
        await Frames(2);

        field.GetChildren().OfType<Effect>().ShouldContain(effect => effect.Text == "MIMIC!");
        player.CanExecute.ShouldBeFalse();
    }

    /// <summary>A blade finds it out as well.</summary>
    [Test]
    public async Task IsUnmaskedByABlade()
    {
        player.Respawn(mimic.Position + new Vector2(-36, -2));
        player.Motor!.Face(true);
        await Frames(2);
        mimic.Brain!.Disguised.ShouldBeTrue();

        down.Add("attack");
        await Frames(1);
        down.Clear();
        await Until(() => mimic.Brain.Health < mimic.Brain.Stats.Health);
        await Frames(2);

        mimic.Brain.Disguised.ShouldBeFalse();
        field.GetChildren().OfType<Effect>().ShouldContain(effect => effect.Text == "MIMIC!");
    }

    // A mimic lying in wait at 100.
    private EnemyBrain Lying()
    {
        EnemyBrain brain = new();
        brain.Begin(EnemyKind.Mimic, 100, 0, 0, 500, true);
        return brain;
    }

    private async Task Until(Func<bool> done)
    {
        for (int i = 0; i < 120 && !done(); i++)
        {
            await Frames(1);
        }

        done().ShouldBeTrue();
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
