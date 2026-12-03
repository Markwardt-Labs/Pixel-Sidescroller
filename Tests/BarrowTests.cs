namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Fights the boss and the bats in the real barrow scene.</summary>
internal sealed class BarrowTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> down = [];
    private readonly HashSet<string> tapped = [];
    private readonly List<Sound> heard = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Vitals vitals = null!;
    private Enemy king = null!;
    private float steer;

    private IReadOnlyList<Enemy> Brood => [.. level.Enemies.Where(enemy => enemy.Dormant)];

    /// <summary>Loads the barrow with the jump button under the test's control.</summary>
    [Setup]
    public async Task Load()
    {
        down.Clear();
        tapped.Clear();
        heard.Clear();
        steer = 0;
        vitals = new Vitals();
        level = GD.Load<PackedScene>("res://Scenes/Barrow.tscn").Instantiate<Level>();
        foreach (Enemy enemy in level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        Mock<IInputAxis> axis = new Mock<IInputAxis>();
        axis.Setup(a => a.Value).Returns(() => steer);
        player.Move = axis.Object;
        player.Jump = Input("jump");
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(vitals);
        Sounds sounds = new();
        sounds.Played += heard.Add;
        field = new Battlefield { Perception = new Perception(), Sounds = sounds };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(level.GetNode<Marker2D>("Checkpoints/Entry").Position);
        king = level.Enemies.Single(enemy => enemy.Kind == EnemyKind.BarrowKing);
        await Frames(20);
    }

    /// <summary>Removes the scene.</summary>
    [Cleanup]
    public void Unload()
    {
        field.Free();
        player.Free();
        level.Free();
    }

    /// <summary>Everything stands on ground it can walk, bats hang above it, and the brood is out of sight.</summary>
    [Test]
    public async Task PlacesItsEnemies()
    {
        await Frames(120);

        foreach (Enemy enemy in level.Enemies)
        {
            (float minimum, float maximum) = level.GroundSpan(new Vector2(enemy.Position.X, 354));
            maximum.ShouldBeGreaterThan(minimum, enemy.Name);
            enemy.Position.Y.ShouldBe(enemy.Brain!.Stats.Flies || enemy.Brain.Stats.Hangs ? 354 - enemy.Brain.Height : 354, 1, enemy.Name);
        }

        level.Enemies.Where(enemy => enemy.Kind == EnemyKind.Bat && !enemy.Dormant).ShouldAllBe(bat => bat.Position.Y < 330);
        Brood.Count.ShouldBe(2);
        Brood.ShouldAllBe(bat => bat.Sleeping && !bat.Visible);
        field.Boss.ShouldBeNull();
        level.GroundSpan(king.Position).Minimum.ShouldBeGreaterThan(1100);
    }

    /// <summary>The king is the boss from the moment it takes up the fight, and is announced once.</summary>
    [Test]
    public async Task HeraldsTheKing()
    {
        await Approach(180);

        await Frames(30);

        field.Boss.ShouldBeSameAs(king);
        heard.Count(sound => sound == Sound.Roar).ShouldBe(1);
    }

    /// <summary>The wave the king strikes from the floor hurts whoever stands in its way.</summary>
    [Test]
    public async Task SendsAWaveAlongTheGround()
    {
        await Approach(180);

        await Until(() => heard.Contains(Sound.Slam), 240);
        vitals.Health.ShouldBe(vitals.Max);
        await Until(() => vitals.Health < vitals.Max, 90);

        vitals.Health.ShouldBeLessThan(vitals.Max);
    }

    /// <summary>A jump timed to the wave clears it.</summary>
    [Test]
    public async Task LetsTheWaveBeJumped()
    {
        await Approach(180);
        await Until(() => heard.Contains(Sound.Slam), 240);
        Projectile wave = field.GetChildren().OfType<Projectile>().Single(shot => shot.Kind == ProjectileKind.Shockwave);
        await Until(() => Math.Abs(wave.Position.X - player.Position.X) < 40, 90);

        down.Add("jump");
        tapped.Add("jump");
        await Frames(2);
        tapped.Clear();
        await Frames(30);

        vitals.Health.ShouldBe(vitals.Max);
    }

    /// <summary>A dodge timed to the wave goes through it.</summary>
    [Test]
    public async Task LetsTheWaveBeDodged()
    {
        player.Dodge = Input("dodge");
        await Approach(180);
        await Until(() => heard.Contains(Sound.Slam), 240);
        Projectile wave = field.GetChildren().OfType<Projectile>().Single(shot => shot.Kind == ProjectileKind.Shockwave);
        await Until(() => Math.Abs(wave.Position.X - player.Position.X) < 30, 90);

        // Forward, so that the dodge goes through the wave and not away from it.
        steer = 1;
        tapped.Add("dodge");
        await Frames(2);
        tapped.Clear();
        steer = 0;
        await Frames(30);

        heard.ShouldContain(Sound.Dodge);
        vitals.Health.ShouldBe(vitals.Max);
        player.Combat!.Riposting.ShouldBeTrue();
    }

    /// <summary>From behind the sill, where the king cannot follow, nothing reaches it.</summary>
    [Test]
    public async Task WardsTheKingAgainstTheSafeSpot()
    {
        float health = king.Brain!.Health;
        king.Warded(1100).ShouldBeTrue();
        king.Warded(1200).ShouldBeFalse();
        level.GroundSpan(king.Position).Minimum.ShouldBeGreaterThanOrEqualTo(king.WardedWestOf);

        player.Respawn(new Vector2(1100, 354));
        player.Motor!.Face(true);
        king.Position = new Vector2(1160, 354);
        field.ThrowFlask(40);
        await Frames(60);

        king.Brain.Health.ShouldBe(health);
    }

    /// <summary>Pressed to half its health the king calls its brood, and they come out hunting.</summary>
    [Test]
    public async Task CallsItsBrood()
    {
        await Approach(180);

        king.Take(new Hit(king.Brain!.Stats.Health * 0.6f, HitKind.Light, 0));
        await Frames(5);

        Brood.ShouldAllBe(bat => !bat.Sleeping && bat.Visible && !bat.Brain!.Unaware);
        king.Brain.Enraged.ShouldBeTrue();
        field.Enter(level, player);
        Brood.ShouldAllBe(bat => bat.Sleeping && !bat.Visible);
        king.Brain.Health.ShouldBe(king.Brain.Stats.Health);
    }

    /// <summary>A fallen king is reported, hailed and no longer the boss.</summary>
    [Test]
    public async Task EndsTheFightWhenTheKingFalls()
    {
        List<Enemy> fallen = [];
        field.EnemyDefeated += fallen.Add;
        await Approach(60);
        king.Take(new Hit(king.Brain!.Health - 1, HitKind.Light, 0));

        field.ThrowFlask(40);
        await Frames(60);

        king.Brain.Alive.ShouldBeFalse();
        fallen.ShouldContain(king);
        heard.ShouldContain(Sound.Victory);
        field.Boss.ShouldBeNull();
    }

    // Puts the player this far in front of the king, who turns on them.
    private async Task Approach(float distance)
    {
        player.Respawn(new Vector2(king.Position.X - distance, 354));
        player.Motor!.Face(true);
        await Frames(2);
        king.Brain!.Rouse(player.Position.X);
    }

    private IInput Input(string name)
    {
        Mock<IInput> input = new Mock<IInput>();
        input.Setup(i => i.IsPressed()).Returns(() => down.Contains(name));
        input.Setup(i => i.IsJustPressed()).Returns(() => tapped.Contains(name));
        return input.Object;
    }

    private async Task Until(Func<bool> met, int frames)
    {
        for (int i = 0; i < frames && !met(); i++)
        {
            await Frames(1);
        }

        met().ShouldBeTrue();
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
