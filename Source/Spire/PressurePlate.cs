namespace Markwardt.PixelSidescroller;

/// <summary>A flagstone that gives under a weight and holds what it works only while the weight stays. Placed at its middle.</summary>
internal sealed partial class PressurePlate : Node2D
{
    private readonly float half = 18;
    private readonly float depth = 4;

    /// <summary>Gets or sets what it works.</summary>
    [Export]
    public string Link { get; set; } = string.Empty;

    /// <summary>Gets whether something is on it.</summary>
    public bool Pressed { get; private set; }

    /// <summary>Gets whether something standing somewhere is on it.</summary>
    /// <param name="feet">The bottom middle of what stands there.</param>
    /// <returns>Whether it bears down on the plate.</returns>
    public bool Bears(Vector2 feet) => Mathf.Abs(feet.X - Position.X) <= half && Mathf.Abs(feet.Y - Position.Y) <= depth;

    /// <summary>Puts a weight on it or takes it off.</summary>
    /// <param name="pressed">Whether something is on it.</param>
    /// <returns>Whether that has changed.</returns>
    public bool Set(bool pressed)
    {
        if (Pressed == pressed)
        {
            return false;
        }

        Pressed = pressed;
        if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D sprite)
        {
            sprite.Frame = pressed ? 1 : 0;
        }

        return true;
    }
}
