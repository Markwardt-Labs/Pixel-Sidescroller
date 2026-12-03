namespace Markwardt.PixelSidescroller;

/// <summary>A bank the player can fish from.</summary>
internal sealed partial class FishingSpot : Marker2D
{
    /// <summary>Gets or sets what lives in the water.</summary>
    [Export]
    public Waters Waters { get; set; }

    /// <summary>Gets or sets how far along the float lands, negative to the left.</summary>
    [Export]
    public int Throw { get; set; } = 36;

    /// <summary>Gets or sets how far below the bank the water's surface is.</summary>
    [Export]
    public int Depth { get; set; } = 31;

    /// <summary>Gets where the float rides, on the surface of the water.</summary>
    public Vector2 Float => Position + new Vector2(Throw, Depth);

    /// <summary>Gets whether the player stands close enough to fish.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether it is within reach.</returns>
    public bool Reaches(Vector2 feet) => Mathf.Abs(feet.X - Position.X) <= 12 && Mathf.Abs(feet.Y - Position.Y) <= 8;
}
