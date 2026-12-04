namespace Markwardt.PixelSidescroller;

/// <summary>A chart of the places: how they join, where the player is and which waystones are attuned.</summary>
internal sealed partial class MapPage : Control
{
    private readonly Dictionary<Location, (string Name, Vector2 Middle)> places = new()
    {
        [Location.Cottage] = ("Cottage", new Vector2(188, 108)),
        [Location.Tavern] = ("Tavern", new Vector2(352, 108)),
        [Location.Village] = ("Village", new Vector2(270, 178)),
        [Location.Cave] = ("Cave", new Vector2(270, 252)),
        [Location.Wilds] = ("The Wilds", new Vector2(490, 178)),
        [Location.Barrow] = ("The Barrow", new Vector2(490, 252)),
        [Location.Frostfell] = ("Frostfell", new Vector2(130, 178)),
        [Location.Pit] = ("The Pit", new Vector2(490, 108)),
    };
    private readonly Vector2 box = new(112, 36);
    private MapState? state;
    private Label header = null!;
    private Control chart = null!;

    /// <summary>Gets the ways drawn, each joined pair of places once.</summary>
    public IReadOnlyList<(Location From, Location To)> Roads
        => state is null
            ? []
            : [.. state.Ways.Select(way => way.From < way.To ? way : (From: way.To, To: way.From)).Distinct().Where(way => state.Places.Contains(way.From) && state.Places.Contains(way.To))];

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        header = this.Add(new Label { Name = "MapHeader", ThemeTypeVariation = "Muted", Position = new Vector2(56, 49), MouseFilter = MouseFilterEnum.Ignore });
        header.Size = new Vector2(528, 12);
        this.Add(new ColorRect { Color = new Color(GetThemeColor("brass", "Palette"), 0.7f), Position = new Vector2(52, 63), Size = new Vector2(536, 0.67f), MouseFilter = MouseFilterEnum.Ignore });
        chart = this.Add(new Control { MouseFilter = MouseFilterEnum.Ignore });
    }

    /// <summary>Draws the places as they now are.</summary>
    /// <param name="shown">What to draw.</param>
    public void Present(MapState shown)
    {
        state = shown;
        header.Text = $"You are in {Phrase(shown.Here)}. {shown.Stones.Count(stone => stone.Attuned)} of {shown.Stones.Count} waystones attuned.";
        foreach (Node old in chart.GetChildren())
        {
            chart.RemoveChild(old);
            old.QueueFree();
        }

        foreach (Location place in shown.Places.Where(places.ContainsKey))
        {
            Mark(shown, place);
        }

        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        // The boxes are drawn over the ends, so a way is simply run from middle to middle, with one turn.
        Color ink = new(GetThemeColor("brass", "Palette"), 0.9f);
        foreach ((Location from, Location to) in Roads)
        {
            Vector2 start = places[from].Middle;
            Vector2 end = places[to].Middle;
            Vector2 turn = new(start.X, (start.Y + end.Y) / 2);
            Vector2 across = new(end.X, turn.Y);
            if (Mathf.IsEqualApprox(start.Y, end.Y))
            {
                DrawLine(start, end, ink, 2);
                continue;
            }

            DrawLine(start, turn, ink, 2);
            DrawLine(turn, across, ink, 2);
            DrawLine(across, end, ink, 2);
        }
    }

    private void Mark(MapState shown, Location place)
    {
        (string name, Vector2 middle) = places[place];
        Vector2 corner = middle - (box / 2);
        bool here = place == shown.Here;

        // A box is see-through, so a solid one goes under it to hide the ways that end there.
        chart.Add(new ColorRect { Color = GetThemeColor("night", "Palette"), Position = corner + Vector2.One, Size = box - (Vector2.One * 2), MouseFilter = MouseFilterEnum.Ignore });
        PanelContainer frame = chart.Add(new PanelContainer { Name = $"{place}Box", ThemeTypeVariation = here ? "SlotSelected" : "Slot", Position = corner, MouseFilter = MouseFilterEnum.Ignore });
        frame.Size = box;
        bool stone = shown.Stones.Any(one => one.Place == place);
        bool lit = shown.Stones.Any(one => one.Place == place && one.Attuned);
        Line($"{place}Name", name, "Heading", corner + new Vector2(0, stone ? 4 : 11));
        if (stone)
        {
            Label word = Line($"{place}Stone", lit ? "Waystone attuned" : "Waystone not attuned", "Small", corner + new Vector2(0, 20));
            if (lit)
            {
                word.AddThemeColorOverride("font_color", GetThemeColor("wind", "Palette"));
            }
        }

        if (here)
        {
            // To the right of the middle, since a way going up leaves a box from there.
            Label mark = Line("Here", "You are here", "Strong", corner + new Vector2((box.X / 2) + 5, -13));
            mark.HorizontalAlignment = HorizontalAlignment.Left;
            mark.AddThemeColorOverride("font_color", GetThemeColor("good", "Palette"));
        }
    }

    private Label Line(string name, string text, string variation, Vector2 position)
    {
        Label label = chart.Add(new Label { Name = name, Text = text, ThemeTypeVariation = variation, Position = position, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore });
        label.Size = new Vector2(box.X, 12);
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
            Location.Pit => "the pit",
            _ => "the Barrow",
        };
}
