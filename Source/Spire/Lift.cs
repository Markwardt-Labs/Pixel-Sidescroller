namespace Markwardt.PixelSidescroller;

/// <summary>
/// A hanging platform that goes up and down by turns, waiting at each end. It keeps time by the clock it is given,
/// so that every machine sees it in the same place. Placed at the middle of its top, at the bottom of its way.
/// </summary>
internal sealed partial class Lift : AnimatableBody2D
{
    private readonly double wait = 2;
    private readonly float speed = 64;
    private float? floor;

    /// <summary>Gets or sets how far up it goes, in pixels.</summary>
    [Export]
    public float Rise { get; set; } = 192;

    /// <summary>Gets or sets how far into its turn it starts, in seconds.</summary>
    [Export]
    public double Delay { get; set; }

    /// <summary>Gets the seconds one full turn takes.</summary>
    public double Period => (wait + (Rise / speed)) * 2;

    /// <inheritdoc />
    public override void _Ready()
        => floor ??= Position.Y;

    /// <summary>Gets how far above the bottom of its way it is at a time.</summary>
    /// <param name="clock">The time in seconds.</param>
    /// <returns>The height in pixels.</returns>
    public float HeightAt(double clock)
    {
        double travel = Rise / speed;
        double at = (clock + Delay) % Period;
        return at < wait ? 0
            : at < wait + travel ? (float)(at - wait) * speed
            : at < (wait * 2) + travel ? Rise
            : Rise - ((float)(at - ((wait * 2) + travel)) * speed);
    }

    /// <summary>Puts it where it belongs at a time.</summary>
    /// <param name="clock">The time in seconds.</param>
    public void Keep(double clock)
    {
        floor ??= Position.Y;
        Position = new Vector2(Position.X, floor.Value - Mathf.Round(HeightAt(clock)));
    }

    /// <inheritdoc />
    public override void _Process(double delta)
        => QueueRedraw();

    // The chains it hangs by run up out of sight.
    /// <inheritdoc />
    public override void _Draw()
    {
        float length = Position.Y - ((floor ?? Position.Y) - Rise - 40);
        foreach (float x in new[] { -40f, 38f })
        {
            for (int y = 4; y < length; y += 4)
            {
                DrawRect(new Rect2(x, -y, 2, 3), new Color(0.2f, 0.21f, 0.25f));
                DrawRect(new Rect2(x, -y, 1, 2), new Color(0.46f, 0.49f, 0.55f));
            }
        }
    }
}
