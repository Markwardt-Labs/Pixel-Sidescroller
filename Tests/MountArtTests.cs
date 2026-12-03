namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the mount sheets and the saddle points recorded for them.</summary>
internal sealed class MountArtTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Every frame holds an animal with its saddle where the table says, and the rider's art exists.</summary>
    [Test]
    public void PutsEverySaddleOnItsAnimal()
    {
        foreach (MountKind kind in Enum.GetValues<MountKind>())
        {
            Image image = GD.Load<Texture2D>($"res://Assets/Mounts/{kind}.png").GetImage();
            image.GetSize().ShouldBe(new Vector2I(MountSheet.CellWidth * MountSheet.Columns, MountSheet.CellHeight * MountSheet.Rows));
            IReadOnlyList<Vector2I> saddles = MountAnchors.Of(kind);
            saddles.Count.ShouldBe(MountSheet.Columns * MountSheet.Rows);
            for (int frame = 0; frame < saddles.Count; frame++)
            {
                Vector2I cell = new((frame % 6) * MountSheet.CellWidth, (frame / 6) * MountSheet.CellHeight);
                bool near = Enumerable.Range(-3, 7).Any(dx => Enumerable.Range(-2, 6).Any(dy => image.GetPixelv(cell + saddles[frame] + new Vector2I(dx, dy)).A > 0));
                near.ShouldBeTrue($"{kind} frame {frame}");
                saddles[frame].Y.ShouldBeInRange(30, 80, $"{kind} frame {frame}");
            }
        }
    }

    /// <summary>The paddock holds one of each, over ground, and the player scene cuts mount sheets correctly.</summary>
    [Test]
    public void PlacesAPaddockAndCutsSheets()
    {
        Level village = GD.Load<PackedScene>("res://Scenes/Level.tscn").Instantiate<Level>();
        List<Steed> steeds = [.. village.Steeds];
        TileMapLayer terrain = village.GetNode<TileMapLayer>("Terrain");

        steeds.Select(steed => steed.Kind).ShouldBe(Enum.GetValues<MountKind>());
        foreach (Steed steed in steeds)
        {
            terrain.GetCellSourceId(terrain.LocalToMap(steed.Position)).ShouldBe(0);
            Sprite2D sprite = steed.GetNode<Sprite2D>("Sprite");
            (sprite.Hframes, sprite.Vframes).ShouldBe((MountSheet.Columns, MountSheet.Rows));
            sprite.Offset.ShouldBe(-MountSheet.Feet);
        }

        village.SteedAt(steeds[1].Position).ShouldBe(steeds[1]);
        village.SteedAt(steeds[1].Position + new Vector2(300, 0)).ShouldBeNull();
        village.Free();
        Player player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        Sprite2D mount = player.GetNode<Sprite2D>("Mount");
        (mount.Hframes, mount.Vframes).ShouldBe((MountSheet.Columns, MountSheet.Rows));
        mount.Offset.ShouldBe(-MountSheet.Feet);
        player.Free();
    }
}
