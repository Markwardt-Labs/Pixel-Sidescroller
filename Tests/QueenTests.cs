namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Calls up and fights the Slime Queen in the real cave scene.</summary>
internal sealed class QueenTests(Node testScene) : TestClass(testScene)
{
    private readonly List<Sound> heard = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Vitals vitals = null!;
    private Enemy queen = null!;
    private QueensFont font = null!;
    private int poisonings;

    private IReadOnlyList<Enemy> Brood => [.. level.Enemies.Where(enemy => enemy.Dormant && enemy.Kind == EnemyKind.Slime)];

    /// <summary>Loads the cave and stands the player by the font.</summary>
    [Setup]
    public async Task Load()
    {
        heard.Clear();
        poisonings = 0;
        vitals = new Vitals();
        level = GD.Load<PackedScene>("res://Scenes/Cave.tscn").Instantiate<Level>();
        foreach (Enemy enemy in level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Move = new Mock<IInputAxis>().Object;
        player.Jump = new Mock<IInput>().Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(vitals);
        Sounds sounds = new();
        sounds.Played += heard.Add;
        field = new Battlefield { Perception = new Perception(), Sounds = sounds };
        field.Poisoned += () => poisonings++;
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        font = level.Fonts.Single();
        queen = level.Enemies.Single(enemy => enemy.Kind == EnemyKind.SlimeQueen);

        // Only the queen and hers, so that nothing else in the cave takes a hand.
        foreach (Enemy other in level.Enemies.Where(enemy => enemy != queen && !enemy.Dormant).ToList())
        {
            other.Free();
        }

        player.Respawn(font.Position);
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

    /// <summary>She and her brood stay out of sight, on ground they can walk, until the font calls her.</summary>
    [Test]
    public async Task WaitsForTheFont()
    {
        await Frames(60);

        queen.Sleeping.ShouldBeTrue();
        queen.Visible.ShouldBeFalse();
        Brood.Count.ShouldBe(2);
        Brood.ShouldAllBe(slime => slime.Sleeping);
        field.Boss.ShouldBeNull();
        field.CanSummon.ShouldBeTrue();
        level.FontAt(player.Position).ShouldBeSameAs(font);
        font.Reaches(font.Position + new Vector2(40, 0)).ShouldBeFalse();
        (float minimum, float maximum) = level.GroundSpan(queen.Position, queen.Footing);
        (maximum - minimum).ShouldBeGreaterThan(200);
        queen.Position.X.ShouldBeInRange(minimum, maximum);
    }

    /// <summary>Called, she rises hunting, takes up the fight under her own name and cannot be called again.</summary>
    [Test]
    public async Task RisesWhenCalled()
    {
        field.Summon();
        await Frames(5);

        queen.Sleeping.ShouldBeFalse();
        queen.Visible.ShouldBeTrue();
        field.Boss.ShouldBeSameAs(queen);
        queen.Title.ShouldBe("The Slime Queen");
        field.CanSummon.ShouldBeFalse();
        heard.ShouldContain(Sound.Squelch);
        heard.Count(sound => sound == Sound.Roar).ShouldBe(1);
    }

    /// <summary>She hops over to whoever called her and poisons them.</summary>
    [Test]
    public async Task ComesForTheCaller()
    {
        float start = queen.Position.X;
        field.Summon();

        await Until(() => poisonings > 0, 600);

        queen.Position.X.ShouldNotBe(start);
        vitals.Health.ShouldBeLessThan(vitals.Max);
    }

    /// <summary>Pressed to half her health she calls her brood once, and a fight started over puts them all away.</summary>
    [Test]
    public async Task CallsHerBrood()
    {
        field.Summon();
        await Frames(2);

        queen.Take(new Hit(queen.Brain!.Stats.Health * 0.6f, HitKind.Light, 0));
        await Frames(5);

        queen.Brain.Enraged.ShouldBeTrue();
        Brood.ShouldAllBe(slime => !slime.Sleeping && slime.Visible);
        field.Enter(level, player);
        Brood.ShouldAllBe(slime => slime.Sleeping);
        queen.Sleeping.ShouldBeTrue();
        field.CanSummon.ShouldBeTrue();
    }

    /// <summary>Someone mirroring the level asks for her instead of calling her up themselves.</summary>
    [Test]
    public void AsksForHerWhileMirroring()
    {
        List<Deed> asked = [];
        field.Asked += asked.Add;
        field.Mirrored = true;

        field.Summon();

        queen.Sleeping.ShouldBeTrue();
        asked.Single().Summon.ShouldBeTrue();
        field.Mirrored = false;
        field.Perform(new Fighter { Id = 2, Position = font.Position }, asked.Single());
        queen.Sleeping.ShouldBeFalse();
    }

    /// <summary>A gob of her gel poisons whoever it lands on.</summary>
    [Test]
    public async Task LobsGelAtTheFarOff()
    {
        // Up on the rocks, out of reach of anything but what she can throw.
        player.Respawn(new Vector2(440, 322));
        await Frames(10);
        field.Summon();

        await Until(() => field.GetChildren().OfType<Projectile>().Any(shot => shot.Kind == ProjectileKind.Glob), 180);
        await Until(() => poisonings > 0, 240);

        heard.ShouldContain(Sound.Squelch);
    }

    /// <summary>She lobs at whoever has climbed above her, slams along the ground and is hard to hold.</summary>
    [Test]
    public void FightsAsABoss()
    {
        EnemyBrain brain = new();
        brain.Begin(EnemyKind.SlimeQueen, 300, 0, 0, 600, true);
        brain.Rouse(320);

        Shoots(brain, 320, -110).ShouldBeTrue();

        brain.Begin(EnemyKind.SlimeQueen, 300, 0, 0, 600, true);
        brain.Rouse(440);
        bool slammed = false;
        for (int i = 0; i < 240 && !slammed; i++)
        {
            slammed = brain.Step(new EnemyView(440, 0, 5), 1.0 / 60).Slams;
        }

        slammed.ShouldBeTrue();
        brain.Stats.Boss.ShouldBeTrue();
        brain.Take(new Hit(1, HitKind.Frost, 0)).ShouldBeFalse();
        brain.State.ShouldBe(EnemyState.Frozen);
        for (int i = 0; i < 40; i++)
        {
            brain.Step(new EnemyView(400, 0, 5), 1.0 / 60);
        }

        brain.State.ShouldNotBe(EnemyState.Frozen);
    }

    private bool Shoots(EnemyBrain brain, float x, float above)
    {
        for (int i = 0; i < 180; i++)
        {
            if (brain.Step(new EnemyView(x, above, 5), 1.0 / 60).Shoots)
            {
                return true;
            }
        }

        return false;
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
