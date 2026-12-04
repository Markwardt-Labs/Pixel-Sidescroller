namespace Markwardt.PixelSidescroller;

/// <summary>
/// A stretch of black water over level ground, which has to be waded: no sprinting through it, and little leaping out
/// of it. Placed at its left end.
/// </summary>
internal sealed partial class BogPatch : Node2D
{
    private readonly float depth = 6;
    private readonly double framesPerSecond = 3;
    private readonly int frames = 4;
    private readonly int frameHeight = 10;
    private readonly Color scum = new(0.5f, 0.56f, 0.25f);
    private readonly Color water = new(0.2f, 0.27f, 0.11f);
    private double age;

    /// <summary>Gets or sets how far it reaches to the right, in pixels.</summary>
    [Export]
    public float Width { get; set; } = 96;

    /// <summary>Gets whether feet stand in it.</summary>
    /// <param name="feet">Where they are.</param>
    /// <returns>Whether they are in the water.</returns>
    public bool Covers(Vector2 feet) => feet.X >= Position.X && feet.X <= Position.X + Width && Mathf.Abs(feet.Y - Position.Y) <= depth;

    // The water shallows away at either end, so that it does not stop short like a plank.
    /// <inheritdoc />
    public override void _Draw()
    {
        for (int step = 0; step < 3; step++)
        {
            float reach = 8 - (step * 3);
            float top = -2 + step;
            DrawRect(new Rect2(-reach, top, reach, 1), step == 0 ? scum : water);
            DrawRect(new Rect2(Width, top, reach, 1), step == 0 ? scum : water);
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        age += delta;
        if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D water)
        {
            water.RegionRect = new Rect2(0, frameHeight * ((int)(age * framesPerSecond) % frames), Width, frameHeight);
        }
    }
}
