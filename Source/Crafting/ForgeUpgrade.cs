namespace Markwardt.PixelSidescroller;

/// <summary>A piece of gear that can be improved at the anvil, level by level.</summary>
internal sealed record ForgeUpgrade
{
    /// <summary>Gets its identifier.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the name shown.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what the player is told about it.</summary>
    public required string Description { get; init; }

    /// <summary>Gets what it improves.</summary>
    public required UpgradeStat Stat { get; init; }

    /// <summary>Gets the share each level adds to damage done, or takes from damage taken.</summary>
    public required float Step { get; init; }

    /// <summary>Gets the materials for each level in turn.</summary>
    public required IReadOnlyList<IReadOnlyDictionary<string, int>> Costs { get; init; }
}
