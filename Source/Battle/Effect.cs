namespace Markwardt.PixelSidescroller;

/// <summary>A short-lived picture drawn in whole pixels.</summary>
internal sealed partial class Effect : Node2D
{
    private double age;

    /// <summary>Gets or sets what to draw.</summary>
    public EffectKind Kind { get; set; }

    /// <summary>Gets or sets the word of a <see cref="EffectKind.Text"/> effect.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Gets or sets the color of a word or of sparks.</summary>
    public Color Color { get; set; } = Colors.White;

    /// <summary>Gets how long it lasts.</summary>
    public double Duration
        => Kind switch
        {
            EffectKind.Text => 0.9,
            EffectKind.Smoke => 1.2,
            EffectKind.Target => 1.4,
            EffectKind.Heal => 0.8,
            EffectKind.Frost => 0.5,
            _ => 0.25,
        };

    /// <summary>Ages the effect, freeing it when it is over.</summary>
    /// <param name="delta">Seconds since the previous step.</param>
    public void Advance(double delta)
    {
        age += delta;
        if (age >= Duration)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        float t = (float)(age / Duration);
        switch (Kind)
        {
            case EffectKind.Text:
                Vector2 at = new(-60, -Mathf.Round(18 * t));
                DrawStringOutline(ThemeDB.FallbackFont, at, Text, HorizontalAlignment.Center, 120, 10, 4, new Color(0.09f, 0.07f, 0.09f, 1 - (t * t)));
                DrawString(ThemeDB.FallbackFont, at, Text, HorizontalAlignment.Center, 120, 10, new Color(Color, 1 - (t * t)));
                break;
            case EffectKind.Spark:
                Ring(8, 3 + (14 * t), 2, Color);
                break;
            case EffectKind.Burst:
                DrawCircle(Vector2.Zero, 6 + (20 * t), new Color(1, 0.45f, 0.1f, 0.5f * (1 - t)));
                Ring(12, 4 + (28 * t), 3, new Color(1, 0.85f, 0.3f));
                break;
            case EffectKind.Frost:
                DrawArc(Vector2.Zero, 96 * t, 0, Mathf.Tau, 48, new Color(0.75f, 0.95f, 1, 1 - t), 2);
                Ring(20, 96 * t, 3, new Color(0.9f, 1, 1, 1 - (t * 0.5f)));
                break;
            case EffectKind.Lightning:
                Bolt(t);
                break;
            case EffectKind.Heal:
                for (int i = 0; i < 7; i++)
                {
                    Vector2 mote = new(((i * 11) % 26) - 13, -8 - ((i * 7) % 30) - (20 * t));
                    DrawRect(new Rect2(mote.Round() + new Vector2(-2, 0), new Vector2(5, 1)), new Color(0.5f, 1, 0.55f, 1 - t));
                    DrawRect(new Rect2(mote.Round() + new Vector2(0, -2), new Vector2(1, 5)), new Color(0.5f, 1, 0.55f, 1 - t));
                }

                break;
            case EffectKind.Smoke:
                for (int i = 0; i < 9; i++)
                {
                    Vector2 puff = new(((i * 17) % 50) - 25, -6 - ((i * 13) % 34) - (10 * t));
                    DrawCircle((puff * (0.5f + t)).Round(), 9 + (i % 3 * 3), new Color(0.5f, 0.5f, 0.56f, 0.55f * (1 - t)));
                }

                break;
            case EffectKind.Target:
                for (int x = -60; x <= 60; x += 12)
                {
                    DrawRect(new Rect2(x - 3, -2, 6, 2), new Color(1, 0.35f, 0.25f, (int)(age * 10) % 2 == 0 ? 0.9f : 0.4f));
                }

                break;
            case EffectKind.Flash:
                DrawRect(new Rect2(-700, -500, 1400, 1000), new Color(1, 1, 1, 0.55f * (1 - t)));
                break;
        }
    }

    private void Ring(int count, float radius, float size, Color color)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 point = Vector2.FromAngle(i * Mathf.Tau / count) * radius;
            DrawRect(new Rect2(point.Round() - new Vector2(size / 2, size / 2), new Vector2(size, size)), color);
        }
    }

    private void Bolt(float t)
    {
        Vector2 from = Vector2.Zero;
        for (int i = 1; i <= 10; i++)
        {
            Vector2 to = new(i == 10 ? 0 : ((i * 37) % 17) - 8, -i * 22);
            DrawLine(from, to, new Color(0.55f, 0.75f, 1, 1 - t), 5);
            DrawLine(from, to, new Color(1, 1, 0.9f, 1 - t), 2);
            from = to;
        }

        Ring(8, 6 + (14 * t), 3, new Color(1, 1, 0.8f));
    }
}
