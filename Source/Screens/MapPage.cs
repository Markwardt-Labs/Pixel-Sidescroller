namespace Markwardt.PixelSidescroller;

/// <summary>
/// The world map: the land and its roads, a landmark for each place, where the player is, which waystones are attuned,
/// and the choosing of somewhere to travel to.
/// </summary>
internal sealed partial class MapPage : Control
{
    private readonly Dictionary<Location, PanelContainer> plates = [];
    private readonly List<Location> shownSites = [];
    private readonly Dictionary<Location, ImageTexture> outlines = [];
    private IReadOnlyList<(Location From, Location To)> wanted = [];
    private IReadOnlyList<(Location From, Location To)>? painted;
    private MapState? state;
    private MapArt? art;
    private TextureRect picture = null!;
    private TextureRect outline = null!;
    private Control chart = null!;
    private Label header = null!;
    private Label hint = null!;

    /// <summary>Raised when the player chooses somewhere to travel to.</summary>
    public event Action<Location>? TravelAsked;

    /// <summary>Raised when another place is picked out.</summary>
    public event Action? Stepped;

    /// <summary>Gets or sets where everything on the map lies.</summary>
    [Inject]
    public IWorldGeography Geography { get; set; } = new WorldGeography(new IsometricGrid(), new MapNoise());

    /// <summary>Gets or sets what paints the map.</summary>
    [Inject]
    public IWorldMapPainter? Painter { get; set; }

    /// <summary>Gets or sets the map's ground tiles.</summary>
    [Inject(TextureKeys.MapGroundTiles)]
    public IAsset<Texture2D>? GroundArt { get; set; }

    /// <summary>Gets or sets the map's road tiles.</summary>
    [Inject(TextureKeys.MapRoadTiles)]
    public IAsset<Texture2D>? RoadArt { get; set; }

    /// <summary>Gets or sets the map's trees.</summary>
    [Inject(TextureKeys.MapTrees)]
    public IAsset<Texture2D>? TreeArt { get; set; }

    /// <summary>Gets or sets the map's rocks.</summary>
    [Inject(TextureKeys.MapRocks)]
    public IAsset<Texture2D>? RockArt { get; set; }

    /// <summary>Gets or sets the map's landmarks.</summary>
    [Inject(TextureKeys.MapLandmarks)]
    public IAsset<Texture2D>? LandmarkArt { get; set; }

    /// <summary>Gets the roads drawn, each joined pair of landmarks once.</summary>
    public IReadOnlyList<(Location From, Location To)> Roads
        => state is null ? [] : [.. Geography.Roads(state.Ways).Where(road => shownSites.Contains(road.From) && shownSites.Contains(road.To))];

    /// <summary>Gets the place picked out.</summary>
    public Location Selected { get; private set; }

    /// <summary>Gets whether the place picked out can be travelled to now.</summary>
    public bool Offers => state is { Refusal: null } && Selected != Geography.SiteOf(state.Here).Place;

    /// <inheritdoc />
    public override async void _Ready()
    {
        Size = Geography.Size;
        MouseFilter = MouseFilterEnum.Ignore;
        picture = this.Add(new TextureRect { Name = "MapPicture", TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        outline = this.Add(new TextureRect { Name = "MapOutline", TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        chart = this.Add(new Control { MouseFilter = MouseFilterEnum.Ignore });
        header = this.Add(new Label { Name = "MapHeader", ThemeTypeVariation = "Muted", Position = new Vector2(52, 47), MouseFilter = MouseFilterEnum.Ignore });
        header.Size = new Vector2(300, 12);
        hint = this.Add(new Label { Name = "MapHint", ThemeTypeVariation = "Strong", Position = new Vector2(352, 46), HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = MouseFilterEnum.Ignore });
        hint.Size = new Vector2(236, 12);

        // The strips over the map, which hold the header, are drawn after the page.
        header.ZIndex = 1;
        hint.ZIndex = 1;
        if (GroundArt is null || RoadArt is null || TreeArt is null || RockArt is null || LandmarkArt is null)
        {
            return;
        }

        MapArt loaded = new()
        {
            Ground = await Pixels(GroundArt),
            Roads = await Pixels(RoadArt),
            Trees = await Pixels(TreeArt),
            Rocks = await Pixels(RockArt),
            Landmarks = await Pixels(LandmarkArt),
        };
        if (IsInstanceValid(this))
        {
            art = loaded;
            Mark();
            await Paint();
        }
    }

    /// <summary>Draws the map as things now stand, with where the player is picked out.</summary>
    /// <param name="shown">What to draw.</param>
    public void Present(MapState shown)
    {
        state = shown;
        header.Text = $"You are in {Phrase(shown.Here)}. {shown.Stones.Count(stone => stone.Attuned)} of {shown.Stones.Count} waystones attuned.";
        hint.Text = shown.Refusal ?? "Choose a place to travel to";
        foreach (Node old in chart.GetChildren())
        {
            chart.RemoveChild(old);
            old.QueueFree();
        }

        plates.Clear();
        shownSites.Clear();
        MapSite[] sites = [.. Geography.Sites.Where(site => shown.Places.Contains(site.Place))];
        shownSites.AddRange(sites.Select(site => site.Place));

        // The nearest last, so that its click wins where two places' parts of the map lie over each other.
        foreach (MapSite site in sites.OrderBy(site => site.Foot.Y))
        {
            Stand(shown, site);
        }

        Selected = Geography.SiteOf(shown.Here).Place;
        Mark();
        Prepare(shown);
    }

    /// <summary>Starts painting the land, so that it is ready by the time the map is looked at.</summary>
    /// <param name="ahead">What the map will show.</param>
    public async void Prepare(MapState ahead)
    {
        wanted = Geography.Roads(ahead.Ways);
        await Paint();
    }

    /// <summary>Picks out the next place east or west, going round.</summary>
    /// <param name="step">1 for the next to the east, -1 for the next to the west.</param>
    /// <returns>Whether the choice moved.</returns>
    public bool Move(int step)
    {
        if (shownSites.Count < 2)
        {
            return false;
        }

        Select(shownSites[Mathf.PosMod(shownSites.IndexOf(Selected) + step, shownSites.Count)]);
        return true;
    }

    /// <summary>Asks to travel to the place picked out, where that can be done.</summary>
    public void Choose()
    {
        if (Offers)
        {
            TravelAsked?.Invoke(Selected);
        }
    }

    private async Task<Image> Pixels(IAsset<Texture2D> asset)
    {
        Image image = (await asset.Load()).GetImage();
        image.Convert(Image.Format.Rgba8);
        return image;
    }

    // Painting takes long enough to be felt, so it is done aside, and only when the ways between places change.
    private async Task Paint()
    {
        if (art is null || Painter is null || wanted.Count == 0 || painted?.SequenceEqual(wanted) == true)
        {
            return;
        }

        IReadOnlyList<(Location From, Location To)> roads = painted = wanted;
        IWorldMapPainter painter = Painter;
        MapArt sheets = art;
        Image map = await Task.Run(() => painter.Paint(sheets, roads));

        // A later painting may have been asked for meanwhile.
        if (IsInstanceValid(this) && ReferenceEquals(painted, roads))
        {
            picture.Texture = ImageTexture.CreateFromImage(map);
        }
    }

    private void Select(Location place)
    {
        if (place == Selected)
        {
            return;
        }

        Selected = place;
        Mark();
        Stepped?.Invoke();
    }

    private void Mark()
    {
        foreach ((Location place, PanelContainer plate) in plates)
        {
            plate.ThemeTypeVariation = place == Selected ? "SlotSelected" : "Slot";
        }

        outline.Visible = art is not null && Painter is not null && plates.ContainsKey(Selected);
        if (outline.Visible)
        {
            MapSite site = Geography.SiteOf(Selected);
            if (!outlines.TryGetValue(site.Place, out ImageTexture? line))
            {
                outlines[site.Place] = line = ImageTexture.CreateFromImage(Painter!.Outline(art!.Landmarks, site, new Color(1, 0.93f, 0.55f)));
            }

            outline.Texture = line;
            outline.Position = site.Foot - new Vector2I(outline.Texture.GetWidth() / 2, outline.Texture.GetHeight() - 2);
        }
    }

    private void Stand(MapState shown, MapSite site)
    {
        Rect2I reach = site.Bounds.Merge(site.Plate);
        Button spot = chart.Add(new Button { Name = $"{site.Place}Spot", Flat = true, FocusMode = FocusModeEnum.None, Position = reach.Position });
        spot.Size = reach.Size;
        foreach (string look in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" })
        {
            spot.AddThemeStyleboxOverride(look, new StyleBoxEmpty());
        }

        // Only a mouse that moves takes the choice, so one left resting does not undo what the keys picked.
        spot.GuiInput += input =>
        {
            if (input is InputEventMouseMotion)
            {
                Select(site.Place);
            }
        };
        spot.Pressed += () =>
        {
            Select(site.Place);
            Choose();
        };

        Rect2I plate = site.Plate;
        bool stone = shown.Stones.Any(one => one.Place == site.Place);
        bool lit = shown.Stones.Any(one => one.Place == site.Place && one.Attuned);

        // A plate is see-through, so a solid one goes under it to keep the name readable over the land.
        chart.Add(new ColorRect { Color = new Color(GetThemeColor("night", "Palette"), 0.88f), Position = plate.Position + Vector2I.One, Size = plate.Size - (Vector2I.One * 2), MouseFilter = MouseFilterEnum.Ignore });
        PanelContainer frame = chart.Add(new PanelContainer { Name = $"{site.Place}Plate", ThemeTypeVariation = "Slot", Position = plate.Position, MouseFilter = MouseFilterEnum.Ignore });
        frame.Size = plate.Size;
        plates[site.Place] = frame;
        Line($"{site.Place}Name", site.Name, "Heading", plate.Position + new Vector2I(0, stone ? 1 : 6), plate.Size.X);
        if (stone)
        {
            Label word = Line($"{site.Place}Stone", lit ? "Waystone attuned" : "Waystone not attuned", "Small", plate.Position + new Vector2I(0, 13), plate.Size.X);
            if (lit)
            {
                word.AddThemeColorOverride("font_color", GetThemeColor("wind", "Palette"));
            }
        }

        if (site.Place == Geography.SiteOf(shown.Here).Place)
        {
            Vector2I above = new(site.Foot.X - 30, plate.Position.Y - 12);
            chart.Add(new ColorRect { Color = GetThemeColor("night", "Palette"), Position = above, Size = new Vector2(60, 11), MouseFilter = MouseFilterEnum.Ignore });
            Line("Here", "You are here", "Strong", above - new Vector2I(0, 1), 60).AddThemeColorOverride("font_color", GetThemeColor("good", "Palette"));
        }
    }

    private Label Line(string name, string text, string variation, Vector2 position, float width)
    {
        Label label = chart.Add(new Label { Name = name, Text = text, ThemeTypeVariation = variation, Position = position, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore });
        label.Size = new Vector2(width, 11);
        return label;
    }

    private string Phrase(Location place)
        => place switch
        {
            Location.Village => "the village",
            Location.Cottage => "the cottage",
            Location.Tavern => "the tavern",
            Location.Cave => "the cave",
            Location.Wilds => "the Wilds",
            Location.Frostfell => "Frostfell",
            Location.Mirefen => "the Mirefen",
            Location.Spire => "the Windspire",
            Location.Pit => "the pit",
            _ => "the Barrow",
        };
}
