namespace Markwardt.PixelSidescroller;

/// <summary>Everything that can be carried, brewed, forged, traded and found on the fallen.</summary>
internal sealed record CraftingBook
{
    /// <summary>Gets the items by identifier, in the order they are listed.</summary>
    public required IReadOnlyDictionary<string, ItemInfo> Items { get; init; }

    /// <summary>Gets the cauldron's recipes.</summary>
    public required IReadOnlyList<BrewRecipe> Brews { get; init; }

    /// <summary>Gets the anvil's upgrades.</summary>
    public required IReadOnlyList<ForgeUpgrade> Upgrades { get; init; }

    /// <summary>Gets what each sort of enemy leaves behind, by the enemy kind's name.</summary>
    public required IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> Drops { get; init; }

    /// <summary>Gets the coins each sort of enemy scatters as it falls, by the enemy kind's name.</summary>
    public IReadOnlyDictionary<string, int> Bounties { get; init; } = new Dictionary<string, int>();

    /// <summary>Gets what the market stall deals in.</summary>
    public Market Market { get; init; } = new();
}
