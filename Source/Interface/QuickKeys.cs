namespace Markwardt.PixelSidescroller;

/// <summary>The keys that work anywhere, listed in the corner.</summary>
internal sealed partial class QuickKeys : GridContainer
{
    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Columns = 3;
        AddThemeConstantOverride("h_separation", 3);
        AddThemeConstantOverride("v_separation", 3);
        foreach ((string key, string action) in new[] { ("R", "Ride"), ("G", "Sheathe"), ("Tab", "Character"), ("B", "Inventory"), ("C", "Wardrobe"), ("Esc", "Menu") })
        {
            PanelContainer pill = this.Add(new PanelContainer { ThemeTypeVariation = "Pill", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.Fill });
            pill.AddChild(new KeyHint { Cap = key, Text = action });
        }
    }
}
