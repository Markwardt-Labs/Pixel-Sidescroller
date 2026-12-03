namespace Markwardt.PixelSidescroller;

/// <summary>The words over the dark while a defeated player is brought back.</summary>
internal sealed partial class DefeatScreen : Control
{
    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        this.Add(new ColorRect { Color = new Color(0.16f, 0.03f, 0.05f, 0.5f), Position = new Vector2(0, 142), Size = new Vector2(640, 72), MouseFilter = MouseFilterEnum.Ignore });
        foreach (float y in new[] { 142f, 213.34f })
        {
            this.Add(new ColorRect { Color = new Color(0.75f, 0.35f, 0.3f, 0.8f), Position = new Vector2(0, y), Size = new Vector2(640, 0.67f), MouseFilter = MouseFilterEnum.Ignore });
        }

        this.Add(new Label { Text = "You were defeated", ThemeTypeVariation = "Banner", Position = new Vector2(0, 148), Size = new Vector2(640, 36), HorizontalAlignment = HorizontalAlignment.Center });
        this.Add(new Label { Text = "Returning to the last safe place", ThemeTypeVariation = "Overlay", Position = new Vector2(0, 190), Size = new Vector2(640, 14), HorizontalAlignment = HorizontalAlignment.Center });
    }
}
