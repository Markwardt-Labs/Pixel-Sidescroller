namespace Markwardt.PixelSidescroller.Tests;

/// <summary>The lie of the world map, how it is painted from its tiles and the rules of travelling across it.</summary>
internal sealed class WorldMapTests(Node testScene) : TestClass(testScene)
{
    private readonly IsometricGrid grid = new();
    private WorldGeography geography = null!;
    private IReadOnlyList<(Location From, Location To)> roads = [];

    /// <summary>Lays the map out with the ways the levels have.</summary>
    [Setup]
    public void LayOut()
    {
        geography = new WorldGeography(grid, new MapNoise());
        roads = geography.Roads(
        [
            (Location.Village, Location.Cottage), (Location.Cottage, Location.Village), (Location.Village, Location.Tavern),
            (Location.Tavern, Location.Pit), (Location.Village, Location.Cave), (Location.Cave, Location.Village),
            (Location.Village, Location.Wilds), (Location.Wilds, Location.Village), (Location.Wilds, Location.Barrow),
            (Location.Village, Location.Frostfell), (Location.Village, Location.Mirefen),
            (Location.Village, Location.Spire),
        ]);
    }

    /// <summary>A point of a cell's diamond belongs to that cell, and every pixel of the map to a cell covered.</summary>
    [Test]
    public void PlacesCells()
    {
        Vector2I cell = new(7, 3);
        grid.ToCell(grid.ToMap(cell)).ShouldBe(cell);
        grid.ToCell(grid.ToMap(cell) + new Vector2(13, 0)).ShouldBe(cell);

        HashSet<Vector2I> covered = [.. grid.Covering(geography.Size)];
        for (int y = 0; y < geography.Size.Y; y += 3)
        {
            for (int x = 0; x < geography.Size.X; x += 3)
            {
                covered.ShouldContain(grid.ToCell(new Vector2(x + 0.5f, y + 0.5f)));
            }
        }
    }

    /// <summary>The cottage, tavern and pit are part of the village; every other place has a landmark of its own.</summary>
    [Test]
    public void ShowsEveryPlace()
    {
        foreach (Location place in Enum.GetValues<Location>())
        {
            Location shown = place is Location.Cottage or Location.Tavern or Location.Pit ? Location.Village : place;
            geography.SiteOf(place).Place.ShouldBe(shown);
        }

        roads.ShouldBe(
            [(Location.Village, Location.Cave), (Location.Village, Location.Wilds), (Location.Wilds, Location.Barrow), (Location.Village, Location.Frostfell), (Location.Village, Location.Mirefen), (Location.Village, Location.Spire)],
            true);
    }

    /// <summary>Landmarks and their names stay clear of each other and of the strips over the top and foot of the map.</summary>
    [Test]
    public void KeepsLandmarksApartAndInSight()
    {
        Image art = Sheet("Landmarks");
        WorldMapPainter painter = new(geography, grid, new MapNoise());
        foreach (MapSite site in geography.Sites)
        {
            site.Bounds.Position.Y.ShouldBeGreaterThanOrEqualTo(62, site.Name);
            site.Plate.End.Y.ShouldBeLessThanOrEqualTo(318, site.Name);

            // The part a landmark is said to cover is where its art is.
            Rect2I drawn = art.GetRegion(painter.Cell(site)).GetUsedRect();
            new Rect2I(drawn.Position + site.Foot - new Vector2I(64, 136), drawn.Size).ShouldBe(site.Bounds, site.Name);

            foreach (MapSite other in geography.Sites.Where(other => other != site))
            {
                other.Plate.Intersects(site.Plate).ShouldBeFalse($"{site.Name} and {other.Name}");
                other.Bounds.Intersects(site.Bounds).ShouldBeFalse($"{site.Name} and {other.Name}");
            }
        }

        geography.Sites.Select(site => site.Foot.X).ShouldBeInOrder();
    }

    /// <summary>Roads run unbroken from place to place, cobbled where they bridge the river.</summary>
    [Test]
    public void JoinsPlacesByRoad()
    {
        IReadOnlyDictionary<Vector2I, MapRoad> laid = geography.Lay(roads);

        Queue<Vector2I> next = new([laid.Keys.First()]);
        HashSet<Vector2I> reached = [.. next];
        while (next.TryDequeue(out Vector2I at))
        {
            foreach (Vector2I side in new Vector2I[] { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) })
            {
                if (laid.ContainsKey(at + side) && reached.Add(at + side))
                {
                    next.Enqueue(at + side);
                }
            }
        }

        reached.Count.ShouldBe(laid.Count);
        foreach (MapSite site in geography.Sites)
        {
            laid.Keys.Min(cell => ((Vector2)(grid.ToMap(cell) - site.Foot)).Length()).ShouldBeLessThan(24, site.Name);
        }

        List<Vector2I> wet = [.. laid.Keys.Where(cell => geography.Ground(cell) is MapGround.DeepWater or MapGround.ShallowWater)];
        wet.ShouldNotBeEmpty();
        wet.ShouldAllBe(cell => laid[cell] == MapRoad.Cobbles);
        laid.Values.ShouldContain(MapRoad.SnowTrack);
    }

    /// <summary>Trees and rocks leave roads, landmarks and names clear, and stand where they did the last time.</summary>
    [Test]
    public void ScattersTreesOutOfTheWay()
    {
        IReadOnlyDictionary<Vector2I, MapRoad> laid = geography.Lay(roads);

        IReadOnlyList<MapProp> props = geography.Scatter(laid);

        props.Count(prop => !prop.Rock).ShouldBeGreaterThan(40);
        foreach (MapProp tree in props.Where(prop => !prop.Rock))
        {
            Vector2I foot = new(tree.Corner.X + (tree.Source.Size.X / 2), tree.Base);
            geography.Sites.ShouldAllBe(site => !site.Plate.HasPoint(foot) && !site.Bounds.HasPoint(foot));
            laid.ContainsKey(grid.ToCell(foot)).ShouldBeFalse();
        }

        geography.Scatter(laid).ShouldBe(props);
    }

    /// <summary>The painting covers the whole map, shows the roads and comes out the same each time.</summary>
    [Test]
    public void PaintsTheMap()
    {
        WorldMapPainter painter = new(geography, grid, new MapNoise());
        MapArt art = new() { Ground = Sheet("Terrain"), Roads = Sheet("Roads"), Trees = Sheet("Trees"), Rocks = Sheet("Rocks"), Landmarks = Sheet("Landmarks") };

        Image map = painter.Paint(art, roads);

        map.GetSize().ShouldBe(geography.Size);
        byte[] pixels = map.GetData();
        Enumerable.Range(0, pixels.Length / 4).All(i => pixels[(i * 4) + 3] == 255).ShouldBeTrue();
        painter.Paint(art, roads).GetData().ShouldBe(pixels);
        painter.Paint(art, []).GetData().ShouldNotBe(pixels);

        MapSite cave = geography.SiteOf(Location.Cave);
        Image line = painter.Outline(art.Landmarks, cave, Colors.White);
        Image landmark = art.Landmarks.GetRegion(painter.Cell(cave));
        line.GetSize().ShouldBe(landmark.GetSize() + new Vector2I(4, 4));
        line.GetUsedRect().Size.ShouldBe(landmark.GetUsedRect().Size + new Vector2I(4, 4));
        Vector2I middle = landmark.GetUsedRect().GetCenter();
        line.GetPixelv(middle + new Vector2I(2, 2)).A.ShouldBe(0);
    }

    /// <summary>Journeys start outdoors and out of trouble, and end at the door the road would bring the traveller to.</summary>
    [Test]
    public void RulesOnJourneys()
    {
        WorldTravel travel = new();
        travel.Refusal(true, false).ShouldBeNull();
        travel.Refusal(false, false).ShouldBe("Step outside to travel");
        travel.Refusal(true, true).ShouldBe("Not while enemies are after you");

        (Location From, Location To, string Door)[] ways =
        [
            (Location.Village, Location.Cave, "West"), (Location.Village, Location.Cave, "East"), (Location.Village, Location.Wilds, "West"),
            (Location.Village, Location.Frostfell, "East"), (Location.Frostfell, Location.Village, "Frostfell"),
            (Location.Village, Location.Mirefen, "East"), (Location.Mirefen, Location.Village, "Mirefen"),
            (Location.Wilds, Location.Village, "Wilds"), (Location.Wilds, Location.Barrow, "Out"),
        ];

        travel.Entrance(Location.Village, Location.Wilds, ways).ShouldBe("West");
        travel.Entrance(Location.Wilds, Location.Village, ways).ShouldBe("Wilds");
        travel.Entrance(Location.Frostfell, Location.Barrow, ways).ShouldBe("Out");
        travel.Entrance(Location.Wilds, Location.Mirefen, ways).ShouldBe("East");
        travel.Entrance(Location.Wilds, Location.Cave, ways).ShouldBe("West");
        travel.Entrance(Location.Village, Location.Village, ways).ShouldBeNull();
        travel.Entrance(Location.Village, Location.Pit, ways).ShouldBeNull();
    }

    private Image Sheet(string name)
    {
        Image image = GD.Load<Texture2D>($"res://Assets/Map/{name}.png").GetImage();
        image.Convert(Image.Format.Rgba8);
        return image;
    }
}
