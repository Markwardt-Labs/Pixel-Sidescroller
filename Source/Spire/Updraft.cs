namespace Markwardt.PixelSidescroller;

/// <summary>
/// A column of rising air that carries whoever steps into it to its top. One with a <see cref="Link"/> blows only
/// while that is raised. Placed at the middle of its foot.
/// </summary>
internal sealed partial class Updraft : Node2D
{
    private readonly int streaks = 22;
    private readonly float rise = 90;
    private double age;

    /// <summary>Gets or sets what sets it blowing; empty for one that always does.</summary>
    [Export]
    public string Link { get; set; } = string.Empty;

    /// <summary>Gets or sets how wide the column is, in pixels.</summary>
    [Export]
    public float Width { get; set; } = 64;

    /// <summary>Gets or sets how high it reaches, in pixels.</summary>
    [Export]
    public float Height { get; set; } = 224;

    /// <summary>Gets or sets whether it is blowing.</summary>
    public bool Blowing { get; set; } = true;

    /// <summary>Gets the space it fills.</summary>
    public Rect2 Column => new(Position.X - (Width / 2), Position.Y - Height, Width, Height);

    /// <summary>Gets whether someone's feet are in the rising air.</summary>
    /// <param name="feet">Where they are.</param>
    /// <returns>Whether it is carrying them.</returns>
    public bool Carries(Vector2 feet)
        => Blowing && Mathf.Abs(feet.X - Position.X) <= Width / 2 && feet.Y <= Position.Y + 2 && feet.Y >= Position.Y - Height;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        age += delta;
        QueueRedraw();
    }

    // Whole pixels only: short strokes climbing the column, thinning out toward its top.
    /// <inheritdoc />
    public override void _Draw()
    {
        // Even when still, the vent in the floor shows where the wind would come from.
        for (float x = -Width / 2; x < Width / 2; x += 8)
        {
            DrawRect(new Rect2(x + 1, -3, 6, 3), new Color(0.08f, 0.08f, 0.1f));
            DrawRect(new Rect2(x + 2, -3, 4, 1), new Color(0.4f, 0.42f, 0.5f));
        }

        if (!Blowing)
        {
            return;
        }

        int span = Math.Max((int)Height - 12, 1);
        for (int i = 0; i < streaks; i++)
        {
            int x = (int)(-Width / 2) + 3 + ((i * 29) % Math.Max((int)Width - 6, 1));
            int climbed = (int)(((age * rise * (1 + ((i % 3) * 0.35))) + (i * 53)) % span);
            float fade = 1 - (climbed / (float)span);
            DrawRect(new Rect2(x, -8 - climbed, 1, 5 + (i % 4)), new Color(0.82f, 0.93f, 1, 0.15f + (0.45f * fade)));
        }
    }
}
