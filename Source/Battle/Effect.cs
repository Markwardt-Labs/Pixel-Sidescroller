namespace Markwardt.PixelSidescroller;

/// <summary>A short-lived picture. Everything but its words is drawn as whole art pixels, as the screen has finer ones.</summary>
internal sealed partial class Effect : Node2D
{
    // Placed by hand: positions worked out from the index fall into rows and streaks.
    private readonly Vector2[] sparkles = [new(-11, -10), new(9, -14), new(-3, -22), new(12, -27), new(-13, -29), new(3, -35), new(1, -6)];
    private readonly Vector2[] billows = [new(0, -16), new(-18, -9), new(18, -10), new(-11, -27), new(12, -29), new(-27, -17), new(27, -19), new(1, -37), new(2, -7)];
    private readonly int[] kinks = [0, 7, -3, 6, -8, 2, -6, 8, -4, 5, 0];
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
            EffectKind.Dust => 0.35,
            EffectKind.Poof => 0.6,
            EffectKind.Shards => 0.55,
            EffectKind.Blast => 0.7,
            EffectKind.Whirl => 0.22,
            EffectKind.Swell => 0.9,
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
                Font font = ThemeDB.GetProjectTheme().GetFont("font", "Strong");
                Vector2 at = new(-60, -18 * t);
                DrawStringOutline(font, at, Text, HorizontalAlignment.Center, 120, 10, 3, new Color(0.06f, 0.04f, 0.07f, 1 - (t * t)));
                DrawString(font, at, Text, HorizontalAlignment.Center, 120, 10, new Color(Color, 1 - (t * t)));
                break;
            case EffectKind.Spark:
                Ring(8, 3 + (14 * t), 2, Color);
                break;
            case EffectKind.Burst:
                Disc(Vector2.Zero, 6 + (20 * t), new Color(1, 0.45f, 0.1f, 0.5f * (1 - t)));
                Ring(12, 4 + (28 * t), 3, new Color(1, 0.85f, 0.3f));
                break;
            case EffectKind.Frost:
                Circle(96 * t, 2, new Color(0.75f, 0.95f, 1, 1 - t));
                Ring(20, 96 * t, 3, new Color(0.9f, 1, 1, 1 - (t * 0.5f)));
                break;
            case EffectKind.Lightning:
                Bolt(t);
                break;
            case EffectKind.Heal:
                foreach (Vector2 sparkle in sparkles)
                {
                    Vector2 mote = sparkle + new Vector2(0, -20 * t);
                    DrawRect(new Rect2(mote.Round() + new Vector2(-2, 0), new Vector2(5, 1)), new Color(0.5f, 1, 0.55f, 1 - t));
                    DrawRect(new Rect2(mote.Round() + new Vector2(0, -2), new Vector2(1, 5)), new Color(0.5f, 1, 0.55f, 1 - t));
                }

                break;
            case EffectKind.Smoke:
                // The cloud swells about its own middle and drifts up.
                for (int i = 0; i < billows.Length; i++)
                {
                    Vector2 middle = new(0, -20);
                    Vector2 puff = middle + ((billows[i] - middle) * (0.6f + t)) + new Vector2(0, -10 * t);
                    Disc(puff.Round(), 11 + (i % 3 * 2), new Color(0.5f, 0.5f, 0.56f, 0.55f * (1 - (t * t))));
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
            case EffectKind.Dust:
                for (int i = 0; i < 6; i++)
                {
                    float side = i % 2 == 0 ? -1 : 1;
                    Vector2 puff = new(side * (3 + (i * 2) + (9 * t)), -2 - (i % 3) - (4 * t));
                    Disc(puff.Round(), 3 - (2 * t), new Color(0.86f, 0.8f, 0.66f, 0.8f * (1 - t)));
                }

                break;
            case EffectKind.Poof:
                for (int i = 0; i < 8; i++)
                {
                    Vector2 puff = Vector2.FromAngle(i * Mathf.Tau / 8) * (4 + (18 * t));
                    Disc(puff.Round(), 6 * (1 - t), new Color(0.78f, 0.76f, 0.8f, 0.85f * (1 - t)));
                }

                // Scraps thrown up and falling back.
                for (int i = 0; i < 7; i++)
                {
                    Dot(new Vector2((((i * 29) % 41) - 20) * 1.6f * t, (-(30 + ((i * 13) % 22)) * t) + (62 * t * t)), 2, new Color(Color, 1 - (t * t)));
                }

                break;
            case EffectKind.Shards:
                for (int i = 0; i < 11; i++)
                {
                    Vector2 flight = new((((i * 37) % 53) - 26) * 1.5f * t, (-(24 + ((i * 17) % 31)) * t) + (58 * t * t));
                    Dot(flight, 2 + (i % 4 == 0 ? 1 : 0), new Color(i % 3 == 0 ? Color.Lightened(0.35f) : Color, 1 - (t * t * t)));
                }

                break;
            case EffectKind.Blast:
                Explosion(t);
                break;
            case EffectKind.Whirl:
                Sweep(t);
                break;
            case EffectKind.Swell:
                // The reach of it stays marked while a heart beats ever faster inside.
                Color hot = (int)(t * t * 14) % 2 == 0 ? new Color(1, 0.9f, 0.3f) : new Color(1, 0.4f, 0.2f);
                Circle(52, 2, new Color(hot, 0.8f));
                Disc(Vector2.Zero, 4 + (10 * t), new Color(hot, 0.65f));
                Circle(52 * (1 - t), 1, hot);
                break;
        }
    }

    // Two bright arcs on a flat ring about the waist, each chasing its own tail as the ring widens.
    private void Sweep(float t)
    {
        float wide = 34 + (22 * t);
        float deep = 9 + (4 * t);
        foreach (float start in new[] { 0f, Mathf.Pi })
        {
            for (int i = 0; i < 44; i++)
            {
                float along = i / 44f;
                float angle = start + (t * 4.5f) + (along * 2.4f);
                Vector2 at = new(Mathf.Cos(angle) * wide, -24 + (Mathf.Sin(angle) * deep));
                Dot(at, along > 0.55f ? 3 : 2, new Color(along > 0.8f ? new Color(1, 1, 0.92f) : new Color(0.8f, 0.9f, 1), (0.2f + (0.8f * along)) * (1 - (t * t))));
            }
        }
    }

    // The fireball swells and burns out, and its smoke rolls up after it among flying embers.
    private void Explosion(float t)
    {
        float swell = Math.Min(t / 0.3f, 1);
        float burn = 1 - Math.Clamp((t - 0.3f) / 0.35f, 0, 1);
        for (int i = 0; i < billows.Length; i++)
        {
            Vector2 middle = new(0, -14);
            Vector2 puff = ((billows[i] - middle) * (0.5f + (0.8f * swell))) + new Vector2(0, -22 * t);
            Disc(puff.Round(), (8 + (i % 3 * 2)) * (1 - (t * 0.4f)), new Color(0.26f, 0.22f, 0.24f, 0.9f * (1 - t)));
        }

        if (burn > 0)
        {
            float radius = (12 + (24 * swell)) * (0.5f + (0.5f * burn));
            Color flame = new(0.88f, 0.28f, 0.08f, burn);
            for (int i = 0; i < 7; i++)
            {
                Disc((Vector2.FromAngle((i * Mathf.Tau / 7) + 0.4f) * radius * 0.8f).Round(), radius * (0.28f + (i % 3 * 0.07f)), flame);
            }

            Disc(Vector2.Zero, radius, flame);
            Disc(Vector2.Zero, radius * 0.7f, new Color(1, 0.68f, 0.14f, burn));
            Disc(Vector2.Zero, radius * 0.38f, new Color(1, 0.97f, 0.8f, burn));
        }

        for (int i = 0; i < 14; i++)
        {
            Vector2 flight = Vector2.FromAngle((i * Mathf.Tau / 14) + 0.3f) * (12 + (40 * t * (1 + (i % 3 * 0.25f))));
            Dot(flight + new Vector2(0, 30 * t * t), 2, new Color(1, 0.8f, 0.3f, 1 - t));
        }
    }

    private void Ring(int count, float radius, int size, Color color)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 point = Vector2.FromAngle(i * Mathf.Tau / count) * radius;
            Dot(point, size, color);
        }
    }

    private void Bolt(float t)
    {
        Vector2 from = Vector2.Zero;
        for (int i = 1; i <= 10; i++)
        {
            Vector2 to = new(kinks[i], -i * 22);
            Stroke(from, to, 5, new Color(0.55f, 0.75f, 1, 1 - t));
            Stroke(from, to, 2, new Color(1, 1, 0.9f, 1 - t));
            from = to;
        }

        Ring(8, 6 + (14 * t), 3, new Color(1, 1, 0.8f));
    }

    private void Dot(Vector2 at, int size, Color color) => DrawRect(new Rect2(at.Round() - (Vector2.One * (size / 2)), Vector2.One * size), color);

    private void Disc(Vector2 center, float radius, Color color)
    {
        int reach = Mathf.RoundToInt(radius);
        for (int y = -reach; y < reach; y++)
        {
            float half = Mathf.Round(Mathf.Sqrt(Math.Max((radius * radius) - ((y + 0.5f) * (y + 0.5f)), 0)));
            DrawRect(new Rect2(center + new Vector2(-half, y), new Vector2(half * 2, 1)), color);
        }
    }

    private void Circle(float radius, int size, Color color)
    {
        // Each pixel once, so that a faint ring is equally faint all the way round.
        HashSet<Vector2> pixels = [];
        int steps = Mathf.CeilToInt(Mathf.Tau * radius);
        for (int i = 0; i < steps; i++)
        {
            pixels.Add((Vector2.FromAngle(i * Mathf.Tau / steps) * radius / size).Round() * size);
        }

        foreach (Vector2 pixel in pixels)
        {
            Dot(pixel, size, color);
        }
    }

    private void Stroke(Vector2 from, Vector2 to, int width, Color color)
    {
        int steps = Mathf.CeilToInt(from.DistanceTo(to) / width);
        for (int i = 0; i < steps; i++)
        {
            Dot(from.Lerp(to, (float)i / steps), width, color);
        }
    }
}
