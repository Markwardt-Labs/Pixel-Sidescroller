namespace Markwardt.PixelSidescroller;

/// <summary>One trip down the Old Workings as far as it has got, which a saved game keeps.</summary>
internal sealed record DelveRun
{
    /// <summary>Gets how many chambers have been cleared.</summary>
    public int Depth { get; init; }

    /// <summary>Gets the coins in the haul.</summary>
    public int Coins { get; init; }

    /// <summary>Gets what else is in the haul.</summary>
    public IReadOnlyDictionary<string, int> Items { get; init; } = new Dictionary<string, int>();

    /// <summary>Gets the boons held, one entry for each time one was taken.</summary>
    public IReadOnlyList<DelveBoon> Boons { get; init; } = [];

    /// <summary>Gets how many boons are waiting to be chosen.</summary>
    public int Picks { get; init; }

    /// <summary>Gets what is on offer for the next choice.</summary>
    public IReadOnlyList<DelveBoon> Offer { get; init; } = [];
}
