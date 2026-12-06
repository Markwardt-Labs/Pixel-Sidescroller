namespace Markwardt.PixelSidescroller;

/// <summary>A way on that is taken only while the story stands a certain way.</summary>
internal sealed record DialogueBranch
{
    /// <summary>Gets the story conditions under which it is taken.</summary>
    public required IReadOnlyList<string> If { get; init; }

    /// <summary>Gets the node it leads to.</summary>
    public required string Goto { get; init; }
}
