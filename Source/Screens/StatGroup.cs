namespace Markwardt.PixelSidescroller;

/// <summary>Things said of the character under one heading.</summary>
internal sealed record StatGroup
{
    /// <summary>Gets the heading.</summary>
    public required string Heading { get; init; }

    /// <summary>Gets what stands under it.</summary>
    public required IReadOnlyList<StatLine> Lines { get; init; }
}
