namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Plays the real scenes with scripted input.</summary>
internal sealed class GameTests(Node testScene) : TestClass(testScene)
{
    private Game game = null!;
    private Player player = null!;
    private Level level = null!;
    private float move;

    /// <summary>Loads a fresh game with the player's input under the test's control.</summary>
    [Setup]
    public async Task Load()
    {
        move = 0;
        game = GD.Load<PackedScene>("res://Scenes/Game.tscn").Instantiate<Game>();
        player = game.GetNode<Player>("Player");
        Mock<IInputAxis> axis = new Mock<IInputAxis>();
        axis.Setup(a => a.Value).Returns(() => move);
        player.Move = axis.Object;
        player.Jump = new Mock<IInput>().Object;
        player.Attack = new Mock<IInput>().Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        TestScene.AddChild(game);
        level = game.GetNode<Level>("Level");
        await Frames(30);
    }

    /// <summary>Removes the game.</summary>
    [Cleanup]
    public void Unload() => game.Free();

    /// <summary>The player starts standing on the ground at the spawn point.</summary>
    [Test]
    public void StandsAtSpawn()
    {
        player.IsOnFloor().ShouldBeTrue();
        player.Position.X.ShouldBe(level.SpawnPoint.X, 1);
        player.Position.Y.ShouldBe(level.SpawnPoint.Y, 2);
    }

    /// <summary>Steering moves the player and turns the sprite.</summary>
    [Test]
    public async Task RunsAndTurns()
    {
        move = 1;
        await Frames(30);
        float right = player.Position.X;
        right.ShouldBeGreaterThan(level.SpawnPoint.X + 40);
        player.GetNode<Sprite2D>("Sprite").FlipH.ShouldBeFalse();

        move = -1;
        await Frames(20);

        player.Position.X.ShouldBeLessThan(right);
        player.GetNode<Sprite2D>("Sprite").FlipH.ShouldBeTrue();
    }

    /// <summary>The level's left edge is a wall.</summary>
    [Test]
    public async Task StopsAtTheLevelEdge()
    {
        move = -1;
        await Frames(60);

        player.Position.X.ShouldBeGreaterThan(0);
    }

    /// <summary>Falling out of the level returns the player to the last checkpoint passed.</summary>
    [Test]
    public async Task ReturnsToCheckpointAfterFalling()
    {
        Marker2D camp = level.GetNode<Marker2D>("Checkpoints/Camp");
        player.Position = camp.Position + new Vector2(20, 0);
        await Frames(10);

        player.Position = new Vector2(camp.Position.X + 30, level.KillHeight + 10);
        await Frames(30);

        player.Position.X.ShouldBe(camp.Position.X, 1);
        player.IsOnFloor().ShouldBeTrue();
    }

    /// <summary>The spawn point and every checkpoint have ground under them.</summary>
    [Test]
    public void RespawnPointsAreOverGround()
    {
        TileMapLayer terrain = level.GetNode<TileMapLayer>("Terrain");
        IEnumerable<Vector2> points = level.GetNode("Checkpoints").GetChildren().Cast<Marker2D>().Select(m => m.Position).Append(level.SpawnPoint);

        foreach (Vector2 point in points)
        {
            terrain.GetCellSourceId(terrain.LocalToMap(point)).ShouldBe(0);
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
