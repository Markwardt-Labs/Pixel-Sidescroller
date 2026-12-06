namespace Markwardt.PixelSidescroller.Tests;

/// <summary>The lie of the world map and how it is painted from its tiles.</summary>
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
            (Location.Village, Location.Spire), (Location.Spire, Location.Village),
            (Location.Wilds, Location.Ashlands), (Location.Wilds, Location.Icefall), (Location.Mirefen, Location.Coast), (Location.Ashlands, Location.Glasslands),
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

    /// <summary>
    /// Only the areas cut off from each other are on the map: buildings, caves and the like are zones of the one they are
    /// in, with no road to them to tell of.
    /// </summary>
    [Test]
    public void ShowsOnlyMajorAreas()
    {
        geography.Sites.Select(site => site.Place).ShouldBe([Location.Frostfell, Location.Mirefen, Location.Village, Location.Coast, Location.Wilds, Location.Ashlands, Location.Icefall, Location.Glasslands]);
        geography.SiteOf(Location.Village).Zones.Select(zone => zone.Place).ShouldBe([Location.Cottage, Location.Tavern, Location.Garrison, Location.Exchange, Location.Pit, Location.Cave, Location.Workings, Location.Spire, Location.Belfry]);
        geography.SiteOf(Location.Wilds).Zones.Select(zone => zone.Place).ShouldBe([Location.Barrow, Location.Orrery]);
        geography.SiteOf(Location.Ashlands).Zones.Select(zone => zone.Place).ShouldBe([Location.Kiln]);
        geography.SiteOf(Location.Icefall).Zones.Select(zone => zone.Place).ShouldBe([Location.Longhouse]);
        geography.SiteOf(Location.Coast).Zones.Select(zone => zone.Place).ShouldBe([Location.Lighthouse]);
        geography.SiteOf(Location.Glasslands).Zones.Select(zone => zone.Place).ShouldBe([Location.Glassworks]);
        foreach (Location place in Enum.GetValues<Location>().Where(place => new AreaNetwork().RoadAt(place) is null))
        {
            Location area = place switch
            {
                Location.Cottage or Location.Tavern or Location.Garrison or Location.Exchange or Location.Pit or Location.Cave or Location.Workings or Location.Spire or Location.Belfry => Location.Village,
                Location.Barrow or Location.Orrery => Location.Wilds,
                Location.Kiln => Location.Ashlands,
                Location.Longhouse => Location.Icefall,
                Location.Lighthouse => Location.Coast,
                Location.Glassworks => Location.Glasslands,
                _ => place,
            };
            geography.SiteOf(place).Place.ShouldBe(area);
        }

        roads.ShouldBe([(Location.Village, Location.Wilds), (Location.Village, Location.Frostfell), (Location.Village, Location.Mirefen), (Location.Wilds, Location.Ashlands), (Location.Wilds, Location.Icefall), (Location.Mirefen, Location.Coast), (Location.Ashlands, Location.Glasslands)], true);
    }

    /// <summary>
    /// The map is several screens large with its areas well apart, and the view of each holds all of it clear of the
    /// strips over the top and foot of the screen.
    /// </summary>
    [Test]
    public void SpreadsAreasOverALargeMap()
    {
        geography.Size.X.ShouldBeGreaterThanOrEqualTo(2 * geography.Window.X);
        geography.Size.Y.ShouldBeGreaterThanOrEqualTo(2 * geography.Window.Y);
        foreach (MapSite site in geography.Sites)
        {
            Vector2I look = geography.Look(site);
            new Rect2I(Vector2I.Zero, geography.Size).Encloses(new Rect2I(look, geography.Window)).ShouldBeTrue(site.Name);
            new Rect2I(look + new Vector2I(0, 62), new Vector2I(640, 256)).Encloses(site.Reach).ShouldBeTrue(site.Name);

            foreach (MapSite other in geography.Sites.Where(other => other != site))
            {
                other.Reach.Intersects(site.Reach.Grow(100)).ShouldBeFalse($"{site.Name} and {other.Name}");
                ((Vector2)(other.Foot - site.Foot)).Length().ShouldBeGreaterThan(360, $"{site.Name} and {other.Name}");
            }
        }

        geography.Sites.Select(site => site.Foot.X).ShouldBeInOrder();
    }

    /// <summary>Each landmark's art is where it is said to be, with nothing of an area hidden behind its name.</summary>
    [Test]
    public void PlacesLandmarksWhereTheyAreSaidToBe()
    {
        Image art = Sheet("Landmarks");
        WorldMapPainter painter = new(geography, grid, new MapNoise());
        foreach (MapSite site in geography.Sites)
        {
            foreach (MapLandmark landmark in site.Landmarks)
            {
                Rect2I drawn = art.GetRegion(painter.Cell(landmark)).GetUsedRect();
                new Rect2I(drawn.Position + landmark.Foot - new Vector2I(64, 136), drawn.Size).ShouldBe(landmark.Bounds, $"{site.Name} {landmark.Cell}");
            }

            // The area's own landmark stands on its name; its zones keep off it and off each other.
            foreach (MapZone zone in site.Zones.Where(zone => zone.Landmark is not null))
            {
                Rect2I bounds = zone.Landmark!.Value.Bounds;
                bounds.Intersects(site.Plate).ShouldBeFalse(zone.Name);
                site.Landmarks.Count(landmark => landmark.Bounds.Intersects(bounds)).ShouldBe(1, zone.Name);
            }
        }
    }

    /// <summary>
    /// Roads run unbroken from area to area and on to every zone that stands apart, cobbled where they bridge the river.
    /// </summary>
    [Test]
    public void JoinsPlacesByRoad()
    {
        // No path leads to a zone that has yet to be visited.
        geography.Lay([], [Location.Village]).ShouldBeEmpty();
        geography.Lay([], [Location.Village, Location.Cave]).Count.ShouldBeGreaterThan(0);

        IReadOnlyDictionary<Vector2I, MapRoad> laid = geography.Lay(roads, Enum.GetValues<Location>());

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
        foreach (MapLandmark landmark in geography.Sites.SelectMany(site => site.Landmarks))
        {
            laid.Keys.Min(cell => ((Vector2)(grid.ToMap(cell) - landmark.Foot)).Length()).ShouldBeLessThan(24, $"landmark {landmark.Cell}");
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
        IReadOnlyDictionary<Vector2I, MapRoad> laid = geography.Lay(roads, Enum.GetValues<Location>());

        IReadOnlyList<MapProp> props = geography.Scatter(laid);

        props.Count(prop => !prop.Rock).ShouldBeGreaterThan(200);
        foreach (MapProp tree in props.Where(prop => !prop.Rock))
        {
            Vector2I foot = new(tree.Corner.X + (tree.Source.Size.X / 2), tree.Base);
            geography.Sites.ShouldAllBe(site => !site.Plate.HasPoint(foot) && !site.Landmarks.Any(landmark => landmark.Bounds.HasPoint(foot)));
            laid.ContainsKey(grid.ToCell(foot)).ShouldBeFalse();
            geography.Water(foot).ShouldNotBeOneOf(MapGround.DeepWater, MapGround.ShallowWater);
        }

        // Rocks and peaks are set by hand, clear of every area.
        foreach (MapProp rock in props.Where(prop => prop.Rock))
        {
            Rect2I covers = new(rock.Corner, rock.Source.Size);
            geography.Sites.ShouldAllBe(site => !covers.Grow(-12).Intersects(site.Reach), $"rock at {rock.Corner}");
        }

        geography.Scatter(laid).ShouldBe(props);
    }

    /// <summary>The painting covers the whole map, shows the roads and comes out the same each time.</summary>
    [Test]
    public void PaintsTheMap()
    {
        WorldMapPainter painter = new(geography, grid, new MapNoise());
        MapArt art = new() { Ground = Sheet("Terrain"), Roads = Sheet("Roads"), Trees = Sheet("Trees"), Rocks = Sheet("Rocks"), Landmarks = Sheet("Landmarks") };

        Location[] all = Areas();
        Image map = painter.Paint(art, roads, all);

        map.GetSize().ShouldBe(geography.Size);
        byte[] pixels = map.GetData();
        Enumerable.Range(0, pixels.Length / 4).All(i => pixels[(i * 4) + 3] == 255).ShouldBeTrue();
        painter.Paint(art, roads, all).GetData().ShouldBe(pixels);
        painter.Paint(art, [], all).GetData().ShouldNotBe(pixels);

        // What has not been visited is not drawn, whether a whole area or one zone of it.
        painter.Paint(art, roads, [Location.Village]).GetData().ShouldNotBe(pixels);
        painter.Paint(art, roads, [.. all.Where(place => place != Location.Cave)]).GetData().ShouldNotBe(pixels);

        MapSite fen = geography.SiteOf(Location.Mirefen);
        Image line = painter.Outline(art.Landmarks, fen, all, Colors.White);
        Image landmark = art.Landmarks.GetRegion(painter.Cell(fen.Landmarks[0]));
        line.GetSize().ShouldBe(landmark.GetSize() + new Vector2I(4, 4));
        line.GetUsedRect().Size.ShouldBe(landmark.GetUsedRect().Size + new Vector2I(4, 4));

        // An area with zones apart from it is outlined all together.
        MapSite village = geography.SiteOf(Location.Village);
        Image lines = painter.Outline(art.Landmarks, village, all, Colors.White);
        lines.GetSize().ShouldBe(painter.Frame(village).Size + new Vector2I(4, 4));
        Rect2I covered = village.Landmarks.Select(one => one.Bounds).Aggregate((whole, next) => whole.Merge(next));
        lines.GetUsedRect().ShouldBe(new Rect2I(covered.Position - painter.Frame(village).Position, covered.Size + new Vector2I(4, 4)));
        painter.Outline(art.Landmarks, village, [Location.Village], Colors.White).GetData().ShouldNotBe(lines.GetData());
    }

    /// <summary>
    /// Each area picked is outlined at its own size, and the mouse can drag the map about without that counting as a
    /// click on whatever it lets go over.
    /// </summary>
    [Test]
    [Timeout(30000)]
    public async Task OutlinesAndDragsThePage()
    {
        MapPage page = new()
        {
            Painter = new WorldMapPainter(geography, grid, new MapNoise()),
            GroundArt = Art("Terrain"),
            RoadArt = Art("Roads"),
            TreeArt = Art("Trees"),
            RockArt = Art("Rocks"),
            LandmarkArt = Art("Landmarks"),
        };
        TestScene.AddChild(page);
        page.Present(new MapState { Here = Location.Village, Places = [.. Areas()], Ways = [(Location.Village, Location.Wilds)] });
        TextureRect picture = page.Find<TextureRect>("MapPicture");
        while (picture.Texture is null)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        picture.Texture.GetSize().ShouldBe(geography.Size);
        TextureRect outline = page.Find<TextureRect>("MapOutline");
        for (int step = 0; step < geography.Sites.Count; step++)
        {
            page.Move(1);
            outline.Size.ShouldBe(outline.Texture.GetSize(), page.Selected.ToString());
        }

        page.Selected.ShouldBe(Location.Village);
        Vector2I opened = page.View;
        Button spot = page.Find<Button>("WildsSpot");
        page._Input(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = new Vector2(300, 200) });
        page._Input(new InputEventMouseMotion { Position = new Vector2(200, 160) });
        page._Input(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = new Vector2(200, 160) });
        spot.EmitSignal(BaseButton.SignalName.Pressed);

        page.View.ShouldBe(opened + new Vector2I(100, 40));
        page.Find<Control>("MapLand").Position.ShouldBe(-(Vector2)page.View);
        page.Selected.ShouldBe(Location.Village);

        // A press that hardly moves is a click.
        page._Input(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = new Vector2(300, 200) });
        page._Input(new InputEventMouseMotion { Position = new Vector2(302, 200) });
        page._Input(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = new Vector2(302, 200) });
        spot.EmitSignal(BaseButton.SignalName.Pressed);

        page.Selected.ShouldBe(Location.Wilds);
        page.Free();
    }

    /// <summary>Half way between two areas is a point of the road that joins them, the same either way round.</summary>
    [Test]
    public void FindsTheMiddleOfARoad()
    {
        foreach ((Location from, Location to) in roads)
        {
            Vector2I middle = geography.Midway((from, to));

            middle.ShouldBe(geography.Midway((to, from)));
            geography.Lay([(from, to)], []).Keys.Min(cell => ((Vector2)(grid.ToMap(cell) - middle)).Length()).ShouldBeLessThan(40);
            ((Vector2)(middle - geography.SiteOf(from).Foot)).Length().ShouldBeGreaterThan(100);
            ((Vector2)(middle - geography.SiteOf(to).Foot)).Length().ShouldBeGreaterThan(100);
        }
    }

    // The places a map can be asked to show: a road's wilderness is never one of them.
    private Location[] Areas()
        => [.. Enum.GetValues<Location>().Where(place => new AreaNetwork().RoadAt(place) is null)];

    private IAsset<Texture2D> Art(string name)
    {
        Mock<IAsset<Texture2D>> asset = new Mock<IAsset<Texture2D>>();
        asset.Setup(art => art.Load()).Returns(Task.FromResult(GD.Load<Texture2D>($"res://Assets/Map/{name}.png")));
        return asset.Object;
    }

    private Image Sheet(string name)
    {
        Image image = GD.Load<Texture2D>($"res://Assets/Map/{name}.png").GetImage();
        image.Convert(Image.Format.Rgba8);
        return image;
    }
}
