namespace Markwardt.PixelSidescroller.Tests;

/// <summary>
/// Checks the Ashlands: its born of fire, the colossus that has to be quenched, the ground that spits flame, those who
/// lie in wait, the shrines on the roads and what keeps a fire off.
/// </summary>
internal sealed class AshlandsTests(Node testScene) : TestClass(testScene)
{
    private Level? level;
    private Player? player;
    private Battlefield? field;
    private Vitals vitals = null!;

    /// <summary>Removes whatever scene a test set up.</summary>
    [Cleanup]
    public void Unload()
    {
        field?.Free();
        player?.Free();
        level?.Free();
        (field, player, level) = (null, null, null);
    }

    /// <summary>Fire barely marks what was born in it and never sets it alight, while frost and a drenching bite deep.</summary>
    [Test]
    public void ShrugsOffFireAndSuffersForWater()
    {
        foreach (EnemyKind kind in new[] { EnemyKind.CinderHound, EnemyKind.PyreImp })
        {
            EnemyBrain brain = Brain(kind);

            brain.Meet(new Hit(20, HitKind.Fire, 60)).Damage.ShouldBe(5);
            brain.Meet(new Hit(20, HitKind.Frost, 60)).Damage.ShouldBe(30);
            brain.Ignite(60);
            brain.Alight.ShouldBeFalse();
            brain.Meet(new Hit(20, HitKind.Light, 60)).Damage.ShouldBe(20);
            brain.Soak();
            brain.Meet(new Hit(20, HitKind.Light, 60)).Damage.ShouldBe(26);
        }
    }

    /// <summary>Blades glance off the colossus until water or frost has cooled it, and fire sets it glowing again.</summary>
    [Test]
    public void TurnsBladesUntilQuenched()
    {
        Hit blade = new(20, HitKind.Light, 60, 5);
        EnemyBrain brain = Brain(EnemyKind.Colossus);

        (brain.Meet(blade).Glanced, brain.Meet(blade).Damage).ShouldBe((true, 4));
        brain.Meet(new Hit(20, HitKind.Heavy, 60)).Glanced.ShouldBeFalse();
        brain.Meet(blade with { Coating = Coating.Rime }).Glanced.ShouldBeFalse();

        brain.Soak();
        brain.Bared.ShouldBeTrue();
        (brain.Meet(blade).Glanced, brain.Meet(blade).Damage).ShouldBe((false, 30));

        brain.Ignite(60);
        brain.Bared.ShouldBeFalse();
        brain.Meet(blade).Glanced.ShouldBeTrue();

        brain.Chill().ShouldBeFalse();
        brain.Bared.ShouldBeTrue();
        brain.Ignite(60);
        brain.Take(new Hit(10, HitKind.Frost, 60));
        (brain.Bared, brain.State == EnemyState.Frozen).ShouldBe((true, false));
    }

    /// <summary>A vent rests, spits and burns by turns, and says once when it goes up.</summary>
    [Test]
    public void SpitsBeforeItBurns()
    {
        FlameVent vent = new();

        new[] { 0, 2.1, 2.5, 3.2, 4, 4.2 }.Select(vent.At)
            .ShouldBe([FlameState.Resting, FlameState.Resting, FlameState.Spitting, FlameState.Burning, FlameState.Burning, FlameState.Resting]);
        new[] { 1, 2.5, 3.2, 3.4 }.Select(vent.Keep).ShouldBe([false, false, true, false]);
        (vent.Round(3.2), vent.Round(3.2 + vent.Period)).ShouldBe((0, 1));
        vent.Free();
    }

    /// <summary>An eruption burns whoever stands in it once, and not at all one warded against fire.</summary>
    [Test]
    public async Task BurnsWhoeverStandsOverAVent()
    {
        await Open(_ => false);
        FlameVent vent = level!.Flames.First();
        player!.Respawn(vent.Position);

        await Frames(250);

        float hurt = vitals.Max - vitals.Health;
        hurt.ShouldBeInRange(1, 20);

        vitals.Restore();
        player.Combat!.Reset();
        field!.Boons = Boons.None with { Fireproof = true };
        field.Enter(level, player);
        player.Respawn(vent.Position);
        await Frames(250);

        vitals.Health.ShouldBe(vitals.Max);
    }

    /// <summary>
    /// Those lying in wait are out of sight until someone walks in between them, and a boss calling its brood does not
    /// bring them out.
    /// </summary>
    [Test]
    public async Task SpringsItsAmbush()
    {
        await Open(enemy => enemy.Ambush || enemy.Kind == EnemyKind.Colossus || enemy.Dormant);
        List<Enemy> lurkers = [.. level!.Enemies.Where(enemy => enemy.Ambush)];
        lurkers.Count.ShouldBe(2);
        float middle = lurkers.Average(enemy => enemy.Position.X);
        Enemy colossus = level.Enemies.Single(enemy => enemy.Kind == EnemyKind.Colossus);

        colossus.Take(new Hit(colossus.Brain!.Stats.Health * 0.6f, HitKind.Lightning, colossus.Position.X - 30));
        await Frames(60);

        level.Enemies.Where(enemy => enemy.Dormant && !enemy.Ambush).ShouldAllBe(enemy => !enemy.Sleeping);
        lurkers.ShouldAllBe(enemy => enemy.Sleeping);

        player!.Respawn(new Vector2(middle - 120, 358));
        await Frames(20);
        lurkers.ShouldAllBe(enemy => enemy.Sleeping);

        player.Respawn(new Vector2(middle, 358));
        await Frames(5);
        lurkers.ShouldAllBe(enemy => !enemy.Sleeping && enemy.Visible);
    }

    /// <summary>Its sheets have every frame their wits ask for, and a pyre imp lobs coals.</summary>
    [Test]
    public async Task LobsCoals()
    {
        await Open(enemy => enemy.Kind == EnemyKind.PyreImp && !enemy.Ambush);
        foreach (Enemy extra in level!.Enemies.Skip(1).ToList())
        {
            extra.Free();
        }

        Enemy imp = level.Enemies.Single();
        player!.Respawn(imp.Position + new Vector2(-120, 0));
        imp.Brain!.Rouse(player.Position.X);

        bool coal = false;
        for (int i = 0; i < 240 && !coal; i++)
        {
            await Frames(1);
            coal = field!.GetChildren().OfType<Projectile>().Any(shot => shot.Kind == ProjectileKind.Cinder);
        }

        coal.ShouldBeTrue();
        new[] { "CinderHound", "PyreImp", "Colossus" }
            .Select(name => GD.Load<Texture2D>($"res://Assets/Enemies/{name}.png").GetSize())
            .ShouldBe([new Vector2(768, 480), new Vector2(288, 192), new Vector2(576, 384)]);
    }

    /// <summary>A shrine gives its blessing once in each visit.</summary>
    [Test]
    public void BlessesOnce()
    {
        Shrine shrine = new() { Position = new Vector2(100, 358), Blessing = Buff.Fireward };

        shrine.Reaches(new Vector2(110, 358)).ShouldBeTrue();
        shrine.Reaches(new Vector2(140, 358)).ShouldBeFalse();
        (shrine.Pray(), shrine.Pray(), shrine.Reaches(shrine.Position)).ShouldBe((true, false, false));
        shrine.Restore();
        shrine.Reaches(shrine.Position).ShouldBeTrue();
        shrine.Free();
    }

    /// <summary>The scale from the colossus keeps fire off its wearer.</summary>
    [Test]
    public void KeepsFireOffWithTheScale()
    {
        Satchel satchel = new();
        Charms charms = new(satchel, new Progression(satchel));
        charms.Enhance(Boons.None, 1).Fireproof.ShouldBeFalse();

        charms.Grant(Charm.Salamander);

        charms.Enhance(Boons.None, 1).Fireproof.ShouldBeTrue();
    }

    /// <summary>The board posts nothing for the Ashlands until they have been walked into.</summary>
    [Test]
    public void PostsItsBountiesOnceSeen()
    {
        Satchel satchel = new();
        BountyBoard board = new(satchel, new Charms(satchel, new Progression(satchel)));
        board.Posted.Select(contract => contract.Id).ShouldNotContain("coalpack");
        int before = board.Posted.Count;

        satchel.Visit(Location.Ashlands.ToString());

        board.Posted.Count.ShouldBe(before + 2);
        new BountyMenu(board).Rows.Select(row => row.Label).ShouldContain("Coal pack");
    }

    private EnemyBrain Brain(EnemyKind kind)
    {
        EnemyBrain brain = new();
        brain.Begin(kind, 100, 0, 0, 400, true);
        return brain;
    }

    // The Ashlands with only the enemies asked for, and a player who stands where put.
    private async Task Open(Func<Enemy, bool> keep)
    {
        level = GD.Load<PackedScene>("res://Scenes/Ashlands.tscn").Instantiate<Level>();
        foreach (Enemy enemy in level.Enemies.ToList())
        {
            if (keep(enemy))
            {
                enemy.Brain = new EnemyBrain();
            }
            else
            {
                enemy.Free();
            }
        }

        vitals = new Vitals();
        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Move = new Mock<IInputAxis>().Object;
        player.Jump = new Mock<IInput>().Object;
        player.Attack = new Mock<IInput>().Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(vitals);
        field = new Battlefield { Perception = new Perception() };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(level.SpawnPoint);
        await Frames(5);
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
