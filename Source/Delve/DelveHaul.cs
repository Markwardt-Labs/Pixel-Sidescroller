namespace Markwardt.PixelSidescroller;

/// <summary>What a trip down has gathered, kept only by coming back up.</summary>
internal sealed record DelveHaul
{
    /// <summary>Gets the coins.</summary>
    public required int Coins { get; init; }

    /// <summary>Gets what else there is.</summary>
    public required IReadOnlyDictionary<string, int> Items { get; init; }

    /// <summary>Gets whether there is nothing in it.</summary>
    public bool Empty => Coins <= 0 && Items.Count == 0;
}
