namespace Markwardt.PixelSidescroller;

/// <summary>Some lines said in a row, then replies to choose from, another node, or the end.</summary>
internal sealed record DialogueNode
{
    /// <summary>Gets the lines, each shown on its own.</summary>
    public required IReadOnlyList<string> Lines { get; init; }

    /// <summary>Gets the replies offered under the last line.</summary>
    public IReadOnlyList<DialogueChoice> Choices { get; init; } = [];

    /// <summary>Gets the node that follows when there are no replies, or null to end.</summary>
    public string? Goto { get; init; }
}
