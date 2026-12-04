namespace Markwardt.PixelSidescroller;

/// <summary>
/// The small things moving in a level's air. They belong to the world, not the screen: walking past one leaves it
/// behind, and whatever leaves one side of the view comes back in at the other, so a handful fills any level.
/// </summary>
internal sealed partial class Ambience : Node2D
{
    private readonly Color[] leafColors = [new(0.85f, 0.55f, 0.2f), new(0.92f, 0.73f, 0.28f), new(0.7f, 0.35f, 0.18f), new(0.55f, 0.65f, 0.25f)];
    private readonly Color overcast = new(0.08f, 0.12f, 0.26f, 0.24f);
    private readonly (Color Color, float Threshold) haze = (new(0.72f, 0.8f, 0.92f, 0.22f), 0.35f);
    private double clock;

    /// <summary>Gets or sets what drifts here.</summary>
    [Export]
    public AmbienceKind Kind { get; set; }

    /// <summary>Gets or sets how heavy a shower is, or how thick the fireflies are, from 0 to 1.</summary>
    public float Strength { get; set; }

    /// <summary>Gets or sets where a shower or a firefly cannot reach, such as inside the ground.</summary>
    public Func<Vector2, bool>? Blocked { get; set; }

    /// <summary>Gets how many are in view at once.</summary>
    public int Count
        => Kind switch
        {
            AmbienceKind.Leaves => 22,
            AmbienceKind.Drips => 12,
            AmbienceKind.Rain => (int)(170 * Strength),
            AmbienceKind.Fireflies => (int)(26 * Strength),
            AmbienceKind.Snow => (int)(200 * Strength),
            AmbienceKind.Ash => (int)(110 * Strength),
            _ => 36,
        };

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        clock += delta;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        Rect2 view = GetViewport().GetCanvasTransform().AffineInverse() * GetViewportRect();
        // The sky darkens everything under it, not only the sky.
        if (Kind == AmbienceKind.Rain && Strength > 0)
        {
            DrawRect(view.Grow(2), overcast with { A = overcast.A * Strength });
        }

        // A blizzard hazes what is behind it; a flurry does not.
        if (Kind == AmbienceKind.Snow && Strength > haze.Threshold)
        {
            DrawRect(view.Grow(2), haze.Color with { A = haze.Color.A * (Strength - haze.Threshold) / (1 - haze.Threshold) });
        }

        for (int i = 0; i < Count; i++)
        {
            Rect2 speck = Speck(i, clock, view);
            if (Shows(speck))
            {
                DrawRect(speck, Shade(i, clock));
            }
        }
    }

    /// <summary>Gets where one of them is, in whole units.</summary>
    /// <param name="index">Which one.</param>
    /// <param name="time">Seconds that have passed.</param>
    /// <param name="view">The part of the world in view.</param>
    /// <returns>The area it covers.</returns>
    public Rect2 Speck(int index, double time, Rect2 view)
    {
        float t = (float)time;
        float homeX = Scatter(index, 1) * view.Size.X;
        float homeY = Scatter(index, 2) * view.Size.Y;
        float pace = 0.6f + (Scatter(index, 3) * 0.8f);
        float phase = Scatter(index, 4) * Mathf.Tau;
        Vector2 at;
        Vector2 size;
        switch (Kind)
        {
            case AmbienceKind.Leaves:
                at = new Vector2(homeX - (14 * pace * t) + (Mathf.Sin((t * 1.7f * pace) + phase) * 9), homeY + (17 * pace * t));
                // Turning over as it falls.
                size = Mathf.Sin((t * 5 * pace) + phase) > 0 ? new Vector2(3, 2) : new Vector2(2, 3);
                break;
            case AmbienceKind.Drips:
                // Each hangs, lets go and gathers speed.
                float fall = Mathf.PosMod((t * pace * 0.35f) + Scatter(index, 5), 1);
                at = new Vector2(homeX, view.Size.Y * fall * fall * 1.1f);
                size = new Vector2(1, 1 + Mathf.Floor(fall * 4));
                return new Rect2(new Vector2(view.Position.X + Mathf.PosMod(at.X - view.Position.X, view.Size.X), view.Position.Y + at.Y).Floor(), size);
            case AmbienceKind.Rain:
                at = new Vector2(homeX - (45 * t), homeY + (270 * (0.85f + (pace * 0.15f)) * t));
                size = new Vector2(1, Scatter(index, 6) > 0.5f ? 5 : 3);
                break;
            case AmbienceKind.Fireflies:
                // Each wanders about a spot of its own in the lower part of the view.
                at = new Vector2(
                    homeX + (Mathf.Sin((t * 0.5f * pace) + phase) * 18) - (3 * pace * t),
                    (view.Size.Y * (0.55f + (Scatter(index, 2) * 0.3f))) + (Mathf.Sin((t * 0.9f * pace) + (phase * 2)) * 9));
                size = new Vector2(2, 2);
                break;
            case AmbienceKind.Snow:
                // Flakes slant on the wind and sway, the nearer ones larger and quicker.
                bool near = Scatter(index, 6) > 0.6f;
                at = new Vector2(homeX - ((near ? 34 : 22) * t) + (Mathf.Sin((t * 1.4f * pace) + phase) * 7), homeY + ((near ? 52 : 30) * (0.8f + (pace * 0.25f)) * t));
                size = near ? new Vector2(2, 2) : Vector2.One;
                break;
            case AmbienceKind.Ash:
                // Most is ash sifting down; every sixth is a cinder carried up on the heat.
                bool cinder = Cinder(index);
                at = cinder
                    ? new Vector2(homeX + (Mathf.Sin((t * 2.1f * pace) + phase) * 6), homeY - (26 * pace * t))
                    : new Vector2(homeX - (8 * pace * t) + (Mathf.Sin((t * 0.9f * pace) + phase) * 10), homeY + (13 * pace * t));
                size = !cinder && Scatter(index, 6) > 0.7f ? new Vector2(2, 2) : Vector2.One;
                break;
            default:
                at = new Vector2(homeX + (Mathf.Sin((t * 0.8f * pace) + phase) * 12), homeY - (9 * pace * t));
                size = Scatter(index, 6) > 0.75f ? new Vector2(2, 2) : Vector2.One;
                break;
        }

        Vector2 wrapped = new(Mathf.PosMod(at.X - view.Position.X, view.Size.X), Mathf.PosMod(at.Y - view.Position.Y, view.Size.Y));
        return new Rect2((view.Position + wrapped).Floor(), size);
    }

    /// <summary>Gets whether one of them is to be drawn: it is not once its lower end is somewhere blocked.</summary>
    /// <param name="speck">The area it covers.</param>
    /// <returns>Whether it shows.</returns>
    public bool Shows(Rect2 speck) => Blocked?.Invoke(speck.End) != true;

    private Color Shade(int index, double time)
        => Kind switch
        {
            AmbienceKind.Leaves => leafColors[index % leafColors.Length],
            AmbienceKind.Drips => new Color(0.65f, 0.82f, 1, 0.7f),
            AmbienceKind.Rain => new Color(0.75f, 0.85f, 1, 0.55f),
            AmbienceKind.Snow => new Color(0.95f, 0.98f, 1, 0.9f),
            AmbienceKind.Ash => Cinder(index) ? new Color(1, 0.55f, 0.16f, 0.95f) : new Color(0.72f, 0.69f, 0.68f, 0.75f),

            // On or off, never fading, as a light a couple of pixels wide would be.
            AmbienceKind.Fireflies => new Color(0.85f, 1, 0.45f, Mathf.Sin(((float)time * 1.9f) + (index * 2.3f)) > -0.2f ? 0.95f : 0),
            _ => new Color(0.45f, 0.95f, 0.82f, 0.25f + (0.5f * Mathf.Abs(Mathf.Sin(((float)time * 1.3f) + (index * 1.7f))))),
        };

    private bool Cinder(int index) => index % 6 == 0;

    // The same scattering every time, without a random generator to keep.
    private float Scatter(int index, int salt) => Mathf.PosMod(Mathf.Sin((index * 12.9898f) + (salt * 78.233f)) * 43758.547f, 1);
}
