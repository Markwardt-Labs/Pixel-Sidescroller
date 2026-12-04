namespace Markwardt.PixelSidescroller;

/// <summary>The shape of a wilderness's ground, column by column.</summary>
internal sealed record WildernessPlan
{
    /// <summary>For each column, how many tiles the ground stands above the road's level, or null over water.</summary>
    public required IReadOnlyList<int?> Heights { get; init; }

    /// <summary>The planks over the ground.</summary>
    public required IReadOnlyList<WildernessLedge> Ledges { get; init; }

    /// <summary>Whether the ground stays at one height, with no water, for some way about a column.</summary>
    /// <param name="column">The column.</param>
    /// <param name="reach">How many columns to either side must match it.</param>
    /// <returns>True if it does, and all of them are within the wilderness.</returns>
    public bool Flat(int column, int reach)
        => column - reach >= 0
            && column + reach < Heights.Count
            && Heights[column] is int height
            && Enumerable.Range(column - reach, (reach * 2) + 1).All(other => Heights[other] == height);
}
