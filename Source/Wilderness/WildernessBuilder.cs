namespace Markwardt.PixelSidescroller;

/// <summary>Generates the wilderness between two areas out of what grows, lies and prowls in each of them.</summary>
internal interface IWildernessBuilder
{
    /// <summary>
    /// Builds a road's wilderness. The same road in the same world always comes out the same, so that those sharing a
    /// game stand on the same ground.
    /// </summary>
    /// <param name="road">The road.</param>
    /// <param name="west">A level of the western area, not itself being played, which is only read.</param>
    /// <param name="east">The same of the eastern area.</param>
    /// <param name="world">What tells one world from another.</param>
    /// <returns>The wilderness, with a door named West and one named East back into the two areas.</returns>
    Level Build(Road road, Level west, Level east, string world);
}

/// <inheritdoc />
internal sealed class WildernessBuilder(IWildernessPlanner planner, IBlendedTiles tiles) : IWildernessBuilder
{
    private readonly int tile = 32;
    private readonly int groundRow = 11;
    private readonly int bottomRow = 12;
    private readonly int steps = 6;
    private readonly int speckings = 4;
    private readonly float doorInset = 72;
    private readonly float shrineClearing = 48;

    // How far a foe is kept from either end, so that nobody arrives into one.
    private readonly int quiet = 12;

    // What of an area's scenery and clutter belongs out in the country, by the name of its picture: no houses or fences.
    private readonly HashSet<string> wild =
    [
        "Oak", "Birch", "AutumnTree", "Pine", "DeadTree", "SnowPine", "SnowDeadTree", "FenDeadTree", "Pillar", "Arch", "Tent",
        "Gravestone", "Bones", "Banner", "Crate", "Barrel", "Rock", "RockPile", "SnowRock", "SnowRockPile", "FenRock",
        "FenRockPile", "Flowers", "Bush", "SmallBush", "SnowBush", "FenBush", "GrassTuft", "Reeds", "Glowcap", "TallGrass",
        "SnowGrass", "FenGrass", "AshDeadTree", "AshRock", "AshRockPile", "AshGrass",
    ];

    // Whatever could not come running out at someone: the rooted, the disguised, the hanging and the flying.
    private readonly HashSet<EnemyKind> rooted = [EnemyKind.Mimic, EnemyKind.Drowned, EnemyKind.Briar, EnemyKind.Spider, EnemyKind.Wisp, EnemyKind.Bat];

    /// <inheritdoc />
    public Level Build(Road road, Level west, Level east, string world)
    {
        Random random = new(Seed($"{world}/{road.Way}"));
        WildernessPlan plan = planner.Plan(random);
        int columns = plan.Heights.Count;
        Transition transition = new()
        {
            Length = columns * tile,
            WestCold = west.Cold,
            EastCold = east.Cold,
            WestMarsh = west.Marsh,
            EastMarsh = east.Marsh,
            WestAsh = west.Ash,
            EastAsh = east.Ash,
            WestTint = west.Tint?.Color ?? Colors.White,
            EastTint = east.Tint?.Color ?? Colors.White,
        };
        Level level = new()
        {
            Name = road.Way.ToString(),
            Size = new Vector2I(columns * tile, west.Size.Y),
            Outdoors = true,
            Hostile = true,
            Transition = transition,
        };
        WildernessCountry near = Survey(west);
        WildernessCountry far = Survey(east);
        WildernessCountry Country(int column) => random.NextSingle() < transition.Share(Middle(column)) ? far : near;

        level.AddChild(new CanvasModulate { Name = "Dusk", Color = transition.WestTint });
        Node2D scenery = Group(level, "Scenery");
        Ground(level, plan, transition, west, east);
        Node2D ice = Group(level, "Ice");
        Node2D bog = Group(level, "Bog");
        Node2D decor = Group(level, "Decor");
        Node2D gas = Group(level, "Gas");
        Node2D hearths = Group(level, "Hearths");
        Node2D chests = Group(level, "Chests");
        Node2D urns = Group(level, "Urns");
        Node2D kegs = Group(level, "Kegs");
        Node2D gather = Group(level, "Gather");
        Node2D enemies = Group(level, "Enemies");
        Node2D flames = Group(level, "Flames");
        Node2D shrines = Group(level, "Shrines");
        Node2D cover = Group(level, "Cover");

        foreach ((int column, Sprite2D thing, WildernessCountry from) in Spread(random, plan, Country, country => country.Scenery, 3, 5, 3, Reach))
        {
            // Each keeps the light of the country it comes from.
            Sprite2D copy = Place(scenery, thing, column, plan, 1);
            copy.Modulate = from.Level.GetNodeOrNull<Node2D>("Scenery")?.Modulate ?? Colors.White;
        }

        foreach ((int column, Sprite2D thing, WildernessCountry _) in Spread(random, plan, Country, country => country.Decor, 2, 4, 3, _ => 1))
        {
            Place(decor, thing, column, plan, 1);
        }

        Signposts(decor, plan, near, far);
        if (transition.WestCold || transition.EastCold)
        {
            Hearth(decor, hearths, plan, transition.WestCold ? near : far, (int)(columns * (transition.WestCold ? 0.35f : 0.65f)));
        }

        HashSet<int> mired = [];
        Sheets(ice, random, plan, Country, country => country.Ice, (patch, width) => patch.Width = width);
        mired.UnionWith(Sheets(bog, random, plan, Country, country => country.Bog, (patch, width) => patch.Width = width));

        foreach ((int column, GasVent vent, WildernessCountry _) in Spread(random, plan, Country, country => country.Vents, 9, 14, quiet, _ => 1))
        {
            GasVent copy = Place(gas, vent, column, plan, 0);
            copy.Delay = random.Next(6) * 0.5;
        }

        if (plan.Ledges.MinBy(ledge => Math.Abs(ledge.Column - (columns / 2))) is WildernessLedge ledge
            && near.Level.Chests.Concat(far.Level.Chests).FirstOrDefault() is TreasureChest chest)
        {
            TreasureChest cache = Copy(chests, chest);
            cache.Position = new Vector2((ledge.Column * tile) + (ledge.Width * tile / 2f), (ledge.Row * tile) + 3);
            cache.Id = $"road-{road.Way}";
            cache.Coins = 30;
            cache.Item = "healing";
            cache.Amount = 2;
        }

        foreach ((int column, Urn urn, WildernessCountry _) in Spread(random, plan, Country, country => country.Urns, 18, 28, 8, _ => 1))
        {
            Place(urns, urn, column, plan, 0);
        }

        foreach ((int column, Keg keg, WildernessCountry _) in Spread(random, plan, Country, country => country.Kegs, 22, 34, quiet, _ => 1))
        {
            Place(kegs, keg, column, plan, 1);
        }

        foreach ((int column, Gatherable plant, WildernessCountry _) in Spread(random, plan, Country, country => country.Plants, 9, 14, 7, _ => 1))
        {
            Place(gather, plant, column, plan, 0);
        }

        foreach ((int column, Enemy foe, WildernessCountry _) in Spread(random, plan, Country, country => country.Foes, 5, 8, quiet, _ => 1))
        {
            Enemy copy = Place(enemies, foe, column, plan, 0);
            copy.PatrolRange = Math.Min(foe.PatrolRange, 48);
            copy.Dormant = false;
            copy.WardedWestOf = 0;
            copy.WardedEastOf = 0;
        }

        foreach ((int column, FlameVent vent, WildernessCountry _) in Spread(random, plan, Country, country => country.Flames, 10, 16, quiet, _ => 1))
        {
            FlameVent copy = Place(flames, vent, column, plan, 0);
            copy.Delay = random.Next(8) * 0.5;
        }

        Ambush(enemies, random, plan, Country);

        foreach ((int column, Sprite2D thing, WildernessCountry _) in Spread(random, plan, Country, country => country.Cover, 7, 12, 8, _ => 1))
        {
            Place(cover, thing, column, plan, 1);
        }

        Wayside(shrines, cover, road, plan);
        Water(level, plan, near, far, Country);
        Edges(level, road, plan, mired);
        return level;
    }

    // The same on every machine and every run, which a string's own hash code is not.
    private int Seed(string text)
        => unchecked((int)text.Aggregate(2166136261u, (hash, letter) => (hash ^ letter) * 16777619u));

    private float Middle(int column) => (column * tile) + (tile / 2f);

    private float Feet(WildernessPlan plan, int column) => ((groundRow - plan.Heights[column]!.Value) * tile) + 6;

    private Node2D Group(Node parent, string name)
    {
        Node2D group = new() { Name = name };
        parent.AddChild(group);
        return group;
    }

    private T Copy<T>(Node group, T original)
        where T : Node
    {
        T copy = (T)original.Duplicate();
        copy.Name = $"{group.Name}{group.GetChildCount()}";
        group.AddChild(copy);
        return copy;
    }

    // Stood on the ground of a column, the given number of pixels sunk into it.
    private T Place<T>(Node group, T original, int column, WildernessPlan plan, float sink)
        where T : Node2D
    {
        T copy = Copy(group, original);
        copy.Position = new Vector2(Middle(column), Feet(plan, column) + sink);
        return copy;
    }

    private string Look(Sprite2D sprite) => sprite.Texture?.ResourcePath.GetFile().GetBaseName() ?? string.Empty;

    // The broad ruins and tents need level ground under more of them than a trunk does.
    private int Reach(Sprite2D thing) => Look(thing) is "Arch" or "Tent" ? 3 : 1;

    private WildernessCountry Survey(Level area)
    {
        List<T> Of<T>(string group)
            where T : Node
            => [.. area.GetNodeOrNull(group)?.GetChildren().OfType<T>() ?? []];
        List<Sprite2D> Wild(string group) => [.. Of<Sprite2D>(group).Where(sprite => wild.Contains(Look(sprite)))];

        return new WildernessCountry
        {
            Level = area,
            Scenery = Wild("Scenery"),
            Decor = Wild("Decor"),
            Cover = Wild("Cover"),
            Foes = [.. area.Enemies.Where(foe => !foe.Dormant && foe.Trial == 0
                && foe.Kind is not (EnemyKind.Dummy or EnemyKind.BarrowKing or EnemyKind.SlimeQueen or EnemyKind.Troll or EnemyKind.Gulper or EnemyKind.Warden or EnemyKind.Colossus))],
            Plants = [.. area.Gatherables],
            Urns = [.. area.Urns],
            Kegs = [.. area.Kegs],
            Ice = Of<IcePatch>("Ice"),
            Bog = Of<BogPatch>("Bog"),
            Vents = [.. area.Vents],
            Flames = [.. area.Flames],
        };
    }

    // Things strung along the way at uneven intervals, each from one country or the other and only on level ground.
    private IEnumerable<(int Column, T Thing, WildernessCountry From)> Spread<T>(
        Random random,
        WildernessPlan plan,
        Func<int, WildernessCountry> country,
        Func<WildernessCountry, IReadOnlyList<T>> pool,
        int least,
        int most,
        int margin,
        Func<T, int> reach)
    {
        for (int column = margin + random.Next(least); column < plan.Heights.Count - margin; column += random.Next(least, most + 1))
        {
            WildernessCountry from = country(column);
            IReadOnlyList<T> things = pool(from);
            if (things.Count == 0)
            {
                continue;
            }

            T thing = things[random.Next(things.Count)];
            if (Enumerable.Range(column, 4).Where(at => at < plan.Heights.Count - margin && plan.Flat(at, reach(thing))).Select(at => (int?)at).FirstOrDefault() is int spot)
            {
                yield return (spot, thing, from);
            }
        }
    }

    private void Ground(Level level, WildernessPlan plan, Transition transition, Level west, Level east)
    {
        TileMapLayer terrain = new() { Name = "Terrain", TileSet = tiles.Blend(west.GetNode<TileMapLayer>("Terrain").TileSet, east.GetNode<TileMapLayer>("Terrain").TileSet, steps, speckings) };
        level.AddChild(terrain);
        int columns = plan.Heights.Count;

        // The row of a column's turf, past the bottom where there is water. Beyond either end the ground carries on.
        int Top(int column) => plan.Heights[Math.Clamp(column, 0, columns - 1)] is int height ? groundRow - height : bottomRow + 1;
        int Step(int column) => Mathf.RoundToInt(transition.Share(Middle(column)) * steps);
        int Specking(int column, int row) => (int)(Mathf.PosMod(Mathf.Sin((column * 12.9898f) + (row * 78.233f)) * 43758.547f, 1) * speckings);
        void Lay(int column, int row, Vector2I at) => terrain.SetCell(new Vector2I(column, row), (Step(column) * speckings) + Specking(column, row), at);

        for (int column = 0; column < columns; column++)
        {
            for (int row = Top(column); row <= bottomRow; row++)
            {
                bool left = Top(column - 1) > row;
                bool right = Top(column + 1) > row;
                Vector2I at = row == Top(column)
                    ? left && !right ? new Vector2I(0, 0) : right && !left ? new Vector2I(2, 0) : new Vector2I(column % 2 == 0 ? 1 : 4, 0)
                    : left ? new Vector2I(0, 1)
                    : right ? new Vector2I(2, 1)
                    : new Vector2I(column % 2, Top(column - 1) == row || Top(column + 1) == row ? 3 : 2);
                Lay(column, row, at);
            }
        }

        foreach (WildernessLedge ledge in plan.Ledges)
        {
            for (int index = 0; index < ledge.Width; index++)
            {
                Lay(ledge.Column + index, ledge.Row, new Vector2I(index == 0 ? 0 : index == ledge.Width - 1 ? 2 : 1, 4));
            }
        }
    }

    private void Signposts(Node2D decor, WildernessPlan plan, WildernessCountry near, WildernessCountry far)
    {
        foreach ((WildernessCountry country, int column) in new[] { (near, 4), (far, plan.Heights.Count - 5) })
        {
            if (country.Level.GetNodeOrNull("Decor")?.GetChildren().OfType<Sprite2D>().FirstOrDefault(sprite => Look(sprite).EndsWith("Signpost", StringComparison.Ordinal)) is Sprite2D sign)
            {
                Place(decor, sign, column, plan, 1);
            }
        }
    }

    // A fire to thaw by, about the middle of the snow.
    private void Hearth(Node2D decor, Node2D hearths, WildernessPlan plan, WildernessCountry snow, int wanted)
    {
        int column = Enumerable.Range(0, plan.Heights.Count).Where(at => plan.Flat(at, 2)).DefaultIfEmpty(wanted).MinBy(at => Math.Abs(at - wanted));
        if (snow.Level.GetNodeOrNull("Decor")?.GetChildren().OfType<AnimatedSprite2D>().FirstOrDefault(node => node.Name.ToString().EndsWith("fire", StringComparison.OrdinalIgnoreCase)) is AnimatedSprite2D fire)
        {
            Place(decor, fire, column, plan, 1);
        }

        hearths.AddChild(new Marker2D { Name = "Campfire", Position = new Vector2(Middle(column), Feet(plan, column)) });
    }

    // A shrine stands by the way, on the first level ground before half way, with nothing grown up in front of it.
    private void Wayside(Node2D shrines, Node2D cover, Road road, WildernessPlan plan)
    {
        if (Enumerable.Range(quiet, Math.Max((plan.Heights.Count / 2) - quiet, 0)).Where(at => plan.Flat(at, 1)).Select(at => (int?)at).FirstOrDefault() is not int column)
        {
            return;
        }

        Shrine shrine = new() { Name = "Shrine", Position = new Vector2(Middle(column), Feet(plan, column) + 1), Blessing = road.Blessing };
        shrines.AddChild(shrine);
        foreach (Sprite2D growth in cover.GetChildren().OfType<Sprite2D>().Where(growth => Math.Abs(growth.Position.X - shrine.Position.X) < shrineClearing).ToList())
        {
            cover.RemoveChild(growth);
            growth.Free();
        }
    }

    // Two lie in wait either side of a stretch of level ground past half way, out of sight until walked in among.
    private void Ambush(Node2D enemies, Random random, WildernessPlan plan, Func<int, WildernessCountry> country)
    {
        int aside = 3;
        List<int> stretches = [.. Enumerable.Range(plan.Heights.Count / 2, Math.Max((plan.Heights.Count / 2) - quiet - aside, 0))
            .Where(at => Enumerable.Range(at - aside, (aside * 2) + 1).All(by => plan.Flat(by, 0) && plan.Heights[by] == plan.Heights[at]))];
        if (stretches.Count == 0)
        {
            return;
        }

        int middle = stretches[random.Next(stretches.Count)];
        List<Enemy> pool = [.. country(middle).Foes.Where(foe => !rooted.Contains(foe.Kind))];
        if (pool.Count == 0)
        {
            return;
        }

        Enemy lurker = pool[random.Next(pool.Count)];
        foreach (int side in new[] { -aside, aside })
        {
            Enemy copy = Place(enemies, lurker, middle + side, plan, 0);
            copy.PatrolRange = 0;
            copy.FacesLeft = side > 0;
            copy.Dormant = true;
            copy.Ambush = true;
            copy.WardedWestOf = 0;
            copy.WardedEastOf = 0;
        }
    }

    // Ice and bog lie level, with firm ground left at either side to jump from. Returns the columns they cover.
    private List<int> Sheets<T>(
        Node2D group,
        Random random,
        WildernessPlan plan,
        Func<int, WildernessCountry> country,
        Func<WildernessCountry, IReadOnlyList<T>> pool,
        Action<T, float> widen)
        where T : Node2D
    {
        List<int> covered = [];
        for (int column = quiet; column < plan.Heights.Count - quiet && group.GetChildCount() < 4; column++)
        {
            int width = random.Next(3, 6);
            IReadOnlyList<T> sheets = pool(country(column));
            if (sheets.Count == 0 || random.Next(3) != 0 || !Enumerable.Range(column - 1, width + 2).All(at => plan.Flat(at, 0) && plan.Heights[at] == plan.Heights[column]))
            {
                continue;
            }

            T copy = Copy(group, sheets[random.Next(sheets.Count)]);
            copy.Position = new Vector2(column * tile, Feet(plan, column));
            widen(copy, width * tile);
            if (copy.GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D surface)
            {
                surface.RegionRect = new Rect2(surface.RegionRect.Position, new Vector2(width * tile, surface.RegionRect.Size.Y));
            }

            covered.AddRange(Enumerable.Range(column, width));
            column += width + 5;
        }

        return covered;
    }

    // What fills a gap is what fills them in the country it falls to, or else in the other: water, or molten rock.
    private void Water(Level level, WildernessPlan plan, WildernessCountry near, WildernessCountry far, Func<int, WildernessCountry> country)
    {
        Node2D water = Group(level, "Water");
        AnimatedSprite2D? Surface(WildernessCountry of) => of.Level.GetNodeOrNull("Water")?.GetChildren().OfType<AnimatedSprite2D>().FirstOrDefault();
        bool wasGap = false;
        AnimatedSprite2D? surface = null;
        for (int column = 0; column < plan.Heights.Count; column++)
        {
            bool gap = plan.Heights[column] is null;

            // One gap holds one thing from bank to bank.
            if (gap && !wasGap)
            {
                WildernessCountry from = country(column);
                surface = Surface(from) ?? Surface(from == near ? far : near);
            }

            wasGap = gap;
            if (gap && surface is not null)
            {
                Copy(water, surface).Position = new Vector2(column * tile, (bottomRow * tile) + 2);
            }
        }
    }

    // What holds the wilderness in: its walls, the doors at its ends and where a fall is recovered from.
    private void Edges(Level level, Road road, WildernessPlan plan, HashSet<int> mired)
    {
        float length = plan.Heights.Count * tile;
        StaticBody2D walls = new() { Name = "Walls" };
        level.AddChild(walls);
        foreach (float x in new[] { -8, length + 8 })
        {
            walls.AddChild(new CollisionShape2D { Name = $"Wall{walls.GetChildCount()}", Position = new Vector2(x, 0), Shape = new RectangleShape2D { Size = new Vector2(16, 1248) } });
        }

        float floor = (groundRow * tile) + 6;
        Node2D doors = Group(level, "Doors");
        doors.AddChild(new Door { Name = "West", Position = new Vector2(doorInset, floor), Destination = road.West, DestinationDoor = road.WestDoor });
        doors.AddChild(new Door { Name = "East", Position = new Vector2(length - doorInset, floor), Destination = road.East, DestinationDoor = road.EastDoor });

        Node2D checkpoints = Group(level, "Checkpoints");
        for (int wanted = 3; wanted < plan.Heights.Count; wanted += 8)
        {
            if (Enumerable.Range(wanted, 6).Where(at => plan.Flat(at, 1) && !mired.Contains(at)).Select(at => (int?)at).FirstOrDefault() is int column)
            {
                checkpoints.AddChild(new Marker2D { Name = $"Checkpoint{checkpoints.GetChildCount()}", Position = new Vector2(Middle(column), Feet(plan, column)) });
            }
        }

        level.AddChild(new Marker2D { Name = "Spawn", Position = new Vector2(doorInset, floor) });
    }
}
