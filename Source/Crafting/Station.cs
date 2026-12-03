namespace Markwardt.PixelSidescroller;

/// <summary>An anvil or cauldron the player can work at.</summary>
internal sealed partial class Station : Marker2D
{
    /// <summary>Gets or sets what sort of station this is.</summary>
    [Export]
    public StationKind Kind { get; set; }

    /// <summary>Gets what using it does, as shown to the player.</summary>
    public string Prompt => Kind == StationKind.Anvil ? "Forge at the anvil" : "Brew at the cauldron";

    /// <summary>Gets whether the player stands close enough to use it.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether it is within reach.</returns>
    public bool Reaches(Vector2 feet) => Mathf.Abs(feet.X - Position.X) <= 20 && Mathf.Abs(feet.Y - Position.Y) <= 24;
}
