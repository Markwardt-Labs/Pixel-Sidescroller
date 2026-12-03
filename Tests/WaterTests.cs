namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks water, what lightning and frost make of the wet, and the ember slime, by the wits alone and in the real Wilds.</summary>
internal sealed class WaterTests(Node testScene) : TestClass(testScene)
{
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Enemy skeleton = null!;

    /// <summary>Loads the Wilds with two skeletons left in it, side by side.</summary>
    [Setup]
    public async Task Load()
    {
        level = GD.Load<PackedScene>("res://Scenes/Wilds.tscn").Instantiate<Level>();
        List<Enemy> kept = [.. level.Enemies.Where(enemy => enemy.Kind == EnemyKind.Skeleton).Take(2)];
        skeleton = kept[0];
        kept[1].Position = skeleton.Position + new Vector2(40, 0);
        foreach (Enemy enemy in kept)
        {
            enemy.Brain = new EnemyBrain();
            enemy.PatrolRange = 0;
            enemy.FlameArt = Art("res://Assets/Effects/Flames.png");
            enemy.IceArt = Art("res://Assets/Effects/Ice.png");
        }

        foreach (Enemy other in level.Enemies.Except(kept).ToList())
        {
            other.Free();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Move = new Mock<IInputAxis>().Object;
        player.Jump = new Mock<IInput>().Object;
        player.Attack = new Mock<IInput>().Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(new Vitals());
        field = new Battlefield { Perception = new Perception(), Shared = true };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(skeleton.Position + new Vector2(-400, 0));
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

    /// <summary>A drenching puts flames out, and fire then only dries rather than lights.</summary>
    [Test]
    public void PutsOutFlamesAndKeepsFireFromCatching()
    {
        EnemyBrain brain = Standing(EnemyKind.Skeleton);
        brain.Ignite(40);

        brain.Soak();

        (brain.Alight, brain.Wet).ShouldBe((false, true));
        Hit met = brain.Meet(new Hit(10, HitKind.Fire, 40));
        (met.Reaction, met.Damage).ShouldBe((Reaction.Steam, 10));
        brain.Take(met);
        brain.Ignite(40);
        (brain.Alight, brain.Wet).ShouldBe((false, false));
    }

    /// <summary>The wet take lightning harder, freeze at the first chill, and dry in time.</summary>
    [Test]
    public void ConductsFreezesAndDries()
    {
        EnemyBrain brain = Standing(EnemyKind.Skeleton);
        brain.Soak();

        Hit met = brain.Meet(new Hit(20, HitKind.Lightning, 40));

        (met.Reaction, met.Damage).ShouldBe((Reaction.Conduct, 30));
        brain.Chill().ShouldBeTrue();
        (brain.State, brain.Wet).ShouldBe((EnemyState.Frozen, false));

        EnemyBrain left = Standing(EnemyKind.Skeleton);
        left.Soak();
        Step(left, 9);
        left.Wet.ShouldBeFalse();
    }

    /// <summary>Fire does nothing to a smouldering slime until water cools it, and then everything else bites.</summary>
    [Test]
    public void CoolsAnEmberSlime()
    {
        EnemyBrain brain = Standing(EnemyKind.EmberSlime);
        brain.Alight.ShouldBeTrue();
        Step(brain, 2).ShouldAllBe(step => !step.Burns);
        Hit fire = brain.Meet(new Hit(30, HitKind.Fire, 40));
        (fire.Damage, fire.Glanced).ShouldBe((0, true));

        brain.Soak();

        brain.Alight.ShouldBeFalse();
        brain.Meet(new Hit(10, HitKind.Light, 40)).Damage.ShouldBe(15);
        brain.Ignite(40);
        (brain.Alight, brain.Wet).ShouldBe((true, false));
        brain.Meet(new Hit(10, HitKind.Light, 40)).Damage.ShouldBe(10);
    }

    /// <summary>Chill cools it too, and it kindles again once left alone.</summary>
    [Test]
    public void KindlesAgainInTime()
    {
        EnemyBrain brain = Standing(EnemyKind.EmberSlime);

        brain.Chill();
        brain.Alight.ShouldBeFalse();
        Step(brain, 10);

        brain.Alight.ShouldBeTrue();
        brain.Adopt(EnemyState.Alert, 30, 100, true, 0, 1, false);
        brain.Alight.ShouldBeFalse();
        brain.Adopt(EnemyState.Alert, 30, 100, true, 0, 1, true, false, true);
        (brain.Alight, brain.Wet).ShouldBe((true, true));
    }

    /// <summary>Water leaves a disguised mimic looking like any chest, with no drips to give it away.</summary>
    [Test]
    public void LeavesADisguisedMimicDry()
    {
        EnemyBrain brain = Standing(EnemyKind.Mimic);

        brain.Soak();

        (brain.Disguised, brain.Wet).ShouldBe((true, false));
    }

    /// <summary>A thrown flask drenches whoever it bursts over, who then drips.</summary>
    [Test]
    public async Task DrenchesWithAThrownFlask()
    {
        Throw();

        await Frames(30);

        skeleton.Brain!.Wet.ShouldBeTrue();
        skeleton.GetNode<Drench>("Drench").Visible.ShouldBeTrue();
        field.Capture().Enemies.ShouldContain(update => update.Wet);
        skeleton.Brain.Health.ShouldBe(skeleton.Brain.Stats.Health);
    }

    /// <summary>Lightning on the wet runs on to the wet beside them, and leaves the dry alone.</summary>
    [Test]
    public void ConductsLightningToTheWetNearby()
    {
        Enemy neighbour = level.Enemies.First(enemy => enemy != skeleton);
        neighbour.Position = skeleton.Position + new Vector2(60, 0);
        float health = neighbour.Brain!.Health;

        Bolt();
        neighbour.Brain.Health.ShouldBe(health);
        skeleton.Brain!.Soak();
        neighbour.Brain.Soak();
        Bolt();

        neighbour.Brain.Health.ShouldBeLessThan(health);
        field.GetChildren().OfType<Effect>().ShouldContain(effect => effect.Text == "CONDUCTED");
    }

    /// <summary>A downpour drenches everyone out in it.</summary>
    [Test]
    public async Task DrenchesEveryoneInTheRain()
    {
        field.Rainfall = 1;

        await Frames(3);

        level.Enemies.ShouldAllBe(enemy => enemy.Brain!.Wet);
    }

    private void Throw()
    {
        Vector2 at = skeleton.Position + new Vector2(-90, 0);
        field.Perform(new Fighter { Id = 2, Position = at, FacingRight = true, Body = new Rect2(at.X - 7, at.Y - 42, 14, 42) }, new Deed { Water = true });
    }

    private void Bolt()
    {
        Vector2 at = skeleton.Position + new Vector2(-60, 0);
        Fighter actor = new() { Id = 2, Position = at, FacingRight = true, Body = new Rect2(at.X - 7, at.Y - 42, 14, 42) };
        field.Perform(actor, new Deed { Move = new Move { Kind = (int)CombatEventKind.Lightning, Damage = 4, Reach = 200 } });
    }

    private EnemyBrain Standing(EnemyKind kind)
    {
        EnemyBrain brain = new();
        brain.Begin(kind, 100, 0, 0, 500, true);
        return brain;
    }

    // Lets a brain run with nobody to see.
    private List<EnemyStep> Step(EnemyBrain brain, double seconds)
        => [.. Enumerable.Range(0, (int)(seconds * 60)).Select(_ => brain.Step(new EnemyView(-1000, 0, 0), 1.0 / 60))];

    private IAsset<Texture2D> Art(string path)
    {
        Mock<IAsset<Texture2D>> asset = new Mock<IAsset<Texture2D>>();
        asset.Setup(art => art.Load()).Returns(Task.FromResult(GD.Load<Texture2D>(path)));
        return asset.Object;
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
