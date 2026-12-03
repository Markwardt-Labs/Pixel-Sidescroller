namespace Markwardt.PixelSidescroller;

/// <summary>A bed of soil the player can plant in.</summary>
internal sealed partial class GardenBed : Marker2D
{
    /// <summary>Gets or sets what saved games remember it by.</summary>
    [Export]
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets which frame of its art is shown.</summary>
    public int Frame
    {
        get => GetNode<Sprite2D>("Sprite").Frame;
        set => GetNode<Sprite2D>("Sprite").Frame = value;
    }

    /// <summary>Gets whether the player stands close enough to tend it.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether it is within reach.</returns>
    public bool Reaches(Vector2 feet) => Mathf.Abs(feet.X - Position.X) <= 15 && Mathf.Abs(feet.Y - Position.Y) <= 24;
}
