namespace Markwardt.PixelSidescroller;

/// <summary>What finishing a quest gives.</summary>
internal sealed record QuestReward
{
    /// <summary>Gets the items given, by identifier.</summary>
    public IReadOnlyDictionary<string, int> Items { get; init; } = new Dictionary<string, int>();

    /// <summary>Gets the upgrades raised a level without a forge, where they can still be raised.</summary>
    public IReadOnlyList<string> Upgrades { get; init; } = [];

    /// <summary>Gets the potion whose recipe is taught, or null.</summary>
    public string? Recipe { get; init; }

    /// <summary>Gets the coins paid.</summary>
    public int Coins { get; init; }

    /// <summary>Gets whether the village dog comes along from then on.</summary>
    public bool Hound { get; init; }
}
