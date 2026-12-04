namespace Markwardt.PixelSidescroller;

/// <summary>The page listing every key, reached from the pause menu and the main menu's settings.</summary>
internal sealed partial class ControlsPage : Control
{
    /// <summary>Raised when the page's back button is clicked.</summary>
    public event Action? Closed;

    /// <inheritdoc />
    public override void _Ready()
    {
        Name = "ControlsPage";
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        this.Add(new PanelContainer { ThemeTypeVariation = "Frame", Position = new Vector2(40, 34), Size = new Vector2(560, 292) });
        this.Add(new Label { Text = "Controls", ThemeTypeVariation = "Title", Position = new Vector2(56, 42), Size = new Vector2(300, 20) });
        Column(
            56,
            ("Moving", [("A/D", "Move"), ("Space", "Jump, hold for higher"), ("Shift", "Sprint or gallop"), ("S", "Sneak or crouch")]),
            ("World", [("E", "Talk, enter, gather, use"), ("R", "Ride or dismount"), ("X/Z", "Use item, next item"), ("C", "Wardrobe")]));
        Column(
            238,
            ("Fighting", [("LMB", "Attack"), ("RMB", "Second move"), ("Q", "Special move"), ("V", "Heal or smoke"), ("F", "Dodge; mount attacks"), ("W/S", "Aim the bow"), ("G", "Sheathe or draw"), ("5", "Style art, when full")]),
            ("Styles", [("1-4/MMB", "Choose a style")]));
        Column(
            420,
            ("Screens", [("Tab", "Character screens"), ("B/T", "Inventory, traits"), ("J/M", "Journal, map"), ("W/S", "Choose"), ("A/D", "Change tab or choice"), ("Enter", "Select"), ("Esc", "Back")]),
            ("Game", [("Esc", "Pause"), ("F11", "Fullscreen or window")]));
        Button back = this.Add(new Button { Name = "ControlsBack", Text = "Back", ThemeTypeVariation = "Primary", Position = new Vector2(270, 297), FocusMode = FocusModeEnum.None });
        back.Size = new Vector2(100, 18);
        back.Pressed += () => Closed?.Invoke();
    }

    private void Column(float x, params (string Heading, (string Key, string Action)[] Keys)[] groups)
    {
        VBoxContainer column = this.Add(new VBoxContainer { Position = new Vector2(x, 74), Size = new Vector2(166, 214), MouseFilter = MouseFilterEnum.Ignore });
        column.AddThemeConstantOverride("separation", 5);
        foreach ((string heading, (string Key, string Action)[] keys) in groups)
        {
            column.AddChild(new Label { Text = heading, ThemeTypeVariation = "Heading" });
            foreach ((string key, string action) in keys)
            {
                column.AddChild(new KeyHint { Cap = key, Text = action, TextStyle = "Label" });
            }

            column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 5), MouseFilter = MouseFilterEnum.Ignore });
        }
    }
}
