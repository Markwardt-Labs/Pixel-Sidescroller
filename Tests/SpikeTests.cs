namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the floor spikes: their round and whom they catch.</summary>
internal sealed class SpikeTests(Node testScene) : TestClass(testScene)
{
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Vitals vitals = null!;

    /// <summary>Loads the barrow with only one skeleton in it.</summary>
    [Setup]
    public async Task Load()
    {
        level = GD.Load<PackedScene>("res://Scenes/Barrow.tscn").Instantiate<Level>();
        foreach (Enemy enemy in level.Enemies.ToList())
        {
            if (enemy.Name == "Skeleton")
            {
                enemy.Brain = new EnemyBrain();
                continue;
            }

            enemy.Free();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Move = new Mock<IInputAxis>().Object;
        player.Jump = new Mock<IInput>().Object;
        player.Attack = new Mock<IInput>().Object;
        player.Secondary = new Mock<IInput>().Object;
        player.Crouch = new Mock<IInput>().Object;
        vitals = new Vitals();
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(vitals);
        field = new Battlefield { Perception = new Perception() };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(new Vector2(200, 354));
        await Frames(2);
    }

    /// <summary>Removes the scene.</summary>
    [Cleanup]
    public void Unload()
    {
        field.Free();
        player.Free();
        level.Free();
    }

    /// <summary>They sink, show their points and rise, round after round.</summary>
    [Test]
    public void KeepsTheirRound()
    {
        Spikes trap = level.Traps.First();

        trap.At(0).ShouldBe(SpikeState.Down);
        trap.At(1.7).ShouldBe(SpikeState.Warning);
        trap.At(2.2).ShouldBe(SpikeState.Up);
        trap.At(trap.Period + 0.1).ShouldBe(SpikeState.Down);
        trap.Round(trap.Period + 0.1).ShouldBe(1);
        trap.Keep(2.2).ShouldBeTrue();
        trap.Keep(2.3).ShouldBeFalse();
        trap.GetNode<Sprite2D>("Sprite").Frame.ShouldBe((int)SpikeState.Up);
    }

    /// <summary>Someone standing on them is caught once at each rise, and no more.</summary>
    [Test]
    public async Task CatchesWhoeverStandsThere()
    {
        Spikes trap = level.Traps.First();
        player.Respawn(trap.Position);

        await Frames(165);

        vitals.Health.ShouldBe(vitals.Max - 14);
    }

    /// <summary>The dead on their rounds step round them, but not one in a fight.</summary>
    [Test]
    public async Task CatchesOnlyTheRoused()
    {
        Spikes trap = level.Traps.First();
        Enemy skeleton = level.Enemies.Single();
        trap.Position = skeleton.Position;
        float health = skeleton.Brain!.Health;
        for (int i = 0; i < 165; i++)
        {
            await Frames(1);
            trap.Position = skeleton.Position;
        }

        skeleton.Brain.Health.ShouldBe(health);

        // Past the end of the rise under way, so that exactly one more follows.
        await Frames(15);
        for (int i = 0; i < 150; i++)
        {
            skeleton.Brain.Stagger(1);
            trap.Position = skeleton.Position;
            await Frames(1);
        }

        skeleton.Brain.Health.ShouldBe(health - 30);
    }

    /// <summary>Those mirroring a level keep the simulating player's time.</summary>
    [Test]
    public async Task IsShared()
    {
        WorldUpdate world = field.Capture();
        world.TrapClock.ShouldBeGreaterThan(0);
        world.TrapClock = 2.2f;
        field.Mirrored = true;

        field.Reflect(world);
        await Frames(2);

        level.Traps.First().State.ShouldBe(SpikeState.Up);
    }

    /// <summary>Every set lies in a floor, clear of chests, doors and waystones.</summary>
    [Test]
    public void IsPlacedSensibly()
    {
        List<Spikes> traps = [.. level.Traps];
        traps.ShouldNotBeEmpty();
        foreach (Spikes trap in traps)
        {
            level.Covered(trap.Position + new Vector2(-14, 4)).ShouldBeTrue(trap.Name);
            level.Covered(trap.Position + new Vector2(14, 4)).ShouldBeTrue(trap.Name);
            level.ChestAt(trap.Position).ShouldBeNull(trap.Name);
            level.DoorAt(trap.Position).ShouldBeNull(trap.Name);
            level.WaystoneAt(trap.Position).ShouldBeNull(trap.Name);
        }
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
