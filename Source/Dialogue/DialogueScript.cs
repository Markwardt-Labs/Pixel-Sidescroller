namespace Markwardt.PixelSidescroller;

/// <summary>Everything that can be said in the game.</summary>
internal sealed record DialogueScript
{
    /// <summary>Gets the characters who can be talked to, by the identifier an <see cref="Npc"/> carries.</summary>
    public required IReadOnlyDictionary<string, DialogueSpeaker> Characters { get; init; }
}
