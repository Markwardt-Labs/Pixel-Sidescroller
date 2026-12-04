namespace Markwardt.PixelSidescroller;

/// <summary>
/// The world map: the land and its roads, a landmark for each major area and its zones, where the player is, which
/// waystones are attuned, and the choosing of somewhere to travel to. The map is larger than the screen: the view
/// glides to the area picked with the keys, can be dragged with the mouse, and a sign at its edge points to each area
/// out of sight.
/// </summary>
internal sealed partial class MapPage : Control
{
    // What the strips over the top and foot of the screen leave in sight.
    private readonly Rect2 sight = new(0, 62, 640, 256);
    private readonly float glide = 12;
    private readonly float dragSlack = 4;
    private readonly Vector2 signSize = new(84, 18);
    private readonly Dictionary<Location, PanelContainer> plates = [];
    private readonly Dictionary<Location, Button> signs = [];
    private readonly List<Location> shownSites = [];
    private readonly Dictionary<Location, ImageTexture> outlines = [];
    private IReadOnlyList<(Location From, Location To)> wanted = [];
    private IReadOnlyList<(Location From, Location To)>? painted;
    private MapState? state;
    private MapArt? art;
    private Control land = null!;
    private TextureRect picture = null!;
    private TextureRect outline = null!;
    private Control chart = null!;
    private Control compass = null!;
    private Label header = null!;
    private Label hint = null!;
    private Vector2 corner;
    private Vector2? held;
    private bool dragged;

    /// <summary>Raised when the player chooses somewhere to travel to.</summary>
    public event Action<Location>? TravelAsked;

    /// <summary>Raised when another area is picked out.</summary>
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

    /// <summary>Gets the roads drawn between areas, each joined pair once.</summary>
    public IReadOnlyList<(Location From, Location To)> Roads
        => state is null ? [] : [.. Geography.Roads(state.Ways).Where(road => shownSites.Contains(road.From) && shownSites.Contains(road.To))];

    /// <summary>Gets the area picked out, by the place that is the area itself.</summary>
    public Location Selected { get; private set; }

    /// <summary>Gets where on the map the corner of the screen is, or is gliding to.</summary>
    public Vector2I View { get; private set; }

    /// <summary>Gets whether the area picked out can be travelled to now.</summary>
    public bool Offers => state is { Refusal: null } && Selected != Geography.SiteOf(state.Here).Place;

    /// <inheritdoc />
    public override async void _Ready()
    {
        Size = Geography.Window;
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
        land = this.Add(new Control { Name = "MapLand", MouseFilter = MouseFilterEnum.Ignore });
        picture = land.Add(new TextureRect { Name = "MapPicture", TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        outline = land.Add(new TextureRect { Name = "MapOutline", TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        chart = land.Add(new Control { MouseFilter = MouseFilterEnum.Ignore });
        compass = this.Add(new Control { MouseFilter = MouseFilterEnum.Ignore });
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

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || corner == View)
        {
            return;
        }

        // The view glides rather than jumps, so that it is seen where one area lies from another.
        corner = corner.Lerp(View, 1 - MathF.Exp(-glide * (float)delta));
        if (corner.DistanceTo(View) < 0.75f)
        {
            corner = View;
        }

        Arrange();
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!IsVisibleInTree())
        {
            held = null;
            return;
        }

        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            Vector2 at = ((InputEventMouseButton)MakeInputLocal(button)).Position;
            held = button.Pressed && sight.HasPoint(at) ? at : null;
            dragged &= !button.Pressed;
        }
        else if (@event is InputEventMouseMotion motion && held is Vector2 from)
        {
            Vector2 at = ((InputEventMouseMotion)MakeInputLocal(motion)).Position;
            if (dragged || at.DistanceTo(from) > dragSlack)
            {
                dragged = true;
                held = at;
                View = (Vector2I)(corner - (at - from)).Round().Clamp(Vector2.Zero, Geography.Size - Geography.Window);
                corner = View;
                Arrange();
            }
        }
    }

    /// <summary>Draws the map as things now stand, with where the player is picked out and in view.</summary>
    /// <param name="shown">What to draw.</param>
    public void Present(MapState shown)
    {
        state = shown;
        header.Text = $"You are in {Phrase(shown.Here)}. {shown.Stones.Count(stone => stone.Attuned)} of {shown.Stones.Count} waystones attuned.";
        hint.Text = shown.Refusal ?? "Choose a place to travel to";
        foreach (Node old in chart.GetChildren().Concat(compass.GetChildren()))
        {
            old.GetParent().RemoveChild(old);
            old.QueueFree();
        }

        plates.Clear();
        signs.Clear();
        shownSites.Clear();
        MapSite[] sites = [.. Geography.Sites.Where(site => shown.Places.Contains(site.Place))];
        shownSites.AddRange(sites.Select(site => site.Place));

        // The nearest last, so that its click wins where two areas' parts of the map lie over each other.
        foreach (MapSite site in sites.OrderBy(site => site.Foot.Y))
        {
            Stand(shown, site);
            Signpost(site);
        }

        Selected = Geography.SiteOf(shown.Here).Place;
        held = null;
        dragged = false;
        View = Geography.Look(Geography.SiteOf(shown.Here));
        corner = View;
        Arrange();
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

    /// <summary>Picks out the next area east or west, going round, and turns the view to it.</summary>
    /// <param name="step">1 for the next to the east, -1 for the next to the west.</param>
    /// <returns>Whether the choice moved.</returns>
    public bool Move(int step)
    {
        if (shownSites.Count < 2)
        {
            return false;
        }

        Face(shownSites[Mathf.PosMod(shownSites.IndexOf(Selected) + step, shownSites.Count)]);
        return true;
    }

    /// <summary>Asks to travel to the area picked out, where that can be done.</summary>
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

    private void Face(Location place)
    {
        Select(place);
        View = Geography.Look(Geography.SiteOf(place));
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

            // A TextureRect keeps the size of a larger picture it held before, and would stretch this one to it.
            outline.Size = line.GetSize();
            outline.Position = Painter!.Frame(site).Position - (Vector2I.One * 2);
        }
    }

    private void Stand(MapState shown, MapSite site)
    {
        Spot(site.Place, site.Place, site.Bounds.Merge(site.Plate));
        MapZone[] zones = [.. site.Zones.Where(zone => shown.Places.Contains(zone.Place))];
        foreach (MapZone zone in zones.Where(zone => zone.Landmark is not null))
        {
            Spot(zone.Place, site.Place, zone.Landmark!.Value.Bounds);
        }

        Rect2I plate = site.Plate;
        bool[] stones = [.. shown.Stones.Where(one => Geography.SiteOf(one.Place).Place == site.Place).Select(one => one.Attuned)];
        int lit = stones.Count(attuned => attuned);

        // A plate is see-through, so a solid one goes under it to keep the name readable over the land.
        chart.Add(new ColorRect { Color = new Color(GetThemeColor("night", "Palette"), 0.88f), Position = plate.Position + Vector2I.One, Size = plate.Size - (Vector2I.One * 2), MouseFilter = MouseFilterEnum.Ignore });
        PanelContainer frame = chart.Add(new PanelContainer { Name = $"{site.Place}Plate", ThemeTypeVariation = "Slot", Position = plate.Position, MouseFilter = MouseFilterEnum.Ignore });
        frame.Size = plate.Size;
        plates[site.Place] = frame;

        // The lines there are sit in the middle of the plate.
        int top = plate.Position.Y + 1 + (zones.Length == 0 ? 5 : 0) + (stones.Length == 0 ? 5 : 0);
        Line($"{site.Place}Name", site.Name, "Heading", new Vector2(plate.Position.X, top), plate.Size.X);
        top += 13;
        if (zones.Length > 0)
        {
            Line($"{site.Place}Zones", string.Join(", ", zones.Select(zone => zone.Name)), "Small", new Vector2(plate.Position.X, top), plate.Size.X);
            top += 10;
        }

        if (stones.Length > 0)
        {
            string text = stones.Length > 1 ? $"{lit} of {stones.Length} waystones attuned" : lit == 1 ? "Waystone attuned" : "Waystone not attuned";
            Label word = Line($"{site.Place}Stone", text, "Small", new Vector2(plate.Position.X, top), plate.Size.X);
            if (lit > 0)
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

    // A part of the map that picks out an area, and sets out for it when clicked.
    private void Spot(Location name, Location area, Rect2I reach)
    {
        Button spot = chart.Add(new Button { Name = $"{name}Spot", Flat = true, FocusMode = FocusModeEnum.None, Position = reach.Position });
        spot.Size = reach.Size;
        foreach (string look in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" })
        {
            spot.AddThemeStyleboxOverride(look, new StyleBoxEmpty());
        }

        // Only a mouse that moves takes the choice, so one left resting does not undo what the keys picked.
        spot.GuiInput += input =>
        {
            if (input is InputEventMouseMotion && held is null)
            {
                Select(area);
            }
        };

        // Letting go at the end of a drag is not a click.
        spot.Pressed += () =>
        {
            if (!dragged)
            {
                Select(area);
                Choose();
            }
        };
    }

    private void Signpost(MapSite site)
    {
        Button sign = compass.Add(new Button { Name = $"{site.Place}Sign", FocusMode = FocusModeEnum.None, Visible = false });
        sign.Size = signSize;
        sign.Pressed += () =>
        {
            if (!dragged)
            {
                Face(site.Place);
            }
        };
        signs[site.Place] = sign;
    }

    private void Arrange()
    {
        land.Position = -corner.Round();
        foreach ((Location place, Button sign) in signs)
        {
            Point(sign, Geography.SiteOf(place));
        }
    }

    // A sign stands at the edge of what is in sight, on the way from its middle to an area whose name is out of it.
    private void Point(Button sign, MapSite site)
    {
        sign.Visible = !sight.HasPoint((Vector2)site.Plate.GetCenter() + land.Position);
        if (!sign.Visible)
        {
            return;
        }

        Vector2 middle = sight.GetCenter();
        Vector2 toward = (Vector2)site.Plate.GetCenter() + land.Position - middle;
        Vector2 room = ((sight.Size - signSize) / 2) - (Vector2.One * 4);
        float across = room.X / Mathf.Max(Mathf.Abs(toward.X), 1);
        float down = room.Y / Mathf.Max(Mathf.Abs(toward.Y), 1);
        sign.Position = (middle + (toward * Mathf.Min(across, down)) - (signSize / 2)).Round();
        sign.Text = across < down
            ? toward.X < 0 ? $"← {site.Name}" : $"{site.Name} →"
            : toward.Y < 0 ? $"↑ {site.Name}" : $"↓ {site.Name}";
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
