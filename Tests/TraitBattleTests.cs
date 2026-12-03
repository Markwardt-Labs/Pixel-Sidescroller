namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks, in the real Wilds scene, the traits that change what a move does where it lands.</summary>
internal sealed class TraitBattleTests(Node testScene) : TestClass(testScene)
{
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private List<Enemy> enemies = null!;
    private Enemy near = null!;
    private Enemy far = null!;

    /// <summary>Loads the Wilds, with another player's moves to be carried out by hand.</summary>
    [Setup]
    public async Task Load()
    {
        level = GD.Load<PackedScene>("res://Scenes/Wilds.tscn").Instantiate<Level>();
        foreach (Enemy enemy in level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(new Vitals());
        field = new Battlefield { Perception = new Perception() };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(level.GetNode<Marker2D>("Checkpoints/Entry").Position);
        field.Shared = true;
        await Frames(2);
        enemies = [.. level.Enemies.Where(enemy => enemy.Kind == EnemyKind.Skeleton)];
        near = enemies[0];
        far = enemies[1];
    }

    /// <summary>Removes the scene.</summary>
    [Cleanup]
    public void Unload()
    {
        field.Free();
        player.Free();
        level.Free();
    }

    /// <summary>A finisher reaches behind only with Whirlwind.</summary>
    [Test]
    public void WhirlsAround()
    {
        CombatEvent finisher = new(CombatEventKind.Strike, 5, 40, Hit: HitKind.Finisher);
        float health = near.Brain!.Health;

        field.Perform(Beside(near, 24, facingRight: true), Deed(finisher));
        near.Brain.Health.ShouldBe(health);

        field.Perform(Beside(near, 24, facingRight: true, Trait.Whirlwind), Deed(finisher));
        near.Brain.Health.ShouldBeLessThan(health);
    }

    /// <summary>Lightning leaps to a second foe only with Chain Lightning.</summary>
    [Test]
    public void LeapsOnward()
    {
        far.Position = near.Position + new Vector2(0, -90);
        float health = far.Brain!.Health;
        CombatEvent bolt = new(CombatEventKind.Lightning, 10, 240, Hit: HitKind.Lightning);
        field.Perform(Beside(near, -40, facingRight: true), Deed(bolt));
        float untouched = far.Brain.Health;

        field.Perform(Beside(near, -40, facingRight: true, Trait.ChainLightning), Deed(bolt));

        untouched.ShouldBe(health);
        far.Brain.Health.ShouldBeLessThan(health);
    }

    /// <summary>A rogue's sneak, backstab and execution grow with their traits.</summary>
    [Test]
    public void CutsDeeper()
    {
        CombatEvent stab = new(CombatEventKind.Strike, 2, 30, Hit: HitKind.Light);
        far.Position = near.Position + new Vector2(200, 0);
        float full = near.Brain!.Health;

        field.Perform(Beside(near, -20, facingRight: true, Trait.Ambusher) with { Style = PlayStyle.Rogue }, Deed(stab));
        field.Perform(Beside(far, -20, facingRight: true) with { Style = PlayStyle.Rogue }, Deed(stab));

        (full - near.Brain.Health, full - far.Brain!.Health).ShouldBe((12, 8));

        // Both now know they are hunted, and are struck from behind.
        float before = near.Brain.Health;
        field.Perform(Beside(near, 20 * (near.Brain.FacingRight ? -1 : 1), near.Brain.FacingRight, Trait.Cutthroat) with { Style = PlayStyle.Rogue }, Deed(stab));
        (before - near.Brain.Health).ShouldBe(5);
    }

    /// <summary>A fully drawn arrow with Piercing Arrows goes through the first foe and into the next.</summary>
    [Test]
    public async Task PiercesThrough()
    {
        CombatEvent arrow = new(CombatEventKind.Arrow, 10, Speed: 540, Hit: HitKind.Arrow);
        Place(far, near.Position + new Vector2(30, 0));
        float health = far.Brain!.Health;
        field.Perform(Beside(near, -40, facingRight: true), Deed(arrow));
        await Frames(20);
        far.Brain.Health.ShouldBe(health);
        float once = near.Brain!.Health;

        Place(far, near.Position + new Vector2(30, 0));
        field.Perform(Beside(near, -40, facingRight: true, Trait.PiercingArrows), Deed(arrow));
        await Frames(20);

        near.Brain.Health.ShouldBeLessThan(once);
        far.Brain.Health.ShouldBeLessThan(health);
    }

    // Its wits as well as its node, or the next step would put it back.
    private void Place(Enemy enemy, Vector2 at)
    {
        enemy.Position = at;
        enemy.Brain!.Adopt(enemy.Brain.State, enemy.Brain.Health, at.X, enemy.Brain.FacingRight, 0, 0);
    }

    /// <summary>A firebolt reaches further from where it bursts with Wildfire.</summary>
    [Test]
    public async Task BurnsWider()
    {
        CombatEvent bolt = new(CombatEventKind.Firebolt, 10, Speed: 330, Hit: HitKind.Fire);
        Place(far, near.Position + new Vector2(30, 0));
        float health = far.Brain!.Health;
        field.Perform(Beside(near, -40, facingRight: true), Deed(bolt));
        await Frames(20);
        far.Brain.Health.ShouldBe(health);

        Place(far, near.Position + new Vector2(30, 0));
        field.Perform(Beside(near, -40, facingRight: true, Trait.Wildfire), Deed(bolt));
        await Frames(20);

        far.Brain.Health.ShouldBeLessThan(health);
    }

    /// <summary>An Assassin's execution fells a brute outright.</summary>
    [Test]
    public void FellsBrutes()
    {
        Enemy brute = level.Enemies.First(enemy => enemy.Kind == EnemyKind.Brute);
        brute.Brain!.Stagger(5);
        bool right = brute.Brain.FacingRight;

        field.Perform(Beside(brute, right ? -30 : 30, right, Trait.Assassin) with { Style = PlayStyle.Rogue }, Deed(new CombatEvent(CombatEventKind.Execute, Hit: HitKind.Execution)));

        brute.Brain.Alive.ShouldBeFalse();
    }

    /// <summary>An Arrow Storm drops more arrows.</summary>
    [Test]
    public async Task RainsHarder()
    {
        field.Perform(Beside(near, -150, facingRight: true, Trait.ArrowStorm), Deed(new CombatEvent(CombatEventKind.Volley, 1, 220, Hit: HitKind.Arrow)));
        HashSet<Projectile> arrows = [];
        for (int i = 0; i < 130; i++)
        {
            await Frames(1);
            arrows.UnionWith(field.GetChildren().OfType<Projectile>().Where(projectile => projectile.Kind == ProjectileKind.Arrow && projectile.Shooter == 2));
        }

        arrows.Count.ShouldBe(22);
    }

    /// <summary>A Thunder Charge tramples harder.</summary>
    [Test]
    public async Task TramplesHarder()
    {
        float health = near.Brain!.Health;
        field.Others = [Beside(near, -10, facingRight: true, Trait.ThunderCharge) with { Mounted = true, Galloping = true, Velocity = new Vector2(280, 0), TrampleDamage = 10 }];

        await Frames(3);

        (health - near.Brain.Health).ShouldBe(15);
    }

    /// <summary>A dodge with Shadowstep makes hunters lose track.</summary>
    [Test]
    public void SlipsFromSight()
    {
        near.Brain!.Take(new Hit(1, HitKind.Light, near.Position.X - 20));
        near.Brain.Unaware.ShouldBeFalse();
        Deed dodge = Deed(new CombatEvent(CombatEventKind.Dodge));
        field.Perform(Beside(near, -40, facingRight: true), dodge);
        near.Brain.Unaware.ShouldBeFalse();

        field.Perform(Beside(near, -40, facingRight: true, Trait.Shadowstep), dodge);

        near.Brain.Unaware.ShouldBeTrue();
    }

    private Fighter Beside(Enemy target, float offset, bool facingRight, params Trait[] trained)
    {
        Vector2 at = target.Position + new Vector2(offset, 0);
        return new Fighter { Id = 2, Position = at, FacingRight = facingRight, Stance = Stance.Walking, Body = new Rect2(at.X - 7, at.Y - 42, 14, 42), Traits = TraitSet.Of(trained) };
    }

    private Deed Deed(CombatEvent move)
        => new() { Move = new Move { Kind = (int)move.Kind, Damage = move.Damage, Reach = move.Reach, Speed = move.Speed, Angle = move.Angle, Hit = (int)move.Hit } };

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
