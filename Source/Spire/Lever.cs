namespace Markwardt.PixelSidescroller;

/// <summary>
/// A lever worked by hand. It stays where it is put, and every lever of the same <see cref="Link"/> moves with it, so
/// that what one opens can be shut or opened from the far side too. Placed at its foot.
/// </summary>
internal sealed partial class Lever : Node2D
{
    private readonly float reachX = 18;
    private readonly float reachY = 24;

    /// <summary>Gets or sets what it works.</summary>
    [Export]
    public string Link { get; set; } = string.Empty;

    /// <summary>Gets whether it has been thrown over.</summary>
    public bool Thrown { get; private set; }

    /// <summary>Gets whether it can be worked from a position.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether the player stands by it.</returns>
    public bool Reaches(Vector2 feet) => Mathf.Abs(feet.X - Position.X) <= reachX && Mathf.Abs(feet.Y - Position.Y) <= reachY;

    /// <summary>Puts it one way or the other.</summary>
    /// <param name="thrown">Whether it is thrown over.</param>
    public void Set(bool thrown)
    {
        Thrown = thrown;
        if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D sprite)
        {
            sprite.Frame = thrown ? 1 : 0;
        }
    }
}
