namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Fights the slimes in the real cave scene.</summary>
internal sealed class CaveTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> down = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Vitals vitals = null!;
    private int poisonings;

    /// <summary>Loads the cave with the guard under the test's control.</summary>
    [Setup]
    public async Task Load()
    {
        down.Clear();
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
        Mock<IInput> guard = new Mock<IInput>();
        guard.Setup(i => i.IsPressed()).Returns(() => down.Contains("secondary"));
        player.Secondary = guard.Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(vitals);
        field = new Battlefield { Perception = new Perception() };
        field.Poisoned += () => poisonings++;
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(level.GetNode<Marker2D>("Checkpoints/Mouth").Position);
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

    /// <summary>Slimes stand on the cave floor, well clear of the doorways and the miner.</summary>
    [Test]
    public async Task KeepsItsSlimesOnTheFloor()
    {
        level.Hostile.ShouldBeTrue();
        List<Enemy> slimes = [.. level.Enemies];
        slimes.Count.ShouldBe(3);
        await Frames(180);

        TileMapLayer terrain = level.GetNode<TileMapLayer>("Terrain");
        foreach (Enemy slime in slimes)
        {
            slime.Kind.ShouldBe(EnemyKind.Slime);
            (float minimum, float maximum) = level.GroundSpan(slime.Position);
            maximum.ShouldBeGreaterThan(minimum, slime.Name);
            slime.Position.X.ShouldBeInRange(minimum, maximum, slime.Name);
            terrain.GetCellSourceId(terrain.LocalToMap(slime.Position + new Vector2(0, 8))).ShouldBeGreaterThanOrEqualTo(0, slime.Name);
            level.GetNode("Doors").GetChildren().Cast<Door>().ShouldAllBe(door => Mathf.Abs(door.Position.X - slime.Position.X) > 100);
            level.Npcs.Where(npc => npc.Character == "miner").ShouldAllBe(npc => Mathf.Abs(npc.Position.X - slime.Position.X) > 150);
        }
    }

    /// <summary>A slime's hit box reaches up to where arrows and bolts leave the hand.</summary>
    [Test]
    public void CanBeHitFromTheHand()
    {
        Enemy slime = level.Enemies.First();

        slime.Body.HasPoint(slime.Position + new Vector2(0, -31)).ShouldBeTrue();
    }

    /// <summary>Venom that gets through poisons; venom caught on the guard does not.</summary>
    [Test]
    public async Task PoisonsOnlyThroughTheGuard()
    {
        player.Motor!.Face(true);
        Blow venom = new() { Damage = 7, Hit = (int)HitKind.Venom, FromX = player.Position.X + 20, Attacker = -1 };
        down.Add("secondary");
        await Frames(30);

        field.Suffer(venom);
        poisonings.ShouldBe(0);

        down.Clear();
        await Frames(60);
        field.Suffer(venom);

        poisonings.ShouldBe(1);
        vitals.Health.ShouldBeLessThan(vitals.Max - 6);
    }

    /// <summary>A slime that has noticed the player hops over and lands venom on them.</summary>
    [Test]
    public async Task ComesForThePlayer()
    {
        Enemy slime = level.Enemies.First();
        float start = slime.Position.X;
        player.Respawn(new Vector2(start - 100, slime.Position.Y));
        player.Motor!.Face(true);

        await Frames(360);

        poisonings.ShouldBeGreaterThan(0);
        slime.Position.X.ShouldBeLessThan(start);
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
