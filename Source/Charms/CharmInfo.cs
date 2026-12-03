namespace Markwardt.PixelSidescroller;

/// <summary>What is said and shown of a charm.</summary>
internal sealed record CharmInfo
{
    /// <summary>Gets its name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what wearing it does.</summary>
    public required string Description { get; init; }

    /// <summary>Gets its frame in the item icons.</summary>
    public required int Icon { get; init; }

    /// <summary>Gets what the market stall asks for it, or 0 when it is not sold.</summary>
    public int Price { get; init; }
}
