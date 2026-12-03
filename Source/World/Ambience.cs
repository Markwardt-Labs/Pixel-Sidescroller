namespace Markwardt.PixelSidescroller;

/// <summary>
/// The small things moving in a level's air. They belong to the world, not the screen: walking past one leaves it
/// behind, and whatever leaves one side of the view comes back in at the other, so a handful fills any level.
/// </summary>
internal sealed partial class Ambience : Node2D
{
    private readonly Color[] leafColors = [new(0.85f, 0.55f, 0.2f), new(0.92f, 0.73f, 0.28f), new(0.7f, 0.35f, 0.18f), new(0.55f, 0.65f, 0.25f)];
    private double clock;

    /// <summary>Gets or sets what drifts here.</summary>
    [Export]
    public AmbienceKind Kind { get; set; }

    /// <summary>Gets how many are in view at once.</summary>
    public int Count
        => Kind switch
        {
            AmbienceKind.Leaves => 22,
            AmbienceKind.Drips => 12,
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
        for (int i = 0; i < Count; i++)
        {
            DrawRect(Speck(i, clock, view), Shade(i, clock));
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
            default:
                at = new Vector2(homeX + (Mathf.Sin((t * 0.8f * pace) + phase) * 12), homeY - (9 * pace * t));
                size = Scatter(index, 6) > 0.75f ? new Vector2(2, 2) : Vector2.One;
                break;
        }

        Vector2 wrapped = new(Mathf.PosMod(at.X - view.Position.X, view.Size.X), Mathf.PosMod(at.Y - view.Position.Y, view.Size.Y));
        return new Rect2((view.Position + wrapped).Floor(), size);
    }

    private Color Shade(int index, double time)
        => Kind switch
        {
            AmbienceKind.Leaves => leafColors[index % leafColors.Length],
            AmbienceKind.Drips => new Color(0.65f, 0.82f, 1, 0.7f),
            _ => new Color(0.45f, 0.95f, 0.82f, 0.25f + (0.5f * Mathf.Abs(Mathf.Sin(((float)time * 1.3f) + (index * 1.7f))))),
        };

    // The same scattering every time, without a random generator to keep.
    private float Scatter(int index, int salt) => Mathf.PosMod(Mathf.Sin((index * 12.9898f) + (salt * 78.233f)) * 43758.547f, 1);
}
