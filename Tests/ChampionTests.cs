namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks who becomes a champion, what it makes of them, and the arts as they land in a real place.</summary>
internal sealed class ChampionTests(Node testScene) : TestClass(testScene)
{
    private readonly Chosen chosen = new();
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;

    /// <summary>Loads the Wilds, where the first enemy that can be a champion is to be a volatile one.</summary>
    [Setup]
    public void Load()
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
        field = new Battlefield { Perception = new Perception(), Champions = chosen };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
    }

    /// <summary>Removes the scene.</summary>
    [Cleanup]
    public void Unload()
    {
        field.Free();
        player.Free();
        level.Free();
    }

    /// <summary>A visit has one champion at most by day, two after dark, and none with nobody to choose from.</summary>
    [Test]
    public void ChoosesAFew()
    {
        Champions champions = new();

        champions.Choose(0, true).ShouldBeEmpty();
        List<int> byDay = [];
        List<int> byNight = [];
        for (int i = 0; i < 300; i++)
        {
            IReadOnlyList<(int Index, Champion Kind)> day = champions.Choose(5, false);
            IReadOnlyList<(int Index, Champion Kind)> night = champions.Choose(5, true);
            byDay.Add(day.Count);
            byNight.Add(night.Count);
            foreach ((int index, Champion kind) in day.Concat(night))
            {
                index.ShouldBeInRange(0, 4);
                kind.ShouldNotBe(Champion.None);
            }

            night.Select(pick => pick.Index).ShouldBeUnique();
            champions.Choose(1, true).Count.ShouldBeLessThanOrEqualTo(1);
        }

        (byDay.Max(), byNight.Max()).ShouldBe((1, 2));
    }

    /// <summary>A champion is tougher and hits harder, once; bosses and dummies are never made one.</summary>
    [Test]
    public void ToughensWhoItCrowns()
    {
        EnemyBrain plain = Brain(EnemyKind.Skeleton);
        EnemyBrain hulking = Brain(EnemyKind.Skeleton);

        hulking.Crown(Champion.Hulking);
        hulking.Crown(Champion.Frenzied);

        hulking.Champion.ShouldBe(Champion.Hulking);
        hulking.Health.ShouldBe(plain.Health * 2.2f, 0.01f);
        hulking.Stats.Damage.ShouldBeGreaterThan(plain.Stats.Damage);
        hulking.Stats.Sturdy.ShouldBeTrue();

        foreach (EnemyKind kind in new[] { EnemyKind.BarrowKing, EnemyKind.Dummy })
        {
            EnemyBrain spared = Brain(kind);
            spared.Crown(Champion.Leeching);
            spared.Champion.ShouldBe(Champion.None);
        }

        hulking.Begin(EnemyKind.Skeleton, 500, 0, 100, 900, true);
        (hulking.Champion, hulking.Health).ShouldBe((Champion.None, plain.Health));
    }

    /// <summary>A leeching champion heals as it lands blows, and no other does.</summary>
    [Test]
    public void FeedsTheLeech()
    {
        EnemyBrain leech = Brain(EnemyKind.Skeleton);
        EnemyBrain other = Brain(EnemyKind.Skeleton);
        leech.Crown(Champion.Leeching);
        other.Crown(Champion.Volatile);
        leech.Take(new Hit(40, HitKind.Light, 0));
        other.Take(new Hit(40, HitKind.Light, 0));
        (float hurt, float spared) = (leech.Health, other.Health);

        leech.Feed();
        other.Feed();

        leech.Health.ShouldBeGreaterThan(hurt);
        other.Health.ShouldBe(spared);
    }

    /// <summary>Champions are met only by the seasoned.</summary>
    [Test]
    public async Task WaitsForTheSeasoned()
    {
        field.Enter(level, player);
        await Frames(3);

        level.Enemies.ShouldAllBe(enemy => enemy.Brain!.Champion == Champion.None);

        field.Seasoned = true;
        field.Enter(level, player);
        await Frames(3);

        level.Enemies.Count(enemy => enemy.Brain!.Champion == Champion.Volatile).ShouldBe(1);
    }

    /// <summary>A volatile champion bursts a moment after it falls, and hurts what stands near.</summary>
    [Test]
    public async Task BurstsWhenItFalls()
    {
        field.Seasoned = true;
        field.Enter(level, player);
        await Frames(3);
        Enemy champion = level.Enemies.Single(enemy => enemy.Brain!.Champion != Champion.None);
        Enemy bystander = level.Enemies.First(enemy => enemy != champion && enemy.Kind == EnemyKind.Skeleton);
        bystander.Position = champion.Position + new Vector2(30, 0);
        bystander.Brain!.Adopt(bystander.Brain.State, bystander.Brain.Health, bystander.Position.X, bystander.Brain.FacingRight, 0, 0);
        float health = bystander.Brain.Health;
        field.Shared = true;

        field.Perform(Beside(champion.Position + new Vector2(-20, 0)), Deed(new CombatEvent(CombatEventKind.Strike, 1000, 30, Hit: HitKind.Light)));
        champion.Brain!.Alive.ShouldBeFalse();
        bystander.Brain.Health.ShouldBe(health);
        await Frames(75);

        bystander.Brain.Health.ShouldBeLessThan(health);
    }

    /// <summary>A Tempest strikes on both sides, and knives fly every way.</summary>
    [Test]
    public async Task StrikesAllAround()
    {
        field.Enter(level, player);
        await Frames(2);
        field.Shared = true;
        Enemy enemy = level.Enemies.First(one => one.Kind == EnemyKind.Skeleton);
        float health = enemy.Brain!.Health;

        field.Perform(Beside(enemy.Position + new Vector2(24, 0)), Deed(new CombatEvent(CombatEventKind.Tempest, 5, 40, Hit: HitKind.Light)));

        enemy.Brain.Health.ShouldBeLessThan(health);

        field.Perform(Beside(enemy.Position + new Vector2(-60, 0)), Deed(new CombatEvent(CombatEventKind.Knives, 4, Speed: 360, Hit: HitKind.Arrow)));
        field.Perform(Beside(enemy.Position + new Vector2(-60, 0)), Deed(new CombatEvent(CombatEventKind.Hawkshot, 4, Speed: 620, Hit: HitKind.Heavy)));

        field.GetChildren().OfType<Projectile>().Count(projectile => projectile.Kind == ProjectileKind.Knife).ShouldBe(8);
        field.GetChildren().OfType<Projectile>().Count(projectile => projectile.Kind == ProjectileKind.GreatArrow).ShouldBe(1);
    }

    /// <summary>Falling stars come down on the foe ahead.</summary>
    [Test]
    public async Task RainsStars()
    {
        field.Enter(level, player);
        await Frames(2);
        field.Shared = true;
        Enemy enemy = level.Enemies.First(one => one.Kind == EnemyKind.Skeleton);
        float health = enemy.Brain!.Health;

        field.Perform(Beside(enemy.Position + new Vector2(-90, 0)), Deed(new CombatEvent(CombatEventKind.Starfall, 5, 120, Hit: HitKind.Fire)));
        await Frames(90);

        enemy.Brain.Health.ShouldBeLessThan(health);
    }

    private EnemyBrain Brain(EnemyKind kind)
    {
        EnemyBrain brain = new();
        brain.Begin(kind, 500, 0, 100, 900, true);
        return brain;
    }

    private Fighter Beside(Vector2 at)
        => new() { Id = 2, Position = at, FacingRight = true, Stance = Stance.Walking, Body = new Rect2(at.X - 7, at.Y - 42, 14, 42) };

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
