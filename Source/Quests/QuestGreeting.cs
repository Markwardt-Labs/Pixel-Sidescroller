namespace Markwardt.PixelSidescroller;

/// <summary>What a character has to say once their quests are taken into account.</summary>
internal sealed record QuestGreeting
{
    /// <summary>Gets what they say.</summary>
    public required DialogueSpeaker Speaker { get; init; }

    /// <summary>Gets the quest that was reported and rewarded by greeting them, or null.</summary>
    public Quest? Completed { get; init; }
}
