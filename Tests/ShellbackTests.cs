namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the armoured beetle's shell and habits, and fights one in the real cave scene.</summary>
internal sealed class ShellbackTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> down = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Enemy beetle = null!;

    /// <summary>Loads the cave with one shellback left in it.</summary>
    [Setup]
    public async Task Load()
    {
        down.Clear();
        level = GD.Load<PackedScene>("res://Scenes/Cave.tscn").Instantiate<Level>();
        beetle = level.Enemies.First(enemy => enemy.Kind == EnemyKind.Shellback);
        beetle.Brain = new EnemyBrain();
        beetle.PatrolRange = 0;
        foreach (Enemy other in level.Enemies.Where(enemy => enemy != beetle).ToList())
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
        player.Respawn(beetle.Position + new Vector2(-300, 0));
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

    /// <summary>Its shell turns blades and arrows from in front, and nothing else.</summary>
    [Test]
    public void TurnsBlowsFromInFront()
    {
        EnemyBrain brain = Facing();

        foreach (HitKind kind in new[] { HitKind.Light, HitKind.Finisher, HitKind.Arrow })
        {
            Hit met = brain.Meet(new Hit(20, kind, 140, 5));
            met.Glanced.ShouldBeTrue();
            met.Damage.ShouldBe(3, 0.001);
            met.Knockback.ShouldBe(0);
            brain.Meet(new Hit(20, kind, 60, 5)).ShouldBe(new Hit(20, kind, 60, 5));
        }

        foreach (HitKind kind in new[] { HitKind.Heavy, HitKind.Fire, HitKind.Frost, HitKind.Lightning, HitKind.Execution })
        {
            brain.Meet(new Hit(20, kind, 140)).Glanced.ShouldBeFalse();
        }
    }

    /// <summary>A glancing blow is not felt, but does give the attacker away.</summary>
    [Test]
    public void IsNotShakenByAGlancingBlow()
    {
        EnemyBrain brain = Facing();

        brain.Take(brain.Meet(new Hit(20, HitKind.Finisher, 140, 14)));

        brain.State.ShouldBe(EnemyState.Alert);
        brain.X.ShouldBe(100);
        brain.Health.ShouldBe(brain.Stats.Health - 3, 0.001);
    }

    /// <summary>A heavy blow throws it on its back, where its legs flail and its shell no longer helps.</summary>
    [Test]
    public void IsThrownOnItsBackByAHeavyBlow()
    {
        EnemyBrain brain = Facing();

        brain.Take(new Hit(10, HitKind.Heavy, 140));
        HashSet<(int Row, int Column)> frames = [];
        for (int i = 0; i < 170; i++)
        {
            EnemyStep step = brain.Step(new EnemyView(140, 0, 0), 1.0 / 60);
            frames.Add((step.Row, step.Column));
        }

        brain.Helpless.ShouldBeTrue();
        frames.ShouldBe([(3, 1), (3, 2)], ignoreOrder: true);
        brain.Meet(new Hit(10, HitKind.Light, 140)).Glanced.ShouldBeFalse();
        for (int i = 0; i < 20; i++)
        {
            brain.Step(new EnemyView(140, 0, 0), 1.0 / 60);
        }

        brain.Helpless.ShouldBeFalse();
    }

    /// <summary>The last blow of a combo from behind only makes it flinch.</summary>
    [Test]
    public void IsNotFlippedByAFinisher()
    {
        EnemyBrain brain = Facing();

        brain.Take(new Hit(10, HitKind.Finisher, 60));

        brain.State.ShouldBe(EnemyState.Hurt);
    }

    /// <summary>It is slow to turn about on someone who gets behind it.</summary>
    [Test]
    public void IsSlowToTurnAbout()
    {
        EnemyBrain brain = Facing();
        brain.Rouse(140);

        for (int i = 0; i < 40; i++)
        {
            brain.Step(new EnemyView(60, 0, 5), 1.0 / 60);
        }

        brain.FacingRight.ShouldBeTrue();
        for (int i = 0; i < 20; i++)
        {
            brain.Step(new EnemyView(60, 0, 5), 1.0 / 60);
        }

        brain.FacingRight.ShouldBeFalse();
    }

    /// <summary>A blade met head on only rings off it.</summary>
    [Test]
    public async Task RingsUnderABladeFromInFront()
    {
        await Approach(beetle.FacesLeft);

        down.Add("attack");
        await Frames(1);
        down.Clear();
        await Until(() => beetle.Brain!.Health < beetle.Brain.Stats.Health);

        beetle.Brain!.Health.ShouldBeGreaterThan(beetle.Brain.Stats.Health - 4);
        field.GetChildren().OfType<Effect>().ShouldContain(effect => effect.Text == "TINK");
    }

    /// <summary>A blade from behind bites as deep as ever.</summary>
    [Test]
    public async Task IsSoftBehind()
    {
        await Approach(!beetle.FacesLeft);

        down.Add("attack");
        await Frames(1);
        down.Clear();
        await Until(() => beetle.Brain!.Health < beetle.Brain.Stats.Health);

        beetle.Brain!.Health.ShouldBeLessThan(beetle.Brain.Stats.Health - 6);
        field.GetChildren().OfType<Effect>().ShouldNotContain(effect => effect.Text == "TINK");
    }

    // A shellback standing at 100 and facing right.
    private EnemyBrain Facing()
    {
        EnemyBrain brain = new();
        brain.Begin(EnemyKind.Shellback, 100, 0, 0, 500, true);
        return brain;
    }

    // Stands the player a blade's length from the beetle, on one side of it, facing it.
    private async Task Approach(bool fromLeft)
    {
        player.Respawn(beetle.Position + new Vector2(fromLeft ? -30 : 30, -2));
        player.Motor!.Face(fromLeft);
        await Frames(2);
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
