namespace Markwardt.PixelSidescroller;

/// <summary>
/// A small button showing a mark instead of words. The mark is drawn about the button's middle, since a text glyph
/// is placed by its font's line and spacing and lands off centre.
/// </summary>
internal sealed partial class IconButton : Button
{
    private readonly float weight = 0.9f;

    // A smoothed line's soft edge is a fixed width in the units drawn in, so the mark is drawn in finer ones.
    private readonly float fineness = 4;

    /// <summary>Creates a button in the arrow style, which the keys never focus.</summary>
    public IconButton()
    {
        ThemeTypeVariation = "Arrow";
        FocusMode = FocusModeEnum.None;
    }

    /// <summary>Gets the mark shown.</summary>
    public ButtonIcon Mark { get; init; }

    /// <summary>Gets the lines making up the mark at the button's present size, in its own coordinates.</summary>
    public IReadOnlyList<Vector2[]> Strokes
    {
        get
        {
            Vector2 middle = Size / 2;

            // A stroked chevron's point reaches further than its ends, so it is set back to even out what is seen.
            float back = weight * 0.07f;
            Vector2[][] shape = Mark switch
            {
                ButtonIcon.Previous => [[new(1.25f + back, -2.5f), new(-1.25f + back, 0), new(1.25f + back, 2.5f)]],
                ButtonIcon.Next => [[new(-1.25f - back, -2.5f), new(1.25f - back, 0), new(-1.25f - back, 2.5f)]],
                _ => [[new(-2, -2), new(2, 2)], [new(-2, 2), new(2, -2)]],
            };
            return [.. shape.Select(line => line.Select(point => middle + point).ToArray())];
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        // The mark takes the colors the theme would have given words.
        Color ink = GetThemeColor(GetDrawMode() switch
        {
            DrawMode.Pressed => "font_pressed_color",
            DrawMode.Hover => "font_hover_color",
            DrawMode.HoverPressed => "font_hover_pressed_color",
            DrawMode.Disabled => "font_disabled_color",
            _ => "font_color",
        });
        DrawSetTransform(Vector2.Zero, 0, Vector2.One / fineness);
        foreach (Vector2[] line in Strokes)
        {
            DrawPolyline([.. line.Select(point => point * fineness)], ink, weight * fineness, true);
        }
    }
}
