namespace Markwardt.PixelSidescroller;

/// <summary>What one of the pit's trials is and what winning it first pays.</summary>
internal sealed record TrialInfo
{
    /// <summary>Gets which trial it is, from 1.</summary>
    public required int Tier { get; init; }

    /// <summary>Gets what it is called.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what is said of it.</summary>
    public required string Description { get; init; }

    /// <summary>Gets the coins the first win pays.</summary>
    public required int Coins { get; init; }

    /// <summary>Gets the experience the first win gives.</summary>
    public required int Experience { get; init; }

    /// <summary>Gets the items the first win gives.</summary>
    public IReadOnlyDictionary<string, int> Items { get; init; } = new Dictionary<string, int>();

    /// <summary>Gets the charm the first win gives, if any.</summary>
    public Charm? Charm { get; init; }

    /// <summary>Gets the trait winning it teaches, if any.</summary>
    public Trait? Trait { get; init; }

    /// <summary>Gets the story conditions that open this trial instead of the one before it being won, none for the usual way.</summary>
    public IReadOnlyList<string> Needs { get; init; } = [];

    /// <summary>Gets the story flag a win sets, or none.</summary>
    public string? Marks { get; init; }
}
