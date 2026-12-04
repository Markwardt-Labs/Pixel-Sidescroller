namespace Markwardt.PixelSidescroller;

/// <summary>A captioned bar with its reading, which leaves a pale trail behind what was just lost.</summary>
internal sealed partial class Meter : Control
{
    private readonly StyleBoxFlat well = new() { BgColor = new Color(0.04f, 0.03f, 0.06f, 0.9f), AntiAliasingSize = 0.35f };
    private readonly StyleBoxFlat fill = new() { AntiAliasingSize = 0.35f };
    private readonly Label name = new() { ThemeTypeVariation = "Small", Position = new Vector2(0, 1), Size = new Vector2(14, 10) };
    private readonly Label reading = new() { ThemeTypeVariation = "Figure", HorizontalAlignment = HorizontalAlignment.Center, };
    private readonly float trailPerSecond = 0.55f;
    private float inset;
    private float share = 1;
    private float trail = 1;

    /// <summary>Creates a full bar.</summary>
    public Meter()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(138, 9);
        foreach (StyleBoxFlat box in new[] { well, fill })
        {
            box.SetCornerRadiusAll(3);
        }

        AddChild(name);
        AddChild(reading);
    }

    /// <summary>Gets or sets the short name before the bar.</summary>
    public string Caption
    {
        get => name.Text;
        set => name.Text = value;
    }

    /// <summary>Gets or sets the name of the theme's palette color that fills the bar.</summary>
    public string Tone { get; set; } = "health";

    /// <summary>Gets or sets whether what drains from the bar leaves a trail, as suits what can be lost.</summary>
    public bool Trailing { get; set; } = true;

    /// <summary>Gets the reading shown over the bar.</summary>
    public string Reading => reading.Text;

    /// <summary>Gets how full the bar is, from 0 to 1.</summary>
    public float Share => share;

    /// <summary>Sets what the bar shows.</summary>
    /// <param name="value">The amount left.</param>
    /// <param name="max">The most there can be.</param>
    /// <param name="note">What to write on the bar in place of the figures.</param>
    public void Measure(float value, float max, string? note = null)
    {
        share = max > 0 ? Math.Clamp(value / max, 0, 1) : 0;
        trail = Trailing ? Math.Max(trail, share) : share;
        reading.Text = note ?? $"{Mathf.CeilToInt(Math.Max(value, 0))} / {Mathf.RoundToInt(max)}";
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        // A bar with no caption takes the whole width.
        inset = Caption.Length > 0 ? 16 : 0;
        reading.Position = new Vector2(inset, 1);
        reading.Size = new Vector2(CustomMinimumSize.X - inset, 10);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (trail > share)
        {
            trail = Math.Max(trail - (trailPerSecond * (float)delta), share);
            QueueRedraw();
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        Rect2 track = new(inset, 0, Size.X - inset, Size.Y);
        DrawStyleBox(well, track);
        Rect2 inside = track.Grow(-1);
        if (trail > share)
        {
            Fill(inside, trail, new Color(1, 0.93f, 0.82f, 0.75f));
        }

        Color color = GetThemeColor(Tone, "Palette");
        Fill(inside, share, color);
        if (share > 0)
        {
            DrawRect(new Rect2(inside.Position + new Vector2(1, 0.34f), new Vector2(Math.Max((inside.Size.X * share) - 2, 0), 1.33f)), new Color(color.Lightened(0.45f), 0.7f));
        }
    }

    private void Fill(Rect2 inside, float amount, Color color)
    {
        if (amount <= 0)
        {
            return;
        }

        fill.BgColor = color;
        DrawStyleBox(fill, new Rect2(inside.Position, new Vector2(inside.Size.X * amount, inside.Size.Y)));
    }
}
