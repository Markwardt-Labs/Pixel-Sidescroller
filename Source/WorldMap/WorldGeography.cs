namespace Markwardt.PixelSidescroller;

/// <summary>The lie of the world map: where each area stands, what the land is, and where roads and trees go.</summary>
internal interface IWorldGeography
{
    /// <summary>Gets the size of the map, in art pixels.</summary>
    Vector2I Size { get; }

    /// <summary>Gets how much of the map is on screen at once.</summary>
    Vector2I Window { get; }

    /// <summary>Gets the major areas, from west to east.</summary>
    IReadOnlyList<MapSite> Sites { get; }

    /// <summary>Gets the area a place is in: its own, or that of which it is a zone.</summary>
    /// <param name="place">The place.</param>
    /// <returns>The area.</returns>
    MapSite SiteOf(Location place);

    /// <summary>Gets where on the map the screen's corner goes to show an area, between the strips over the map.</summary>
    /// <param name="site">The area.</param>
    /// <returns>The corner, which keeps the screen on the map.</returns>
    Vector2I Look(MapSite site);

    /// <summary>Where the corner of the screen goes to look at a spot.</summary>
    /// <param name="spot">A point of the map.</param>
    /// <returns>The corner, keeping the screen on the map.</returns>
    Vector2I Look(Vector2I spot);

    /// <summary>The point half way along the road between two areas.</summary>
    /// <param name="road">The two areas, either way round.</param>
    /// <returns>The point.</returns>
    Vector2I Midway((Location From, Location To) road);

    /// <summary>Gets the pairs of areas a road joins, given how the places join.</summary>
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

    /// <summary>
    /// Gets the cells roads run over, each next to the one before: the roads between areas, and the path within each
    /// area to every zone that stands apart and has been visited.
    /// </summary>
    /// <param name="roads">The pairs of areas to join.</param>
    /// <param name="places">The places visited.</param>
    /// <returns>The cells and the kind of road on each.</returns>
    IReadOnlyDictionary<Vector2I, MapRoad> Lay(IReadOnlyList<(Location From, Location To)> roads, IReadOnlyList<Location> places);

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

    // The points each road bends through, so that it keeps clear of the landmarks it is not going to. A road to a zone
    // is the path to it within its area.
    private readonly Dictionary<(Location, Location), Vector2I[]> routes = new()
    {
        [(Location.Village, Location.Frostfell)] = [new(602, 342), new(520, 370), new(430, 332), new(340, 300), new(262, 296), new(184, 244)],
        [(Location.Village, Location.Wilds)] = [new(602, 342), new(672, 326), new(780, 338), new(856, 350), new(930, 336), new(998, 340), new(1058, 322)],
        [(Location.Village, Location.Mirefen)] = [new(602, 342), new(568, 424), new(474, 448), new(438, 528), new(368, 556), new(302, 594)],
        [(Location.Village, Location.Cave)] = [new(602, 342), new(612, 404), new(720, 402)],
        [(Location.Village, Location.Spire)] = [new(602, 342), new(662, 298), new(712, 288)],
        [(Location.Wilds, Location.Barrow)] = [new(1058, 322), new(1096, 384), new(1134, 430), new(1194, 434)],
        [(Location.Wilds, Location.Ashlands)] = [new(1058, 322), new(1030, 420), new(1070, 520), new(1156, 584), new(1238, 646)],
        [(Location.Wilds, Location.Icefall)] = [new(1058, 322), new(1130, 290), new(1230, 262), new(1340, 234), new(1440, 212)],
        [(Location.Mirefen, Location.Coast)] = [new(302, 594), new(380, 690), new(520, 742), new(650, 766), new(720, 768)],
        [(Location.Ashlands, Location.Glasslands)] = [new(1238, 646), new(1340, 622), new(1450, 600), new(1540, 574), new(1598, 562)],
    };

    private readonly (Vector2 Middle, Vector2 Reach)[] pools =
    [
        (new(372, 636), new(32, 14)), (new(176, 560), new(30, 13)), (new(206, 656), new(44, 16)), (new(330, 682), new(28, 10)),
        (new(452, 118), new(58, 22)), (new(1004, 606), new(86, 32)), (new(1062, 628), new(48, 22)),
    ];

    // Snowy peaks and bare rocks set where they frame the map and part its areas, by the middle of their foot.
    private readonly (int Column, int Row, Vector2I Foot)[] crags =
    [
        (1, 2, new(30, 152)), (1, 0, new(52, 330)), (1, 1, new(300, 124)), (1, 2, new(364, 100)), (1, 0, new(346, 180)),
        (1, 1, new(56, 78)),
        (0, 0, new(742, 112)), (0, 2, new(804, 96)), (0, 1, new(920, 118)), (1, 1, new(1300, 90)),
        (0, 1, new(520, 636)), (0, 0, new(584, 662)), (0, 2, new(712, 574)), (0, 2, new(1232, 548)), (0, 0, new(1120, 686)),
        (0, 1, new(480, 850)), (0, 2, new(920, 840)), (0, 0, new(1180, 860)), (0, 1, new(1480, 830)), (0, 2, new(1650, 700)), (0, 0, new(1660, 300)), (0, 1, new(1380, 420)),
    ];

    /// <inheritdoc />
    public Vector2I Size { get; } = new(1700, 900);

    /// <inheritdoc />
    public Vector2I Window { get; } = new(640, 360);

    /// <inheritdoc />
    public IReadOnlyList<MapSite> Sites { get; } =
    [
        new MapSite { Place = Location.Frostfell, Name = "Frostfell", Cell = 4, Foot = new(180, 250), Bounds = new(118, 118, 124, 129) },
        new MapSite { Place = Location.Mirefen, Name = "Mirefen", Cell = 5, Foot = new(300, 600), Bounds = new(246, 524, 110, 74) },
        new MapSite
        {
            Place = Location.Village, Name = "Village", Cell = 0, Foot = new(600, 350), Bounds = new(542, 228, 119, 117),
            Zones =
            [
                new MapZone { Place = Location.Cottage, Name = "Cottage" },
                new MapZone { Place = Location.Tavern, Name = "Tavern" },
                new MapZone { Place = Location.Garrison, Name = "Garrison" },
                new MapZone { Place = Location.Exchange, Name = "Exchange" },
                new MapZone { Place = Location.Pit, Name = "Pit" },
                new MapZone { Place = Location.Cave, Name = "Cave", Landmark = new MapLandmark(1, new(722, 408), new(686, 346, 75, 61)) },
                new MapZone { Place = Location.Workings, Name = "Old Workings" },
                new MapZone { Place = Location.Spire, Name = "Windspire", Landmark = new MapLandmark(6, new(712, 292), new(700, 215, 24, 75)) },
                new MapZone { Place = Location.Belfry, Name = "Belfry" },
            ],
        },
        new MapSite { Place = Location.Coast, Name = "The Drowned Coast", Cell = 9, Foot = new(720, 770), Bounds = new(689, 678, 89, 92), Zones = [new MapZone { Place = Location.Lighthouse, Name = "Lighthouse" }] },
        new MapSite
        {
            Place = Location.Wilds, Name = "The Wilds", Cell = 2, Foot = new(1060, 330), Bounds = new(1000, 202, 119, 125),
            Zones =
            [
                new MapZone { Place = Location.Barrow, Name = "The Barrow", Landmark = new MapLandmark(3, new(1196, 440), new(1139, 343, 114, 96)) },
                new MapZone { Place = Location.Orrery, Name = "Orrery" },
            ],
        },
        new MapSite
        {
            Place = Location.Ashlands, Name = "The Ashlands", Cell = 7, Foot = new(1240, 648), Bounds = new(1189, 566, 103, 82),
            Zones = [new MapZone { Place = Location.Kiln, Name = "Kiln" }],
        },
        new MapSite { Place = Location.Icefall, Name = "The Icefall", Cell = 8, Foot = new(1440, 210), Bounds = new(1399, 78, 86, 128), Zones = [new MapZone { Place = Location.Longhouse, Name = "Longhouse" }] },
        new MapSite { Place = Location.Glasslands, Name = "The Glasslands", Cell = 10, Foot = new(1600, 560), Bounds = new(1549, 478, 103, 82), Zones = [new MapZone { Place = Location.Glassworks, Name = "Glassworks" }] },
    ];

    /// <inheritdoc />
    public MapSite SiteOf(Location place)
        => Sites.First(site => site.Place == place || site.Zones.Any(zone => zone.Place == place));

    /// <inheritdoc />
    public Vector2I Look(MapSite site)
        => Look(site.Reach.GetCenter());

    /// <inheritdoc />
    public Vector2I Look(Vector2I spot)
    {
        // The strips leave the middle of the screen, a little below its centre, in sight.
        Vector2I corner = spot - new Vector2I(Window.X / 2, (Window.Y / 2) + 10);
        return corner.Clamp(Vector2I.Zero, Size - Window);
    }

    /// <inheritdoc />
    public Vector2I Midway((Location From, Location To) road)
    {
        (Location from, Location to) = road.From < road.To ? road : (road.To, road.From);
        Vector2I[] bends = routes.TryGetValue((from, to), out Vector2I[]? known) ? known : [SiteOf(from).Foot, SiteOf(to).Foot];
        float left = Enumerable.Range(1, bends.Length - 1).Sum(i => ((Vector2)(bends[i] - bends[i - 1])).Length()) / 2;
        for (int i = 1; i < bends.Length; i++)
        {
            float leg = ((Vector2)(bends[i] - bends[i - 1])).Length();
            if (left <= leg)
            {
                return (Vector2I)((Vector2)bends[i - 1]).Lerp(bends[i], leg > 0 ? left / leg : 0).Round();
            }

            left -= leg;
        }

        return bends[^1];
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

        if (new Vector2(point.X - 1242, (point.Y - 606) * 1.3f).Length() + (wander * 70) < 144
            || new Vector2(point.X - 1600, (point.Y - 540) * 1.3f).Length() + (wander * 60) < 120)
        {
            return MapGround.Ash;
        }

        if (new Vector2(point.X - 276, (point.Y - 604) * 1.5f).Length() + (wander * 90) < 230
            || new Vector2(point.X - 720, (point.Y - 770) * 1.5f).Length() + (wander * 60) < 120)
        {
            return MapGround.Mire;
        }

        if (new Vector2(point.X - 1196, (point.Y - 408) * 1.5f).Length() + (wander * 50) < 96)
        {
            return MapGround.Rock;
        }

        // The tower stands on a knuckle of bare rock.
        if (new Vector2(point.X - 712, (point.Y - 290) * 1.7f).Length() + (wander * 24) < 36)
        {
            return MapGround.Rock;
        }

        if (new Vector2(point.X - 1060, (point.Y - 300) * 1.4f).Length() + (wander * 70) < 116
            || new Vector2(point.X - 600, (point.Y - 324) * 1.6f).Length() + (wander * 36) < 78)
        {
            return MapGround.Dirt;
        }

        return noise.Smooth(point, 76, 7) > 0.56f ? MapGround.Forest : MapGround.Grass;
    }

    /// <inheritdoc />
    public MapGround? Water(Vector2 point)
    {
        // The river runs from north to south between the village and the Wilds, with the cave on the village's bank.
        float river = Math.Abs(point.X - (846 + (22 * MathF.Sin(point.Y / 86)) + (6 * MathF.Sin(point.Y / 31))));

        // Standing water lies about with no sand to its banks.
        bool pooled = pools.Any(pool => ((point - pool.Middle) / pool.Reach).LengthSquared() < 1);
        if (river < 10)
        {
            return MapGround.DeepWater;
        }

        if (river < 20 || pooled)
        {
            return MapGround.ShallowWater;
        }

        return river < 28 && !Snowy(point) ? MapGround.Sand : null;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<Vector2I, MapRoad> Lay(IReadOnlyList<(Location From, Location To)> roads, IReadOnlyList<Location> places)
    {
        Dictionary<Vector2I, MapRoad> laid = [];
        Vector2I village = SiteOf(Location.Village).Foot;
        IEnumerable<(Location From, Location To)> paths = Sites.SelectMany(site => site.Zones.Where(zone => zone.Landmark is not null && places.Contains(zone.Place)).Select(zone => (site.Place, zone.Place)));
        foreach ((Location from, Location to) in roads.Concat(paths))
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
                MapGround.Ash => (snags, 0.12f),
                _ => (woods, 0f),
            };
            if (noise.At(cell.X, cell.Y, 3) >= share || Beside(cell))
            {
                continue;
            }

            // Nudged off the middle of the cell, so that the grid does not show.
            Vector2I foot = grid.ToMap(cell) + new Vector2I((int)(noise.At(cell.X, cell.Y, 4) * 11) - 5, (int)(noise.At(cell.X, cell.Y, 5) * 5));
            Rect2I covers = new(foot.X - 13, foot.Y - 46, 26, 48);
            if (Wet(foot) || Sites.Any(site => covers.Intersects(site.Plate) || site.Landmarks.Any(landmark => covers.Intersects(landmark.Bounds.Grow(2)))))
            {
                continue;
            }

            int kind = kinds[(int)(noise.At(cell.X, cell.Y, 6) * kinds.Length)];
            props.Add(new MapProp(false, new Rect2I(kind * treeSize.X, 0, treeSize.X, treeSize.Y), foot - new Vector2I(treeSize.X / 2, treeSize.Y)));
        }

        return props;

        bool Beside(Vector2I cell)
            => Enumerable.Range(-1, 3).Any(x => Enumerable.Range(-1, 3).Any(y => roads.ContainsKey(cell + new Vector2I(x, y))));

        // Banks are ragged, so a trunk keeps a little back from the water's edge.
        bool Wet(Vector2I foot)
            => new Vector2I[] { new(0, 0), new(-6, 0), new(6, 0), new(0, -5), new(0, 4) }
                .Any(aside => Water(foot + aside) is MapGround.DeepWater or MapGround.ShallowWater);
    }

    private bool Snowy(Vector2 point)
    {
        float wander = noise.Smooth(point, 36, 1) - 0.5f;

        // The snow gives out southward, well short of the fen.
        return (point.X < 396 - ((point.Y - 200) * 0.2f) + (wander * 90) && point.Y < 344 + (wander * 44))
            || new Vector2(point.X - 1440, (point.Y - 200) * 1.4f).Length() + (wander * 60) < 130;
    }
}
