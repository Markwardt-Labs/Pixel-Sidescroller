namespace Markwardt.PixelSidescroller;

/// <summary>A doorway leading to a doorway of another location, placed where the player's feet go.</summary>
internal sealed partial class Door : Marker2D
{
    /// <summary>Gets or sets where the door leads.</summary>
    [Export]
    public Location Destination { get; set; }

    /// <summary>Gets or sets the name of the door the player comes out of.</summary>
    [Export]
    public string DestinationDoor { get; set; } = string.Empty;

    /// <summary>Gets or sets what using the door does, as shown to the player.</summary>
    [Export]
    public string Prompt { get; set; } = string.Empty;

    /// <summary>Gets or sets the story conditions, separated by semicolons, under which the door can be used at all.</summary>
    [Export]
    public string Appears { get; set; } = string.Empty;

    /// <summary>Gets the conditions of <see cref="Appears" />, none for a door that is always open.</summary>
    public IReadOnlyList<string> Conditions => Appears.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Gets or sets whether the story keeps it shut.</summary>
    public bool Shut { get; set; }

    /// <summary>Gets whether the door can be used from a position.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether the player stands in the doorway.</returns>
    public bool Reaches(Vector2 feet) => !Shut && Mathf.Abs(feet.X - Position.X) <= 20 && Mathf.Abs(feet.Y - Position.Y) <= 12;
}
