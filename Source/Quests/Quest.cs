namespace Markwardt.PixelSidescroller;

/// <summary>A task a character asks of the player, with what they say about it.</summary>
internal sealed record Quest
{
    /// <summary>Gets the identifier it is saved by.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the name shown.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the character who asks.</summary>
    public required string Giver { get; init; }

    /// <summary>Gets the character it is reported to, or null for the one who asked.</summary>
    public string? Receiver { get; init; }

    /// <summary>Gets the quest that has to be finished first, or null.</summary>
    public string? After { get; init; }

    /// <summary>Gets the task.</summary>
    public required QuestObjective Objective { get; init; }

    /// <summary>Gets what the journal says of it.</summary>
    public required string Summary { get; init; }

    /// <summary>Gets the few words the tracker counts under.</summary>
    public required string Goal { get; init; }

    /// <summary>Gets what the tracker says once there is nothing left but to report.</summary>
    public required string Report { get; init; }

    /// <summary>Gets the lines that ask.</summary>
    public required IReadOnlyList<string> Offer { get; init; }

    /// <summary>Gets the reply that takes it on.</summary>
    public required string Accept { get; init; }

    /// <summary>Gets the lines said when it is taken on.</summary>
    public required IReadOnlyList<string> Accepted { get; init; }

    /// <summary>Gets the lines said while it is still under way.</summary>
    public required IReadOnlyList<string> Waiting { get; init; }

    /// <summary>Gets the lines said when it is reported done.</summary>
    public required IReadOnlyList<string> Thanks { get; init; }

    /// <summary>Gets what it gives.</summary>
    public required QuestReward Reward { get; init; }

    /// <summary>Gets the story conditions that must hold before the quest is offered, none for always.</summary>
    public IReadOnlyList<string> Requires { get; init; } = [];

    /// <summary>Gets the node of the reporting character's script that the thanks lead into, where a choice may wait.</summary>
    public string? Scene { get; init; }

    /// <summary>Gets who it is reported to.</summary>
    public string ReportsTo => Receiver ?? Giver;
}
