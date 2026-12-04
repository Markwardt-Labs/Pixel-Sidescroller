namespace Markwardt.PixelSidescroller;

/// <summary>The lie of the world map: where each place stands, what the land is, and where roads and trees go.</summary>
internal interface IWorldGeography
{
    /// <summary>Gets the size of the map, in art pixels.</summary>
    Vector2I Size { get; }

    /// <summary>Gets the places with a landmark, from west to east.</summary>
    IReadOnlyList<MapSite> Sites { get; }

    /// <summary>Gets the landmark a place is shown by; one that is part of the village shares the village's.</summary>
    /// <param name="place">The place.</param>
    /// <returns>The landmark's site.</returns>
    MapSite SiteOf(Location place);

    /// <summary>Gets the pairs of landmarks a road joins, given how the places join.</summary>
    /// <param name="ways">Which place each doorway leads from and to.</param>
    /// <returns>Each joined pair once, the earlier place first.</returns>
    IReadOnlyList<(Location From, Location To)> Roads(IEnumerable<(Location From, Location To)> ways);

    /// <summary>Gets what lies in a cell of the grid, water and its banks taking it where they cross its middle.</summary>
    /// <param name="cell">The cell of the grid.</param>
    /// <returns>The ground.</returns>
    MapGround Ground(Vector2I cell);

    /// <summary>Gets what the land of a cell is, leaving water aside.</summary>
    /// <param name="cell">The cell of the grid.</param>
    /// <returns>The ground.</returns>
    MapGround Land(Vector2I cell);

    /// <summary>
    /// Gets the water or bank at a point. Rivers and pools are not laid out in cells, which would make one running
    /// down the map climb it in steps.
    /// </summary>
    /// <param name="point">The point of the map.</param>
    /// <returns>The water or sand there, or null on dry land.</returns>
    MapGround? Water(Vector2 point);

    /// <summary>Gets the cells roads run over, each next to the one before.</summary>
    /// <param name="roads">The pairs of places to join.</param>
    /// <returns>The cells and the kind of road on each.</returns>
    IReadOnlyDictionary<Vector2I, MapRoad> Lay(IReadOnlyList<(Location From, Location To)> roads);

    /// <summary>Gets the trees and rocks, which keep clear of roads, landmarks and names.</summary>
    /// <param name="roads">The cells roads run over.</param>
    /// <returns>What stands about.</returns>
    IReadOnlyList<MapProp> Scatter(IReadOnlyDictionary<Vector2I, MapRoad> roads);
}

/// <inheritdoc />
internal sealed class WorldGeography(IIsometricGrid grid, IMapNoise noise) : IWorldGeography
{
    private readonly float streets = 46;
    private readonly Vector2I treeSize = new(32, 56);
    private readonly Vector2I rockSize = new(96, 64);
    private readonly int[] broadleaves = [2, 3, 4, 5];
    private readonly int[] woods = [0, 1, 3, 6, 18];
    private readonly int[] firs = [8, 9];
    private readonly int[] snags = [7, 14];

    // The points each road bends through, so that it keeps clear of the landmarks it is not going to.
    private readonly Dictionary<(Location, Location), Vector2I[]> routes = new()
    {
        [(Location.Village, Location.Frostfell)] = [new(264, 192), new(205, 222), new(150, 216), new(104, 192)],
        [(Location.Village, Location.Wilds)] = [new(264, 192), new(350, 222), new(412, 214), new(455, 196), new(500, 184)],
        [(Location.Village, Location.Cave)] = [new(264, 192), new(270, 250), new(348, 274)],
        [(Location.Wilds, Location.Barrow)] = [new(500, 184), new(490, 240), new(544, 290)],
        [(Location.Village, Location.Mirefen)] = [new(264, 192), new(244, 244), new(196, 262), new(150, 300)],
        [(Location.Village, Location.Spire)] = [new(264, 192), new(340, 180), new(374, 148)],
    };

    private readonly (Vector2 Middle, Vector2 Reach)[] pools =
    [
        (new(214, 304), new(28, 13)), (new(88, 262), new(24, 10)), (new(72, 322), new(34, 13)),
    ];

    // Snowy peaks and bare rocks set where they frame the map, by the middle of their foot.
    private readonly (int Column, int Row, Vector2I Foot)[] crags =
    [
        (1, 2, new(18, 112)),
        (0, 0, new(622, 236)), (0, 2, new(454, 316)), (0, 1, new(626, 112)),
    ];

    /// <inheritdoc />
    public Vector2I Size { get; } = new(640, 360);

    /// <inheritdoc />
    public IReadOnlyList<MapSite> Sites { get; } =
    [
        new MapSite { Place = Location.Frostfell, Name = "Frostfell", Cell = 4, Foot = new(100, 204), Bounds = new(38, 72, 124, 129) },
        new MapSite { Place = Location.Mirefen, Name = "Mirefen", Cell = 5, Foot = new(150, 300), Bounds = new(96, 224, 110, 74) },
        new MapSite { Place = Location.Village, Name = "Village", Cell = 0, Foot = new(262, 200), Bounds = new(204, 78, 119, 117) },
        new MapSite { Place = Location.Cave, Name = "Cave", Cell = 1, Foot = new(350, 285), Bounds = new(314, 223, 75, 61) },
        new MapSite { Place = Location.Spire, Name = "Windspire", Cell = 6, Foot = new(374, 148), Bounds = new(362, 71, 24, 75) },
        new MapSite { Place = Location.Wilds, Name = "The Wilds", Cell = 2, Foot = new(500, 192), Bounds = new(440, 64, 119, 125) },
        new MapSite { Place = Location.Barrow, Name = "The Barrow", Cell = 3, Foot = new(548, 300), Bounds = new(491, 203, 114, 96) },
    ];

    /// <inheritdoc />
    public MapSite SiteOf(Location place)
    {
        Location shown = place is Location.Cottage or Location.Tavern or Location.Pit ? Location.Village : place;
        return Sites.First(site => site.Place == shown);
    }

    /// <inheritdoc />
    public IReadOnlyList<(Location From, Location To)> Roads(IEnumerable<(Location From, Location To)> ways)
        =>
        [
            .. ways
                .Select(way => (From: SiteOf(way.From).Place, To: SiteOf(way.To).Place))
                .Where(way => way.From != way.To)
                .Select(way => way.From < way.To ? way : (From: way.To, To: way.From))
                .Distinct(),
        ];

    /// <inheritdoc />
    public MapGround Ground(Vector2I cell)
        => Water(grid.ToMap(cell)) ?? Land(cell);

    /// <inheritdoc />
    public MapGround Land(Vector2I cell)
    {
        Vector2 point = grid.ToMap(cell);
        float wander = noise.Smooth(point, 36, 1) - 0.5f;
        if (Snowy(point))
        {
            return MapGround.Snow;
        }

        if (new Vector2(point.X - 132, (point.Y - 288) * 1.6f).Length() + (wander * 60) < 136)
        {
            return MapGround.Mire;
        }

        if (new Vector2(point.X - 548, (point.Y - 266) * 1.5f).Length() + (wander * 50) < 76)
        {
            return MapGround.Rock;
        }

        // The tower stands on a knuckle of bare rock.
        if (new Vector2(point.X - 374, (point.Y - 146) * 1.7f).Length() + (wander * 24) < 36)
        {
            return MapGround.Rock;
        }

        if (new Vector2(point.X - 500, (point.Y - 160) * 1.4f).Length() + (wander * 50) < 72
            || new Vector2(point.X - 262, (point.Y - 174) * 1.6f).Length() + (wander * 30) < 60)
        {
            return MapGround.Dirt;
        }

        return noise.Smooth(point, 52, 7) > 0.58f ? MapGround.Forest : MapGround.Grass;
    }

    /// <inheritdoc />
    public MapGround? Water(Vector2 point)
    {
        // The river runs from north to south between the village and the Wilds, with the cave under its bank.
        float river = Math.Abs(point.X - (416 + (9 * MathF.Sin(point.Y / 43)) + (3 * MathF.Sin(point.Y / 17))));

        // Standing water lies about the fen, with no sand to its banks.
        bool pooled = pools.Any(pool => ((point - pool.Middle) / pool.Reach).LengthSquared() < 1);
        if (river < 8)
        {
            return MapGround.DeepWater;
        }

        if (river < 17 || pooled)
        {
            return MapGround.ShallowWater;
        }

        return river < 24 && !Snowy(point) ? MapGround.Sand : null;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<Vector2I, MapRoad> Lay(IReadOnlyList<(Location From, Location To)> roads)
    {
        Dictionary<Vector2I, MapRoad> laid = [];
        Vector2I village = SiteOf(Location.Village).Foot;
        foreach ((Location from, Location to) in roads)
        {
            Vector2I[] bends = routes.TryGetValue((from, to), out Vector2I[]? known) ? known : [SiteOf(from).Foot, SiteOf(to).Foot];
            Vector2I at = grid.ToCell(bends[0]);
            Pave(at);
            foreach (Vector2I bend in bends.Skip(1))
            {
                Vector2I goal = grid.ToCell(bend);

                // The longer way first, then the shorter, so that a leg has one corner rather than a staircase.
                bool columns = Math.Abs(goal.X - at.X) >= Math.Abs(goal.Y - at.Y);
                for (int leg = 0; leg < 2; leg++, columns = !columns)
                {
                    while (columns ? at.X != goal.X : at.Y != goal.Y)
                    {
                        at += columns ? new Vector2I(Math.Sign(goal.X - at.X), 0) : new Vector2I(0, Math.Sign(goal.Y - at.Y));
                        Pave(at);
                    }
                }
            }
        }

        return laid;

        void Pave(Vector2I cell)
        {
            MapGround under = Ground(cell);
            laid[cell] = under is MapGround.DeepWater or MapGround.ShallowWater || ((Vector2)(grid.ToMap(cell) - village)).Length() < streets
                ? MapRoad.Cobbles
                : under == MapGround.Snow ? MapRoad.SnowTrack : MapRoad.Track;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<MapProp> Scatter(IReadOnlyDictionary<Vector2I, MapRoad> roads)
    {
        List<MapProp> props =
        [
            .. crags.Select(crag => new MapProp(true, new Rect2I(crag.Column * rockSize.X, crag.Row * rockSize.Y, rockSize.X, rockSize.Y), crag.Foot - new Vector2I(rockSize.X / 2, rockSize.Y - 3))),
        ];
        foreach (Vector2I cell in grid.Covering(Size))
        {
            MapGround ground = Ground(cell);
            (int[] kinds, float share) = ground switch
            {
                MapGround.Forest => (woods, 0.6f),
                MapGround.Grass => (broadleaves, 0.06f),
                MapGround.Snow => (firs, 0.2f),
                MapGround.Dirt or MapGround.Rock => (snags, 0.09f),
                MapGround.Mire => (snags, 0.17f),
                _ => (woods, 0f),
            };
            if (noise.At(cell.X, cell.Y, 3) >= share || Beside(cell))
            {
                continue;
            }

            // Nudged off the middle of the cell, so that the grid does not show.
            Vector2I foot = grid.ToMap(cell) + new Vector2I((int)(noise.At(cell.X, cell.Y, 4) * 11) - 5, (int)(noise.At(cell.X, cell.Y, 5) * 5));
            Rect2I covers = new(foot.X - 13, foot.Y - 46, 26, 48);
            if (Sites.Any(site => covers.Intersects(site.Bounds.Grow(2)) || covers.Intersects(site.Plate)))
            {
                continue;
            }

            int kind = kinds[(int)(noise.At(cell.X, cell.Y, 6) * kinds.Length)];
            props.Add(new MapProp(false, new Rect2I(kind * treeSize.X, 0, treeSize.X, treeSize.Y), foot - new Vector2I(treeSize.X / 2, treeSize.Y)));
        }

        return props;

        bool Beside(Vector2I cell)
            => Enumerable.Range(-1, 3).Any(x => Enumerable.Range(-1, 3).Any(y => roads.ContainsKey(cell + new Vector2I(x, y))));
    }

    private bool Snowy(Vector2 point)
    {
        float wander = noise.Smooth(point, 36, 1) - 0.5f;

        // The snow gives out southward, where the fen begins.
        return point.X < 190 - ((point.Y - 180) * 0.12f) + (wander * 60) && point.Y < 236 + (wander * 28);
    }
}
