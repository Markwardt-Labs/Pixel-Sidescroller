namespace Markwardt.PixelSidescroller.Tests;

/// <summary>The Mirefen: how its creatures think, and walking and fighting in the real scene.</summary>
internal sealed class MirefenTests(Node testScene) : TestClass(testScene)
{
    private readonly List<Sound> heard = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Vitals vitals = null!;
    private int poisonings;

    private BogPatch Pool => level.GetNode<BogPatch>("Bog/Pool");

    private Enemy Gulper => level.Enemies.Single(enemy => enemy.Kind == EnemyKind.Gulper);

    /// <summary>Loads the fen and stands the player at the village end of it.</summary>
    [Setup]
    public async Task Load()
    {
        heard.Clear();
        poisonings = 0;
        vitals = new Vitals();
        level = GD.Load<PackedScene>("res://Scenes/Mirefen.tscn").Instantiate<Level>();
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
        player.Respawn(level.Door("East").Position);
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

    /// <summary>It is a hostile marsh with bog, gas, water to fish, a waystone, someone to talk to and a way home.</summary>
    [Test]
    public void IsAMarshWithBogAndGas()
    {
        (level.Marsh, level.Outdoors, level.Hostile, level.Cold).ShouldBe((true, true, true, false));
        level.Door("East").Destination.ShouldBe(Location.Village);
        level.Npcs.Select(npc => npc.Character).ShouldBe(["sedge"]);
        level.Fishing.Single().Waters.ShouldBe(Waters.Mire);
        level.Waystones.Single().Id.ShouldBe("mirefen");
        level.Vents.Count().ShouldBe(7);
        level.BogAt(Pool.Position + new Vector2(Pool.Width / 2, 0)).ShouldBeTrue();
        level.BogAt(Pool.Position + new Vector2(Pool.Width / 2, -30)).ShouldBeFalse();
        level.BogAt(level.Door("East").Position).ShouldBeFalse();
    }

    /// <summary>Every creature stands on ground it can walk, and Old Gulper keeps to the far end.</summary>
    [Test]
    public async Task PlacesItsEnemies()
    {
        await Frames(60);

        foreach (Enemy enemy in level.Enemies)
        {
            // Wisps ride above their posts, so the ground is looked for under them.
            (float minimum, float maximum) = level.GroundSpan(new Vector2(enemy.Position.X, 358), enemy.Footing);
            maximum.ShouldBeGreaterThan(minimum, enemy.Name);
            enemy.Position.X.ShouldBeInRange(minimum, maximum, enemy.Name);
            Sprite2D sprite = enemy.GetNode<Sprite2D>("Sprite");
            (sprite.Texture.GetWidth() % sprite.Hframes, sprite.Texture.GetHeight() % sprite.Vframes).ShouldBe((0, 0), enemy.Name);
        }

        level.Enemies.Select(enemy => enemy.Kind).ShouldContain(EnemyKind.Toad);
        level.Enemies.Select(enemy => enemy.Kind).ShouldContain(EnemyKind.Drowned);
        level.GroundSpan(Gulper.Position, Gulper.Footing).Maximum.ShouldBeLessThan(704);
        Gulper.Warded(800).ShouldBeTrue();
        Gulper.Warded(500).ShouldBeFalse();
        Gulper.Title.ShouldBe("Old Gulper");
    }

    /// <summary>The drowned lie under the water, heedless of noise, until stood near, and then take a moment to rise.</summary>
    [Test]
    public void RisesFromTheWater()
    {
        EnemyBrain drowned = Think(EnemyKind.Drowned);
        drowned.Disguised.ShouldBeTrue();
        drowned.Hear(560);
        drowned.Step(new EnemyView(600, 0, 1), 0.05).Row.ShouldBe(4);
        drowned.Disguised.ShouldBeTrue();

        EnemyStep up = drowned.Step(new EnemyView(540, 0, 0), 0.05);

        (drowned.Disguised, up.Row).ShouldBe((false, 4));
        List<EnemyStep> rise = Run(drowned, 540, 0.4);
        rise.ShouldAllBe(step => step.Row == 4 && !step.Strikes);
        Run(drowned, 540, 3).ShouldContain(step => step.Strikes);
    }

    /// <summary>A toad lashes from well beyond a blade's reach.</summary>
    [Test]
    public void LashesFromFar()
    {
        EnemyBrain toad = Think(EnemyKind.Toad);
        toad.Rouse(540);

        List<EnemyStep> steps = Run(toad, 540, 2);

        steps.ShouldContain(step => step.Strikes);
        steps.First(step => step.Strikes).X.ShouldBe(500, 1);
    }

    /// <summary>Crowded, Old Gulper comes down on its belly, which hits whoever is under it and sends out a wave.</summary>
    [Test]
    public void FlopsOnWhoeverCrowdsIt()
    {
        EnemyBrain near = Think(EnemyKind.Gulper);
        near.Rouse(520);
        EnemyStep under = Run(near, 520, 6).First(step => step.Slams);
        (under.Strikes, under.Row).ShouldBe((true, 4));

        EnemyBrain far = Think(EnemyKind.Gulper);
        far.Rouse(700);
        Run(far, 700, 4).First(step => step.Slams).Strikes.ShouldBeFalse();
    }

    /// <summary>The bog slows whoever wades it, unless the legs are warded against it.</summary>
    [Test]
    public async Task SlowsInTheBog()
    {
        Alone(null);
        player.Respawn(Pool.Position + new Vector2(Pool.Width / 2, 0));
        await Frames(10);

        player.Bogged.ShouldBeTrue();
        heard.ShouldContain(Sound.Squelch);

        field.Boons = new Boons { Wading = true };
        await Frames(3);
        player.Bogged.ShouldBeFalse();
    }

    /// <summary>Lingering in marsh gas poisons.</summary>
    [Test]
    public async Task PoisonsWhoeverLingersInTheGas()
    {
        Alone(null);
        GasVent vent = level.Vents.First();
        player.Respawn(vent.Position);
        await Frames(5);
        vent.Reflect(VentState.Gathered, 4, 0);

        await Frames(20);
        poisonings.ShouldBe(0);
        await Until(() => poisonings > 0, 60);

        vitals.Health.ShouldBe(vitals.Max);
    }

    /// <summary>Flame sets a cloud off, hurting whoever is by it and leaving the vent spent.</summary>
    [Test]
    public async Task SetsTheGasAlight()
    {
        Alone(null);
        GasVent vent = level.Vents.First();
        vent.Ignite().ShouldBeFalse();
        player.Respawn(vent.Position + new Vector2(-80, 0));
        await Frames(5);
        vent.Reflect(VentState.Gathered, 4, 0);

        field.Perform(field.Local(), new Deed { Move = new Move { Kind = (int)CombatEventKind.Firebolt, Damage = 18, Speed = 330, Hit = (int)HitKind.Fire } });
        await Until(() => vent.State == VentState.Spent, 30);

        heard.ShouldContain(Sound.Explosion);
    }

    /// <summary>A tongue drags whoever it catches toward the toad, but not one the charm anchors.</summary>
    [Test]
    public async Task DragsWithItsTongue()
    {
        Enemy toad = level.Enemies.First(enemy => enemy.Kind == EnemyKind.Toad);
        Alone(toad);
        player.Respawn(toad.Position + new Vector2(46, 0));
        await Frames(5);
        float from = player.Position.X;
        toad.Brain!.Rouse(from);

        await Until(() => vitals.Health < vitals.Max, 240);
        await Frames(8);

        heard.ShouldContain(Sound.Croak);
        player.Position.X.ShouldBeLessThan(from);
    }

    /// <summary>A vent rests, gathers and rests again, and shows a wisp before there is enough to harm.</summary>
    [Test]
    public void BreathesByTurns()
    {
        GasVent vent = level.Vents.First();
        vent.Restore();
        Sprite2D cloud = vent.GetNode<Sprite2D>("Cloud");
        (vent.State, cloud.Visible).ShouldBe((VentState.Resting, false));

        vent.Advance(vent.Remaining - 0.5);
        (vent.State, cloud.Visible).ShouldBe((VentState.Resting, true));
        vent.Advance(0.6);
        vent.State.ShouldBe(VentState.Gathered);
        vent.Advance(vent.Remaining + 0.1);
        vent.State.ShouldBe(VentState.Resting);

        vent.Reflect((VentState)9, 1, 0);
        vent.Reflect(VentState.Spent, double.NaN, 0);
        vent.State.ShouldBe(VentState.Resting);
    }

    private EnemyBrain Think(EnemyKind kind)
    {
        EnemyBrain brain = new();
        brain.Begin(kind, 500, 0, 100, 900, true);
        return brain;
    }

    private List<EnemyStep> Run(EnemyBrain brain, float playerX, double seconds)
    {
        List<EnemyStep> steps = [];
        for (double t = 0; t < seconds; t += 0.05)
        {
            steps.Add(brain.Step(new EnemyView(playerX, 0, 4), 0.05));
        }

        return steps;
    }

    // Takes every other creature out of the fight.
    private void Alone(Enemy? kept)
    {
        foreach (Enemy other in level.Enemies.Where(enemy => enemy != kept && !enemy.Dormant).ToList())
        {
            other.Free();
        }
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
