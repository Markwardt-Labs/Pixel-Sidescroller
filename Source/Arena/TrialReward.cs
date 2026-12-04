namespace Markwardt.PixelSidescroller;

/// <summary>What winning a trial paid.</summary>
internal sealed record TrialReward
{
    /// <summary>Gets the coins paid.</summary>
    public required int Coins { get; init; }

    /// <summary>Gets the experience given.</summary>
    public required int Experience { get; init; }

    /// <summary>Gets whether it was the first win of this trial.</summary>
    public required bool First { get; init; }

    /// <summary>Gets whether no win of it was ever quicker.</summary>
    public required bool Fastest { get; init; }

    /// <summary>Gets the items given.</summary>
    public IReadOnlyDictionary<string, int> Items { get; init; } = new Dictionary<string, int>();

    /// <summary>Gets the charm given, if any.</summary>
    public Charm? Charm { get; init; }
}
