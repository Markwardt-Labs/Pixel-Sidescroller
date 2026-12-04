namespace Markwardt.PixelSidescroller;

/// <summary>The drawn parts of an archer taking aim, each on a cell of its own.</summary>
internal sealed record BowLayers
{
    /// <summary>Gets the arm holding the bow out.</summary>
    public required PixelImage BowArm { get; init; }

    /// <summary>Gets the hand round the bow's grip.</summary>
    public required PixelImage BowFist { get; init; }

    /// <summary>Gets the bow, its string and the arrow on it.</summary>
    public required PixelImage Bow { get; init; }

    /// <summary>Gets the arm drawing the string.</summary>
    public required PixelImage DrawArm { get; init; }

    /// <summary>Gets the hand on the string.</summary>
    public required PixelImage DrawFist { get; init; }
}
