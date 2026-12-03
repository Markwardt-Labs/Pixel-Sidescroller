namespace Markwardt.PixelSidescroller;

/// <summary>What the game tells the shared game about the local player each step.</summary>
internal sealed record Whereabouts
{
    /// <summary>Gets which world this is: the id of the host's campaign.</summary>
    public string World { get; init; } = string.Empty;

    /// <summary>Gets the level the player is in.</summary>
    public Location Location { get; init; }

    /// <summary>Gets a safe spot for someone joining to arrive at.</summary>
    public Vector2 Arrival { get; init; }

    /// <summary>Gets how the player looks, apart from what their style puts in their hand.</summary>
    public Appearance Appearance { get; init; } = new();

    /// <summary>Gets whether the player is out of the fight for now: a screen is open or the view is black.</summary>
    public bool Away { get; init; }
}
