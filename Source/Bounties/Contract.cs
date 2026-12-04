namespace Markwardt.PixelSidescroller;

/// <summary>A hunting contract off the bounty board, which can be taken again and again.</summary>
internal sealed record Contract
{
    /// <summary>Gets what saved games remember it by.</summary>
    public required string Id { get; init; }

    /// <summary>Gets its name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the enemy it is for.</summary>
    public required EnemyKind Target { get; init; }

    /// <summary>Gets how many have to fall.</summary>
    public required int Count { get; init; }

    /// <summary>Gets what the tracker counts under.</summary>
    public required string Goal { get; init; }

    /// <summary>Gets what the bill on the board says.</summary>
    public required string Summary { get; init; }

    /// <summary>Gets the coins paid for filling it.</summary>
    public required int Coins { get; init; }

    /// <summary>Gets the experience earned for filling it.</summary>
    public required int Experience { get; init; }

    /// <summary>Gets the area that has to have been visited before it is posted; null for one always up.</summary>
    public Location? Country { get; init; }
}
