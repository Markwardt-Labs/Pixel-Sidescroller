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

    /// <summary>Gets the story flags a report sets.</summary>
    public IReadOnlyList<string> Sets { get; init; } = [];

    /// <summary>Gets how a report moves each faction's standing, by faction key.</summary>
    public IReadOnlyDictionary<string, int> Shift { get; init; } = new Dictionary<string, int>();

    /// <summary>Gets the charm a report gives, or none.</summary>
    public Charm? Charm { get; init; }
}
