namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks that what is placed about the terrain levels rests on it.</summary>
internal sealed class PlacementTests(Node testScene) : TestClass(testScene)
{
    /// <summary>The smithy and the market stall keep the rain off what stands under them, but not off their roofs.</summary>
    [Test]
    public void ShelterFromTheRainUnderARoof()
    {
        Level village = GD.Load<PackedScene>("res://Scenes/Level.tscn").Instantiate<Level>();

        new[] { new Vector2(456, 330), new Vector2(672, 330), new Vector2(456, 250), new Vector2(900, 330) }
            .Select(village.Sheltered)
            .ShouldBe([true, true, false, false]);
        village.Free();
    }

    /// <summary>Someone standing behind another keeps their mark to themselves.</summary>
    [Test]
    public void PutsAwayTheMarkOfWhoeverStandsBehind()
    {
        Level village = GD.Load<PackedScene>("res://Scenes/Level.tscn").Instantiate<Level>();
        List<Npc> here = [.. village.Npcs];
        Npc behind = here[0];
        Npc front = here[1];
        front.Position = behind.Position + new Vector2(6, 0);

        village.Declutter();

        (behind.Overlapped, front.Overlapped).ShouldBe((true, false));
        front.Away = true;
        village.Declutter();
        behind.Overlapped.ShouldBeFalse();
        village.Free();
    }

    /// <summary>Nothing standing in the open hangs over a drop, floats, or is sunk into a step beside it.</summary>
    [Test]
    public void RestsEverythingOnTheGround()
    {
        // Rock mouths of caves are meant to run into the slopes beside them.
        List<string> built = ["CaveMouthWest", "CaveMouthEast"];
        foreach (string name in new[] { "Level", "Wilds", "Cave", "Barrow", "Frostfell", "Mirefen", "Spire", "Ashlands", "Workings", "Icefall", "Coast", "Glasslands" })
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            TileMapLayer terrain = level.GetNode<TileMapLayer>("Terrain");
            bool Filled(float x, float y) => terrain.GetCellSourceId(terrain.LocalToMap(new Vector2(x, y))) >= 0;
            foreach (string group in new[] { "Scenery", "Decor", "Cover", "Garden", "Urns", "Springs", "Caches", "Tomes" })
            {
                foreach (Node2D thing in level.GetNodeOrNull(group)?.GetChildren().OfType<Node2D>() ?? [])
                {
                    (Image image, Vector2 offset) = Picture(thing.GetNodeOrNull<Sprite2D>("Sprite") ?? thing);
                    Rect2I used = image.GetUsedRect();
                    float left = thing.Position.X + offset.X;
                    float feet = thing.Position.Y + offset.Y + used.End.Y;
                    foreach (int column in Enumerable.Range(used.Position.X, used.Size.X).Where(column => image.GetPixel(column, used.End.Y - 1).A > 0))
                    {
                        string what = $"{name} {thing.Name} at {left + column}";
                        Enumerable.Range(0, 4).Any(down => Filled(left + column, feet + down)).ShouldBeTrue($"{what} is unsupported");
                        if (!built.Contains(thing.Name))
                        {
                            Filled(left + column, feet - 12).ShouldBeFalse($"{what} is buried");
                        }
                    }
                }
            }

            level.Free();
        }
    }

    /// <summary>Everything hanging from a ceiling is fixed to rock along the whole of its root.</summary>
    [Test]
    public void HangsEverythingFromRock()
    {
        foreach (string name in new[] { "Cave", "Barrow", "Workings" })
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            TileMapLayer terrain = level.GetNode<TileMapLayer>("Terrain");
            IEnumerable<Node2D> fixtures = level.GetNode("Hanging").GetChildren().OfType<Sprite2D>();
            foreach (Node2D thing in fixtures.Concat(level.Dripstones))
            {
                (Image image, Vector2 offset) = Picture(thing.GetNodeOrNull<Sprite2D>("Sprite") ?? thing);
                Rect2I used = image.GetUsedRect();
                foreach (int column in Enumerable.Range(used.Position.X, used.Size.X).Where(column => image.GetPixel(column, used.Position.Y).A > 0))
                {
                    Vector2 root = thing.Position + offset + new Vector2(column + 0.5f, used.Position.Y - 0.5f);
                    terrain.GetCellSourceId(terrain.LocalToMap(root)).ShouldBeGreaterThanOrEqualTo(0, $"{name} {thing.Name} hangs from nothing at {root}");
                }
            }

            level.Free();
        }
    }

    /// <summary>Every enemy is posted where all of it has room, so that its first step does not shift it.</summary>
    [Test]
    public void PostsEveryEnemyWithRoomToStand()
    {
        foreach (string name in new[] { "Level", "Wilds", "Cave", "Barrow", "Frostfell", "Mirefen", "Pit", "Spire", "Workings", "Icefall", "Coast", "Glasslands" })
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            foreach (Enemy enemy in level.Enemies)
            {
                (float minimum, float maximum) = level.GroundSpan(enemy.Position, enemy.Footing);
                enemy.Position.X.ShouldBeInRange(minimum, maximum, $"{name} {enemy.Name}");
            }

            level.Free();
        }
    }

    private (Image Image, Vector2 Offset) Picture(Node2D thing)
    {
        if (thing is AnimatedSprite2D animated)
        {
            return (animated.SpriteFrames.GetFrameTexture(animated.Animation, 0).GetImage(), animated.Offset);
        }

        Sprite2D sprite = (Sprite2D)thing;
        Image image = sprite.Texture.GetImage();
        return (image.GetRegion(new Rect2I(0, 0, image.GetWidth() / sprite.Hframes, image.GetHeight() / sprite.Vframes)), sprite.Offset);
    }
}
