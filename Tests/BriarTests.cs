namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the rooted plant's habits, and fights one in the real Wilds scene.</summary>
internal sealed class BriarTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> down = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Vitals vitals = null!;
    private Enemy briar = null!;

    /// <summary>Loads the Wilds with one briar left in it.</summary>
    [Setup]
    public async Task Load()
    {
        down.Clear();
        vitals = new Vitals();
        level = GD.Load<PackedScene>("res://Scenes/Wilds.tscn").Instantiate<Level>();
        briar = level.Enemies.First(enemy => enemy.Kind == EnemyKind.Briar);
        briar.Brain = new EnemyBrain();
        foreach (Enemy other in level.Enemies.Where(enemy => enemy != briar).ToList())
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
        player.Combat = new PlayerCombat(vitals);
        field = new Battlefield { Perception = new Perception() };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(briar.Position + new Vector2(-300, 0));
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

    /// <summary>It stays rooted however it is hit or whoever it hunts.</summary>
    [Test]
    public void NeverLeavesItsRoot()
    {
        EnemyBrain brain = new();
        brain.Begin(EnemyKind.Briar, 100, 40, 0, 500, true);

        brain.Take(new Hit(1, HitKind.Heavy, 60, 22));
        for (int i = 0; i < 600; i++)
        {
            brain.Step(new EnemyView(450, 0, 1), 1.0 / 60);
        }

        brain.X.ShouldBe(100);
    }

    /// <summary>It spits at those who stand off and snaps at those who come close.</summary>
    [Test]
    public void SpitsFromAfarAndBitesUpClose()
    {
        Attacks(280).ShouldBe((true, false));
        Attacks(130).ShouldBe((false, true));
    }

    /// <summary>A seed met with a blade goes back, hits harder than it came and leaves the briar reeling.</summary>
    [Test]
    public async Task HasItsSeedBattedBack()
    {
        player.Respawn(briar.Position + new Vector2(-120, 0));
        player.Motor!.Face(true);
        await Until(() => Seed() is float x && x - player.Position.X < 70);

        down.Add("attack");
        await Frames(1);
        down.Clear();
        await Until(() => briar.Brain!.Health < briar.Brain.Stats.Health);

        briar.Brain!.Health.ShouldBe(briar.Brain.Stats.Health - 30);
        briar.Brain.State.ShouldBe(EnemyState.Staggered);
        vitals.Health.ShouldBe(vitals.Max);
    }

    /// <summary>Left alone, the seed lands.</summary>
    [Test]
    public async Task HitsWithItsSeed()
    {
        player.Respawn(briar.Position + new Vector2(-120, 0));
        player.Motor!.Face(true);

        await Until(() => vitals.Health < vitals.Max);

        vitals.Health.ShouldBe(vitals.Max - 10);
    }

    /// <summary>Fire does it twice the harm.</summary>
    [Test]
    public async Task BurnsReadily()
    {
        player.Respawn(briar.Position + new Vector2(-90, 0));
        player.Motor!.Face(true);
        await Frames(2);

        field.ThrowFlask(10);
        await Until(() => briar.Brain!.Health < briar.Brain.Stats.Health);

        briar.Brain!.Health.ShouldBe(briar.Brain.Stats.Health - 20);
        field.GetChildren().OfType<Effect>().ShouldContain(effect => effect.Text == "SCORCHED");
    }

    // What a briar rooted at 100 does over a few seconds with the player standing at a spot.
    private (bool Shot, bool Bit) Attacks(float at)
    {
        EnemyBrain brain = new();
        brain.Begin(EnemyKind.Briar, 100, 0, 100, 100, true);
        bool shot = false;
        bool bit = false;
        for (int i = 0; i < 240; i++)
        {
            EnemyStep step = brain.Step(new EnemyView(at, 0, 5), 1.0 / 60);
            shot |= step.Shoots;
            bit |= step.Strikes;
        }

        return (shot, bit);
    }

    private float? Seed() => field.Capture().Projectiles.Where(p => p.Kind == (int)ProjectileKind.Seed).Select(p => (float?)p.X).FirstOrDefault();

    private async Task Until(Func<bool> done)
    {
        for (int i = 0; i < 600 && !done(); i++)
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
