namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks fire, frost and the oils that put them on a blade, by the wits alone and in the real Wilds.</summary>
internal sealed class ElementTests(Node testScene) : TestClass(testScene)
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

    /// <summary>Flames bite every half second for three seconds, without staggering, and then go out.</summary>
    [Test]
    public void BurnsForAWhile()
    {
        EnemyBrain brain = Standing(EnemyKind.Skeleton);

        brain.Ignite(40);
        int bites = Step(brain, 4).Count(step => step.Burns);

        bites.ShouldBeInRange(5, 6);
        brain.Alight.ShouldBeFalse();
        brain.KindledFrom.ShouldBe(40);

        brain.Take(new Hit(3, HitKind.Burn, 40));
        brain.State.ShouldNotBe(EnemyState.Hurt);
        brain.Health.ShouldBe(brain.Stats.Health - 3);
    }

    /// <summary>Frost puts flames out, and stone never catches.</summary>
    [Test]
    public void IsPutOutByFrostAndDoesNotCatchStone()
    {
        EnemyBrain brain = Standing(EnemyKind.Skeleton);
        brain.Ignite(40);

        brain.Take(new Hit(5, HitKind.Frost, 40));

        brain.Alight.ShouldBeFalse();
        brain.Ignite(40);
        brain.Alight.ShouldBeFalse();

        EnemyBrain golem = Standing(EnemyKind.Golem);
        golem.Ignite(40);
        golem.Alight.ShouldBeFalse();
    }

    /// <summary>Fire melts the ice off a frozen enemy and bites deeper for it.</summary>
    [Test]
    public void ThawsWithFire()
    {
        EnemyBrain brain = Standing(EnemyKind.Skeleton);
        brain.Take(new Hit(5, HitKind.Frost, 40));

        Hit met = brain.Meet(new Hit(20, HitKind.Fire, 40));
        brain.Take(met);

        (met.Reaction, met.Damage).ShouldBe((Reaction.Thaw, 30));
        brain.State.ShouldNotBe(EnemyState.Frozen);
    }

    /// <summary>A heavy blow breaks the ice, but a light one leaves it whole and a boss is too big to break.</summary>
    [Test]
    public void ShattersUnderAHeavyBlow()
    {
        EnemyBrain brain = Standing(EnemyKind.Skeleton);
        brain.Take(new Hit(5, HitKind.Frost, 40));

        brain.Meet(new Hit(10, HitKind.Light, 40)).Reaction.ShouldBe(Reaction.None);
        brain.Take(new Hit(1, HitKind.Light, 40));
        brain.State.ShouldBe(EnemyState.Frozen);
        Hit met = brain.Meet(new Hit(20, HitKind.Heavy, 40));
        brain.Take(met);

        met.Reaction.ShouldBe(Reaction.Shatter);
        met.Damage.ShouldBe(28, 0.001);
        brain.State.ShouldBe(EnemyState.Staggered);

        EnemyBrain king = Standing(EnemyKind.BarrowKing);
        king.Take(new Hit(5, HitKind.Frost, 40));
        king.Meet(new Hit(20, HitKind.Heavy, 40)).Reaction.ShouldBe(Reaction.None);
    }

    /// <summary>Three chills close together freeze; chills far apart wear off.</summary>
    [Test]
    public void FreezesAfterThreeChills()
    {
        EnemyBrain brain = Standing(EnemyKind.Skeleton);

        brain.Chill().ShouldBeFalse();
        brain.Chilled.ShouldBeTrue();
        Step(brain, 5);
        brain.Chilled.ShouldBeFalse();

        brain.Chill().ShouldBeFalse();
        brain.Chill().ShouldBeFalse();
        brain.Chill().ShouldBeTrue();

        brain.State.ShouldBe(EnemyState.Frozen);
        brain.Chill().ShouldBeFalse();
    }

    /// <summary>Another machine's report of flames and frost is shown here.</summary>
    [Test]
    public void AdoptsFlamesAndFrost()
    {
        EnemyBrain brain = Standing(EnemyKind.Skeleton);

        brain.Adopt(EnemyState.Alert, 40, 100, true, 0, 1, true, true);
        (brain.Alight, brain.Chilled).ShouldBe((true, true));

        brain.Adopt(EnemyState.Alert, 40, 100, true, 0, 1);
        (brain.Alight, brain.Chilled).ShouldBe((false, false));
    }

    /// <summary>A cinder-oiled blade sets alight, and the flames show and go on biting.</summary>
    [Test]
    public async Task SetsAlightWithCinderOil()
    {
        Strike(Coating.Cinder, HitKind.Light);

        skeleton.Brain!.Alight.ShouldBeTrue();
        float health = skeleton.Brain.Health;
        await Frames(45);

        skeleton.Brain.Health.ShouldBeLessThan(health);
        skeleton.GetNode<Blaze>("Blaze").Visible.ShouldBeTrue();
        field.Capture().Enemies.ShouldContain(update => update.Alight);
    }

    /// <summary>A rime-oiled blade freezes on the third blow, and a heavy one then breaks the ice onto the neighbour.</summary>
    [Test]
    public async Task FreezesWithRimeOilAndShatters()
    {
        Enemy neighbour = level.Enemies.First(enemy => enemy != skeleton);
        for (int i = 0; i < 3; i++)
        {
            Strike(Coating.Rime, HitKind.Light);
        }

        skeleton.Brain!.State.ShouldBe(EnemyState.Frozen);
        await Frames(2);
        skeleton.GetNode<Casing>("Casing").Visible.ShouldBeTrue();
        neighbour.Position = skeleton.Position + new Vector2(40, 0);
        float health = neighbour.Brain!.Health;

        Strike(Coating.None, HitKind.Heavy, 1, 20);

        neighbour.Brain.Health.ShouldBeLessThan(health);
        field.GetChildren().OfType<Effect>().ShouldContain(effect => effect.Text == "SHATTER!");
    }

    // A blow from just in front of the first skeleton, as another player would deal it.
    private void Strike(Coating coating, HitKind kind, float damage = 2, float reach = 20)
    {
        Vector2 at = skeleton.Position + new Vector2(-16, 0);
        Fighter actor = new() { Id = 2, Position = at, FacingRight = true, Coating = coating, Body = new Rect2(at.X - 7, at.Y - 42, 14, 42) };
        field.Perform(actor, new Deed { Move = new Move { Kind = (int)CombatEventKind.Strike, Damage = damage, Reach = reach, Hit = (int)kind } });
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
