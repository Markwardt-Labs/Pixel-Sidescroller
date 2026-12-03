namespace Markwardt.PixelSidescroller;

/// <summary>One character's side of their conversations.</summary>
internal sealed record DialogueSpeaker
{
    /// <summary>Gets the name shown to the player.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the node the first conversation starts at.</summary>
    public required string Start { get; init; }

    /// <summary>Gets the node later conversations start at, or null to start the same way every time.</summary>
    public string? Again { get; init; }

    /// <summary>Gets the parts of the conversation by name.</summary>
    public required IReadOnlyDictionary<string, DialogueNode> Nodes { get; init; }
}
