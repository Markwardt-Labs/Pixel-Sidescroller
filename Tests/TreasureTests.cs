namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the treasure chests placed in the levels and the coins thrown from them.</summary>
internal sealed class TreasureTests(Node testScene) : TestClass(testScene)
{
    // The top of the collision shape of the tile just under a spot.
    private float Surface(Level level, Vector2 spot)
    {
        TileMapLayer terrain = level.GetNode<TileMapLayer>("Terrain");
        Vector2I cell = terrain.LocalToMap(spot + new Vector2(0, 4));
        TileData tile = terrain.GetCellTileData(cell);
        return terrain.MapToLocal(cell).Y + tile.GetCollisionPolygonPoints(0, 0).Min(point => point.Y);
    }

    /// <summary>Every chest has its own name and real contents, and stands on ground.</summary>
    [Test]
    public async Task PlacesChestsOnGround()
    {
        CraftingBook book = await Books.Load();
        List<string> names = [];
        foreach (string scene in new[] { "Level", "Cave", "Wilds", "Barrow", "Frostfell", "Mirefen", "Spire", "Ashlands", "Workings", "Icefall", "Coast", "Glasslands" })
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{scene}.tscn").Instantiate<Level>();
            TestScene.AddChild(level);
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
            TreasureChest[] chests = [.. level.Chests];
            chests.ShouldNotBeEmpty(scene);
            foreach (TreasureChest chest in chests)
            {
                names.Add(chest.Id);
                chest.Coins.ShouldBeGreaterThan(0, chest.Id);
                book.Items.ContainsKey(chest.Item).ShouldBeTrue(chest.Id);
                chest.Amount.ShouldBeGreaterThan(0, chest.Id);
                Surface(level, chest.Position).ShouldBe(chest.Position.Y, 1, chest.Id);
                level.ChestAt(chest.Position + new Vector2(10, 0)).ShouldBeSameAs(chest);
                chest.Opened = true;
                chest.GetNode<Sprite2D>("Sprite").Frame.ShouldBe(1);
                level.ChestAt(chest.Position).ShouldBeNull();
            }

            level.Free();
        }

        names.ShouldBeUnique();
    }

    /// <summary>A thrown coin falls to the ground, then flies to whoever is near and is collected.</summary>
    [Test]
    public void CollectsACoin()
    {
        Coin coin = new() { Hframes = 4, Velocity = new Vector2(30, -150), Value = 3, Position = new Vector2(0, 60) };
        Func<Vector2, bool> ground = point => point.Y >= 100;
        Vector2 far = new(900, 76);
        for (int i = 0; i < 120; i++)
        {
            coin.Fly(1.0 / 60, ground, far).ShouldBeFalse();
        }

        coin.Position.Y.ShouldBe(97, 4);
        Vector2 near = coin.Position + new Vector2(30, -24);
        bool collected = false;
        for (int i = 0; i < 60 && !collected; i++)
        {
            collected = coin.Fly(1.0 / 60, ground, near);
        }

        collected.ShouldBeTrue();
        coin.Free();
    }

    /// <summary>One that nobody comes near finds its way to them after a while.</summary>
    [Test]
    public void GathersAForgottenCoin()
    {
        Coin coin = new() { Hframes = 4 };
        bool collected = false;
        int steps = 0;
        for (; steps < 900 && !collected; steps++)
        {
            collected = coin.Fly(1.0 / 60, point => point.Y >= 0, new Vector2(600, 0));
        }

        collected.ShouldBeTrue();
        steps.ShouldBeGreaterThan(240);
        coin.Free();
    }
}
