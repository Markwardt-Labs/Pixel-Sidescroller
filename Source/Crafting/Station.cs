namespace Markwardt.PixelSidescroller;

/// <summary>An anvil, cauldron, market stall or bounty board the player can use.</summary>
internal sealed partial class Station : Marker2D
{
    /// <summary>Gets or sets what sort of station this is.</summary>
    [Export]
    public StationKind Kind { get; set; }

    /// <summary>Gets what using it does, as shown to the player.</summary>
    public string Prompt
        => Kind switch
        {
            StationKind.Anvil => "Forge at the anvil",
            StationKind.Cauldron => "Brew at the cauldron",
            StationKind.Board => "Read the bounty board",
            StationKind.Gong => "Sound the trial gong",
            StationKind.Altar => "Touch the boon stone",
            _ => "Trade at the stall",
        };

    /// <summary>Gets whether the player stands close enough to use it.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether it is within reach.</returns>
    public bool Reaches(Vector2 feet) => Mathf.Abs(feet.X - Position.X) <= 20 && Mathf.Abs(feet.Y - Position.Y) <= 24;
}
