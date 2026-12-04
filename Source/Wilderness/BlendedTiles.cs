namespace Markwardt.PixelSidescroller;

/// <summary>Makes the ground of a wilderness: one country's tiles giving way to another's by degrees.</summary>
internal interface IBlendedTiles
{
    /// <summary>
    /// Makes a tile set of two that share a layout. Its sources run from the western tiles at step 0 to the eastern ones
    /// at step <paramref name="steps"/>, those between speckled with ever more of the eastern. Each step comes in several
    /// speckings that join one another without seams, so that no pattern shows: the source of one is the step times
    /// <paramref name="variants"/>, plus which specking it is.
    /// </summary>
    /// <param name="west">The western country's tiles.</param>
    /// <param name="east">The eastern country's tiles.</param>
    /// <param name="steps">How many steps lie between the one and the other.</param>
    /// <param name="variants">How many speckings each step comes in.</param>
    /// <returns>The tile set, with the western tiles' collision.</returns>
    TileSet Blend(TileSet west, TileSet east, int steps, int variants);
}

/// <inheritdoc />
internal sealed class BlendedTiles : IBlendedTiles
{
    private readonly int tile = 32;

    // The speckles come in clumps of about this many pixels, rather than as static.
    private readonly int clump = 8;

    /// <inheritdoc />
    public TileSet Blend(TileSet west, TileSet east, int steps, int variants)
    {
        TileSetAtlasSource shape = Atlas(west);
        Image from = Pixels(shape);
        Image to = Pixels(Atlas(east));
        List<int[]> orders = [.. Enumerable.Range(0, variants).Select(Order)];
        TileSet blended = new() { TileSize = new Vector2I(tile, tile) };
        blended.AddPhysicsLayer();
        blended.SetPhysicsLayerCollisionLayer(0, west.GetPhysicsLayerCollisionLayer(0));
        for (int id = 0; id < (steps + 1) * variants; id++)
        {
            int[] order = orders[id % variants];
            TileSetAtlasSource source = new()
            {
                Texture = ImageTexture.CreateFromImage(Mix(from, to, order, order.Length * (id / variants) / steps)),
                TextureRegionSize = new Vector2I(tile, tile),
            };
            blended.AddSource(source, id);
            for (int index = 0; index < shape.GetTilesCount(); index++)
            {
                Vector2I at = shape.GetTileId(index);
                source.CreateTile(at);
                Collide(shape.GetTileData(at, 0), source.GetTileData(at, 0));
            }
        }

        return blended;
    }

    private TileSetAtlasSource Atlas(TileSet set) => (TileSetAtlasSource)set.GetSource(set.GetSourceId(0));

    private Image Pixels(TileSetAtlasSource source)
    {
        Image image = source.Texture.GetImage();
        image.Convert(Image.Format.Rgba8);
        return image;
    }

    private void Collide(TileData from, TileData to)
    {
        for (int polygon = 0; polygon < from.GetCollisionPolygonsCount(0); polygon++)
        {
            to.AddCollisionPolygon(0);
            to.SetCollisionPolygonPoints(0, polygon, from.GetCollisionPolygonPoints(0, polygon));
            to.SetCollisionPolygonOneWay(0, polygon, from.IsCollisionPolygonOneWay(0, polygon));
        }
    }

    // The first so many pixels of a tile's square, in a fixed clumped order, are taken from the second picture.
    private Image Mix(Image from, Image to, int[] order, int taken)
    {
        byte[] data = from.GetData();
        byte[] other = to.GetData();
        int width = from.GetWidth();
        for (int y = 0; y < from.GetHeight(); y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (order[((y % tile) * tile) + (x % tile)] < taken)
                {
                    int at = ((y * width) + x) * 4;
                    other.AsSpan(at, 4).CopyTo(data.AsSpan(at, 4));
                }
            }
        }

        return Image.CreateFromData(width, from.GetHeight(), false, Image.Format.Rgba8, data);
    }

    // Each pixel's place in the order of being given over: smooth noise that repeats from tile to tile, so no seams show.
    // The speckings differ only inside the tile, and share the noise along its edges, so that any can lie beside any.
    private int[] Order(int variant)
    {
        int cells = tile / clump;
        float Lattice(int x, int y)
        {
            int across = Mathf.PosMod(x, cells);
            int down = Mathf.PosMod(y, cells);
            int salt = across == 0 || down == 0 ? 0 : variant;
            return Mathf.PosMod(Mathf.Sin((across * 12.9898f) + (down * 78.233f) + (salt * 37.719f)) * 43758.547f, 1);
        }

        float Smooth(int x, int y)
        {
            float across = (x % clump) / (float)clump;
            float down = (y % clump) / (float)clump;
            float above = Mathf.Lerp(Lattice(x / clump, y / clump), Lattice((x / clump) + 1, y / clump), across);
            float below = Mathf.Lerp(Lattice(x / clump, (y / clump) + 1), Lattice((x / clump) + 1, (y / clump) + 1), across);

            // A little grain on top roughens the edges of the clumps.
            return Mathf.Lerp(above, below, down) + (Mathf.PosMod(Mathf.Sin((x * 39.346f) + (y * 11.135f)) * 43758.547f, 1) * 0.15f);
        }

        int[] order = new int[tile * tile];
        int place = 0;
        foreach (int pixel in Enumerable.Range(0, order.Length).OrderBy(pixel => Smooth(pixel % tile, pixel / tile)))
        {
            order[pixel] = place++;
        }

        return order;
    }
}
