namespace Markwardt.PixelSidescroller;

/// <summary>What a boon is called and does.</summary>
internal sealed record BoonInfo
{
    /// <summary>Gets its name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what it does.</summary>
    public required string Description { get; init; }

    /// <summary>Gets whether it may be taken again on top of itself.</summary>
    public bool Stacks { get; init; }
}
