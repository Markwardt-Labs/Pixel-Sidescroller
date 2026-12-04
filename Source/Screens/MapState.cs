namespace Markwardt.PixelSidescroller;

/// <summary>What the map tab draws.</summary>
internal sealed record MapState
{
    /// <summary>Gets where the player is; in the wilderness, the area set out from.</summary>
    public required Location Here { get; init; }

    /// <summary>Gets the areas discovered and the places visited within them.</summary>
    public required IReadOnlyList<Location> Places { get; init; }

    /// <summary>Gets the pairs of areas whose connection has been seen.</summary>
    public required IReadOnlyList<(Location From, Location To)> Ways { get; init; }

    /// <summary>Gets the two areas the player is between, while crossing the wilderness.</summary>
    public (Location From, Location To)? Crossing { get; init; }
}
