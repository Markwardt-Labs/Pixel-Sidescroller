namespace Markwardt.PixelSidescroller;

/// <summary>The task of a quest.</summary>
internal sealed record QuestObjective
{
    /// <summary>Gets what sort of task it is.</summary>
    public required ObjectiveKind Kind { get; init; }

    /// <summary>Gets the item to collect or the enemy kind's name to defeat; empty for a visit.</summary>
    public string Target { get; init; } = string.Empty;

    /// <summary>Gets how many are asked for.</summary>
    public int Count { get; init; } = 1;
}
