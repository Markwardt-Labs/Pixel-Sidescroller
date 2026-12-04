namespace Markwardt.PixelSidescroller;

/// <summary>A sheet of ice over level ground, on which feet find little to push against. Placed at its left end.</summary>
internal sealed partial class IcePatch : Node2D
{
    private readonly float depth = 6;

    /// <summary>Gets or sets how far it reaches to the right, in pixels.</summary>
    [Export]
    public float Width { get; set; } = 96;

    /// <summary>Gets whether feet stand on it.</summary>
    /// <param name="feet">Where they are.</param>
    /// <returns>Whether they are on the ice.</returns>
    public bool Covers(Vector2 feet) => feet.X >= Position.X && feet.X <= Position.X + Width && Mathf.Abs(feet.Y - Position.Y) <= depth;
}
