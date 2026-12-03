namespace Markwardt.PixelSidescroller;

/// <summary>One quest on the tracker.</summary>
internal sealed record QuestLine
{
    /// <summary>Gets the quest's name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets how far it has got, or what is left to do.</summary>
    public required string Progress { get; init; }

    /// <summary>Gets whether it only needs reporting.</summary>
    public bool Ready { get; init; }
}
