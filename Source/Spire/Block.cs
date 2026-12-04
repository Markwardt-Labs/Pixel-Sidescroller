namespace Markwardt.PixelSidescroller;

/// <summary>
/// A block of dressed stone that whoever walks into it pushes along, between <see cref="Minimum"/> and
/// <see cref="Maximum"/>. It is solid, to stand on as much as to weigh a plate down. Placed at the middle of its foot.
/// </summary>
internal sealed partial class Block : Node2D
{
    private readonly float speed = 40;
    private float? home;

    /// <summary>Gets or sets the leftmost its middle can be pushed to.</summary>
    [Export]
    public float Minimum { get; set; }

    /// <summary>Gets or sets the rightmost its middle can be pushed to.</summary>
    [Export]
    public float Maximum { get; set; }

    /// <summary>Gets half its width, which is also half its height.</summary>
    public float Half { get; } = 16;

    /// <summary>Gets the space it fills.</summary>
    public Rect2 Space => new(Position.X - Half, Position.Y - (Half * 2), Half * 2, Half * 2);

    /// <inheritdoc />
    public override void _Ready()
        => home ??= Position.X;

    /// <summary>Gets whether someone walking one way is against the side they would push on.</summary>
    /// <param name="body">The space they take up.</param>
    /// <param name="direction">Which way they walk: -1 left or 1 right.</param>
    /// <returns>Whether they are shoving it.</returns>
    public bool PushedBy(Rect2 body, int direction)
    {
        float gap = direction > 0 ? Space.Position.X - body.End.X : body.Position.X - Space.End.X;
        return direction != 0 && Mathf.Abs(body.End.Y - Position.Y) <= 4 && gap is >= -4 and <= 3;
    }

    /// <summary>Gets where a push would take it.</summary>
    /// <param name="direction">Which way: -1 left or 1 right.</param>
    /// <param name="delta">Seconds of pushing.</param>
    /// <returns>The horizontal position of its middle, within its ends.</returns>
    public float Toward(int direction, double delta) => Mathf.Clamp(Position.X + (Math.Sign(direction) * speed * (float)delta), Minimum, Maximum);

    /// <summary>Puts it somewhere along its way.</summary>
    /// <param name="x">Where its middle goes, kept within its ends.</param>
    public void Slide(float x)
    {
        home ??= Position.X;
        if (float.IsFinite(x))
        {
            Position = new Vector2(Mathf.Clamp(x, Minimum, Maximum), Position.Y);
        }
    }

    /// <summary>Puts it back where it was placed.</summary>
    public void Restore()
    {
        home ??= Position.X;
        Position = new Vector2(home.Value, Position.Y);
        ResetPhysicsInterpolation();
    }
}
