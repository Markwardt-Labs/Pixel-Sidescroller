namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Walks and fights in the real Frostfell scene.</summary>
internal sealed class FrostfellTests(Node testScene) : TestClass(testScene)
{
    private readonly List<Sound> heard = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Vitals vitals = null!;
    private int numbings;

    private Enemy Troll => level.Enemies.Single(enemy => enemy.Kind == EnemyKind.Troll);

    /// <summary>Loads the pass and stands the player at its mouth.</summary>
    [Setup]
    public async Task Load()
    {
        heard.Clear();
        numbings = 0;
        vitals = new Vitals();
        level = GD.Load<PackedScene>("res://Scenes/Frostfell.tscn").Instantiate<Level>();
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
        field.Numbed += () => numbings++;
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

    /// <summary>It is a cold, hostile place with ice, fires to warm by, ledges and a way home.</summary>
    [Test]
    public void IsColdWithFiresAndIce()
    {
        (level.Cold, level.Outdoors, level.Hostile).ShouldBe((true, true, true));
        level.Crumbles.Count().ShouldBe(3);
        level.IceAt(new Vector2(2000, 358)).ShouldBeTrue();
        level.IceAt(new Vector2(2600, 358)).ShouldBeFalse();
        level.WarmthAt(new Vector2(2950, 358)).ShouldBeTrue();
        level.WarmthAt(new Vector2(2600, 358)).ShouldBeFalse();
        level.Door("East").Destination.ShouldBe(Location.Village);
        level.Npcs.Select(npc => npc.Character).ShouldBe(["guide"]);
        level.Fishing.Single().Waters.ShouldBe(Waters.Ice);
        level.Waystones.Single().Id.ShouldBe("frostfell");
    }

    /// <summary>Every creature stands on ground it can walk, and the dormant wolves are out of sight.</summary>
    [Test]
    public async Task PlacesItsEnemies()
    {
        await Frames(60);

        foreach (Enemy enemy in level.Enemies)
        {
            (float minimum, float maximum) = level.GroundSpan(enemy.Position, enemy.Footing);
            maximum.ShouldBeGreaterThan(minimum, enemy.Name);
            enemy.Position.X.ShouldBeInRange(minimum, maximum, enemy.Name);
            Sprite2D sprite = enemy.GetNode<Sprite2D>("Sprite");
            (sprite.Texture.GetWidth() % sprite.Hframes, sprite.Texture.GetHeight() % sprite.Vframes).ShouldBe((0, 0), enemy.Name);
        }

        List<Enemy> den = [.. level.Enemies.Where(enemy => enemy.Dormant)];
        den.Count.ShouldBe(2);
        den.ShouldAllBe(wolf => wolf.Kind == EnemyKind.FrostWolf && wolf.Sleeping && !wolf.Visible);
        level.GroundSpan(Troll.Position, Troll.Footing).Maximum.ShouldBeLessThan(712);
        Troll.Warded(800).ShouldBeTrue();
        Troll.Warded(500).ShouldBeFalse();
    }

    /// <summary>One wolf that has seen the player howls up whatever of the pack is near.</summary>
    [Test]
    public async Task HowlsUpThePack()
    {
        List<Enemy> pair = [.. level.Enemies.Where(enemy => enemy.Kind == EnemyKind.FrostWolf && enemy.Position.X is > 2300 and < 2600)];
        pair.Count.ShouldBe(2);
        Enemy first = pair.MaxBy(wolf => wolf.Position.X)!;
        first.Brain!.Rouse(2700);

        await Frames(10);

        heard.ShouldContain(Sound.Howl);
        pair.ShouldAllBe(wolf => !wolf.Brain!.Unaware);
    }

    /// <summary>An imp's snowball chills whoever it hits.</summary>
    [Test]
    public async Task ChillsWithSnowballs()
    {
        Enemy imp = level.Enemies.Single(enemy => enemy.Name == "Imp");
        Alone(imp);
        player.Respawn(new Vector2(imp.Position.X + 120, 358));
        imp.Brain!.Rouse(player.Position.X);

        await Until(() => numbings > 0, 600);

        vitals.Health.ShouldBeLessThan(vitals.Max);
    }

    /// <summary>The troll sends spikes of ice along the ground and, hard pressed, calls its wolves.</summary>
    [Test]
    public async Task SendsIceSpikesAndCallsItsWolves()
    {
        Enemy troll = Troll;
        player.Respawn(troll.Position + new Vector2(200, 0));
        troll.Brain!.Rouse(player.Position.X);

        await Until(() => field.GetChildren().OfType<Projectile>().Any(shot => shot.Kind == ProjectileKind.Rime), 300);
        field.Boss.ShouldBeSameAs(troll);
        troll.Title.ShouldBe("The Rime Troll");

        vitals.Heal(vitals.Max);
        troll.Brain.Take(new Hit(troll.Brain.Stats.Health * 0.6f, HitKind.Heavy, player.Position.X));

        await Until(() => level.Enemies.Where(enemy => enemy.Dormant).All(wolf => !wolf.Sleeping), 300);
        heard.ShouldContain(Sound.Roar);
    }

    /// <summary>A ledge over the chasm bears the player a moment and then drops them.</summary>
    [Test]
    public async Task DropsThroughARottenLedge()
    {
        Crumble ledge = level.Crumbles.First();
        player.Respawn(ledge.Position);

        await Until(() => ledge.State == CrumbleState.Cracking, 60);
        player.Position.Y.ShouldBe(358, 2);
        await Until(() => ledge.State == CrumbleState.Fallen, 60);
        await Until(() => player.Position.Y > 380, 60);

        heard.ShouldContain(Sound.Crack);
    }

    /// <summary>Feet slide on the ice unless the Winter Heart steadies them.</summary>
    [Test]
    public async Task SlidesOnTheIce()
    {
        Alone(null);
        player.Respawn(new Vector2(2000, 358));
        await Frames(10);
        player.Slick.ShouldBeTrue();

        field.Boons = new Boons { SureFooted = true };
        await Frames(3);
        player.Slick.ShouldBeFalse();

        field.Boons = new Boons();
        player.Respawn(new Vector2(2600, 358));
        await Frames(10);
        player.Slick.ShouldBeFalse();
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
