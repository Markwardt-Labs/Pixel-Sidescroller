namespace Markwardt.PixelSidescroller;

/// <summary>What is said and shown of a piece of gear.</summary>
internal sealed record GearInfo
{
    /// <summary>Gets its name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what it is and what it does for the wearer.</summary>
    public required string Description { get; init; }

    /// <summary>Gets its place in the row of item icons.</summary>
    public required int Icon { get; init; }

    /// <summary>Gets what the market asks for it, or 0 when it is not sold there.</summary>
    public int Price { get; init; }
}
