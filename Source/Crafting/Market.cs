namespace Markwardt.PixelSidescroller;

/// <summary>What the market stall deals in, with prices in coins.</summary>
internal sealed record Market
{
    /// <summary>Gets what the stall sells, by item, in the order listed.</summary>
    public IReadOnlyDictionary<string, int> Stock { get; init; } = new Dictionary<string, int>();

    /// <summary>Gets what the stall pays for, by item.</summary>
    public IReadOnlyDictionary<string, int> Wanted { get; init; } = new Dictionary<string, int>();
}
