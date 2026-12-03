namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the stone golem's armour and its one blow, and sets it loose in the real Wilds.</summary>
internal sealed class GolemTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Blades and arrows glance off it from either side, until it is reeling.</summary>
    [Test]
    public void TurnsBladesFromEitherSide()
    {
        EnemyBrain brain = Golem();

        foreach (float from in new float[] { 60, 140 })
        {
            Hit met = brain.Meet(new Hit(20, HitKind.Light, from, 5));
            (met.Glanced, met.Damage, met.Knockback).ShouldBe((true, 5, 0));
        }

        brain.Meet(new Hit(20, HitKind.Heavy, 60)).Glanced.ShouldBeFalse();
        brain.Meet(new Hit(20, HitKind.Lightning, 60)).Glanced.ShouldBeFalse();
        brain.Take(new Hit(20, HitKind.Heavy, 60));
        brain.Meet(new Hit(20, HitKind.Light, 60)).Glanced.ShouldBeFalse();
    }

    /// <summary>It sends a wave from a distance, and its fists strike only whoever is right under them.</summary>
    [Test]
    public void SlamsFromAfarAndCrushesClose()
    {
        EnemyStep far = Blow(80);
        (far.Slams, far.Strikes).ShouldBe((true, false));

        EnemyStep near = Blow(12);
        (near.Slams, near.Strikes).ShouldBe((true, true));
    }

    /// <summary>Its sheet has every frame its wits ask for, and it stands on the ground where it is posted.</summary>
    [Test]
    public async Task StandsInTheWildsAndSendsRocksAlongTheGround()
    {
        Level level = GD.Load<PackedScene>("res://Scenes/Wilds.tscn").Instantiate<Level>();
        Enemy golem = level.Enemies.First(enemy => enemy.Kind == EnemyKind.Golem);
        golem.Brain = new EnemyBrain();
        golem.PatrolRange = 0;
        foreach (Enemy other in level.Enemies.Where(enemy => enemy != golem).ToList())
        {
            other.Free();
        }

        Player player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Move = new Mock<IInputAxis>().Object;
        player.Jump = new Mock<IInput>().Object;
        player.Attack = new Mock<IInput>().Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(new Vitals());
        Battlefield field = new() { Perception = new Perception() };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(golem.Position + new Vector2(-80, 0));
        Sprite2D sprite = golem.GetNode<Sprite2D>("Sprite");
        (sprite.Texture.GetWidth(), sprite.Texture.GetHeight()).ShouldBe((576, 384));

        golem.Brain.Rouse(player.Position.X);
        bool rocks = false;
        for (int i = 0; i < 240 && !rocks; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
            rocks = field.GetChildren().OfType<Projectile>().Any(shot => shot.Kind == ProjectileKind.Quake);
        }

        rocks.ShouldBeTrue();
        golem.Position.Y.ShouldBe(358, 0.5);
        field.Free();
        player.Free();
        level.Free();
    }

    // A golem standing at 100 and facing right.
    private EnemyBrain Golem()
    {
        EnemyBrain brain = new();
        brain.Begin(EnemyKind.Golem, 100, 0, 0, 500, true);
        return brain;
    }

    // The step on which a roused golem brings its fists down on someone so far off.
    private EnemyStep Blow(float distance)
    {
        EnemyBrain brain = Golem();
        brain.Rouse(100 + distance);
        for (int i = 0; i < 300; i++)
        {
            EnemyStep step = brain.Step(new EnemyView(brain.X + distance, 0, 5), 1.0 / 60);
            if (step.Slams)
            {
                return step;
            }
        }

        throw new InvalidOperationException("It never struck.");
    }
}
