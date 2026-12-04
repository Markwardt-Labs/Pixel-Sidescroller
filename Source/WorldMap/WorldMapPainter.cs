namespace Markwardt.PixelSidescroller;

/// <summary>
/// Paints the world map from isometric tiles: the ground with natural edges, the roads joined to their neighbors,
/// then the trees, rocks and landmarks from the back to the front.
/// </summary>
internal interface IWorldMapPainter
{
    /// <summary>Paints the whole map, with landmarks only for the places given.</summary>
    /// <param name="art">The sheets to paint from.</param>
    /// <param name="roads">The pairs of areas roads join.</param>
    /// <param name="places">The places visited.</param>
    /// <returns>The map.</returns>
    Image Paint(MapArt art, IReadOnlyList<(Location From, Location To)> roads, IReadOnlyList<Location> places);

    /// <summary>
    /// Draws a line round each of an area's landmarks, edged with a dark one, to show it is the one picked.
    /// </summary>
    /// <param name="landmarks">The sheet of landmarks.</param>
    /// <param name="site">The area.</param>
    /// <param name="places">The places visited.</param>
    /// <param name="color">The color of the line.</param>
    /// <returns>An image four pixels wider and taller than the area's <see cref="Frame"/>, clear but for the lines.</returns>
    Image Outline(Image landmarks, MapSite site, IReadOnlyList<Location> places, Color color);

    /// <summary>Gets the part of the landmark sheet that shows a landmark.</summary>
    /// <param name="landmark">The landmark.</param>
    /// <returns>Its cell.</returns>
    Rect2I Cell(MapLandmark landmark);

    /// <summary>Gets the part of the map that the cells of an area's landmarks cover between them.</summary>
    /// <param name="site">The area.</param>
    /// <returns>The part of the map.</returns>
    Rect2I Frame(MapSite site);
}

/// <inheritdoc />
internal sealed class WorldMapPainter(IWorldGeography geography, IIsometricGrid grid, IMapNoise noise) : IWorldMapPainter
{
    private readonly Vector2I cell = new(128, 136);
    private readonly (int Bit, Vector2I Toward)[] neighbors =
    [
        (0, new(0, -1)), (1, new(1, 0)), (2, new(0, 1)), (3, new(-1, 0)),
        (4, new(1, -1)), (5, new(1, 1)), (6, new(-1, 1)), (7, new(-1, -1)),
    ];

    /// <inheritdoc />
    public Image Paint(MapArt art, IReadOnlyList<(Location From, Location To)> roads, IReadOnlyList<Location> places)
    {
        Image map = Lie(art.Ground);
        IReadOnlyDictionary<Vector2I, MapRoad> laid = geography.Lay(roads, places);
        foreach ((Vector2I at, MapRoad road) in laid)
        {
            int shape = neighbors.Where(next => laid.ContainsKey(at + next.Toward)).Sum(next => 1 << next.Bit);
            int row = ((int)road * 4) + (int)(noise.At(at.X, at.Y, 11) * 4);
            map.BlendRect(art.Roads, new Rect2I(shape * grid.Tile.X, row * grid.Tile.Y, grid.Tile.X, grid.Tile.Y), grid.ToMap(at) - (grid.Tile / 2));
        }

        IEnumerable<(int Base, Image Sheet, Rect2I Source, Vector2I Corner)> standing = geography.Scatter(laid)
            .Select(prop => (prop.Base, prop.Rock ? art.Rocks : art.Trees, prop.Source, prop.Corner))
            .Concat(geography.Sites.SelectMany(site => Standing(site, places)).Select(landmark => (landmark.Foot.Y, art.Landmarks, Cell(landmark), Corner(landmark))));
        foreach ((int _, Image sheet, Rect2I source, Vector2I corner) in standing.OrderBy(thing => thing.Base))
        {
            map.BlendRect(sheet, source, corner);
        }

        return map;
    }

    /// <inheritdoc />
    public Image Outline(Image landmarks, MapSite site, IReadOnlyList<Location> places, Color color)
    {
        Rect2I frame = Frame(site);
        Image art = Image.CreateEmpty(frame.Size.X, frame.Size.Y, false, Image.Format.Rgba8);
        foreach (MapLandmark landmark in Standing(site, places).OrderBy(landmark => landmark.Foot.Y))
        {
            art.BlendRect(landmarks, Cell(landmark), Corner(landmark) - frame.Position);
        }

        byte[] pixels = art.GetData();
        Image line = Image.CreateEmpty(frame.Size.X + 4, frame.Size.Y + 4, false, Image.Format.Rgba8);
        Vector2I[] sides = [new(1, 0), new(-1, 0), new(0, 1), new(0, -1)];
        Color edge = new(0.1f, 0.06f, 0.1f);
        bool Solid(Vector2I at) => at.X >= 0 && at.Y >= 0 && at.X < frame.Size.X && at.Y < frame.Size.Y && pixels[(((at.Y * frame.Size.X) + at.X) * 4) + 3] > 127;
        bool Lined(Vector2I at) => !Solid(at) && sides.Any(side => Solid(at + side));
        for (int y = -2; y < frame.Size.Y + 2; y++)
        {
            for (int x = -2; x < frame.Size.X + 2; x++)
            {
                Vector2I at = new(x, y);
                if (Lined(at))
                {
                    line.SetPixelv(at + (Vector2I.One * 2), color);
                }
                else if (!Solid(at) && sides.Any(side => Lined(at + side)))
                {
                    line.SetPixelv(at + (Vector2I.One * 2), edge);
                }
            }
        }

        return line;
    }

    /// <inheritdoc />
    public Rect2I Cell(MapLandmark landmark)
        => new(landmark.Cell * cell.X, 0, cell.X, cell.Y);

    /// <inheritdoc />
    public Rect2I Frame(MapSite site)
        => site.Landmarks.Select(landmark => new Rect2I(Corner(landmark), cell)).Aggregate((frame, next) => frame.Merge(next));

    // An area stands once any of it has been visited, and a zone's own picture once the zone has.
    private IEnumerable<MapLandmark> Standing(MapSite site, IReadOnlyList<Location> places)
        => places.Any(place => geography.SiteOf(place).Place == site.Place)
            ? [new MapLandmark(site.Cell, site.Foot, site.Bounds), .. site.Zones.Where(zone => zone.Landmark is not null && places.Contains(zone.Place)).Select(zone => zone.Landmark!.Value)]
            : [];

    // Where the top left of a landmark's cell goes, the middle of its bottom edge being on the landmark's foot.
    private Vector2I Corner(MapLandmark landmark)
        => landmark.Foot - new Vector2I(cell.X / 2, cell.Y);

    // Whole tiles of one ground would meet in straight diamond edges, so beside a change the ground is looked up at a
    // point nudged by noise, while the tile's own pixels are taken from where they are so that texture carries on.
    // Water is asked about pixel by pixel, nudged a little for a ragged bank.
    private Image Lie(Image tiles)
    {
        byte[] art = tiles.GetData();
        int artWidth = tiles.GetWidth();
        Vector2I size = geography.Size;
        byte[] data = new byte[size.X * size.Y * 4];
        Dictionary<Vector2I, MapGround> grounds = [];
        Dictionary<Vector2I, bool> edges = [];
        for (int y = 0; y < size.Y; y++)
        {
            for (int x = 0; x < size.X; x++)
            {
                Vector2 point = new(x + 0.5f, y + 0.5f);
                Vector2I own = grid.ToCell(point);
                Vector2 at = grid.ToGrid(point);
                Vector2 ragged = point + (new Vector2(Warp(at, 41), Warp(at, 57)) * 8);
                MapGround ground = geography.Water(ragged) ?? Ground(Edge(own) ? grid.ToCell(point + (new Vector2(Warp(at, 17), Warp(at, 91)) * grid.Tile.Y)) : own);

                Vector2I local = (new Vector2I(x, y) - grid.ToMap(own) + (grid.Tile / 2)).Clamp(Vector2I.Zero, grid.Tile - Vector2I.One);

                // The marked looks, the second six, are the rarer ones.
                float pick = noise.At(own.X, own.Y, 23);
                int variant = (pick < 0.25f ? 6 : 0) + (int)(noise.At(own.X, own.Y, 29) * 6);
                int from = ((((variant * grid.Tile.Y) + local.Y) * artWidth) + ((int)ground * grid.Tile.X) + local.X) * 4;
                art.AsSpan(from, 4).CopyTo(data.AsSpan(((y * size.X) + x) * 4, 4));
            }
        }

        return Image.CreateFromData(size.X, size.Y, false, Image.Format.Rgba8, data);

        MapGround Ground(Vector2I at)
        {
            if (!grounds.TryGetValue(at, out MapGround found))
            {
                grounds[at] = found = geography.Land(at);
            }

            return found;
        }

        bool Edge(Vector2I at)
        {
            if (!edges.TryGetValue(at, out bool edge))
            {
                edges[at] = edge = neighbors.Any(next => Ground(at + next.Toward) != Ground(at));
            }

            return edge;
        }

        float Warp(Vector2 at, int salt) => ((noise.Smooth(at, 0.5f, salt) - 0.5f) * 0.6f) + ((noise.Smooth(at, 0.22f, salt + 1) - 0.5f) * 0.3f);
    }
}
