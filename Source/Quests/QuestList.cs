namespace Markwardt.PixelSidescroller;

/// <summary>Every quest there is.</summary>
internal sealed record QuestList
{
    /// <summary>Gets the quests, in the order they are written.</summary>
    public required IReadOnlyList<Quest> Quests { get; init; }
}
