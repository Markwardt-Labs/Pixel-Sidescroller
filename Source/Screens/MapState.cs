namespace Markwardt.PixelSidescroller;

/// <summary>What the map tab draws.</summary>
internal sealed record MapState
{
    /// <summary>Gets where the player is.</summary>
    public required Location Here { get; init; }

    /// <summary>Gets the places there are.</summary>
    public required IReadOnlyList<Location> Places { get; init; }

    /// <summary>Gets which place each doorway leads from and to; a way both ways may be listed twice.</summary>
    public required IReadOnlyList<(Location From, Location To)> Ways { get; init; }

    /// <summary>Gets the places with a waystone, and whether it has been attuned.</summary>
    public required IReadOnlyList<(Location Place, bool Attuned)> Stones { get; init; }

    /// <summary>Gets why no journey can be started from here and now, or null when one can.</summary>
    public string? Refusal { get; init; }
}
