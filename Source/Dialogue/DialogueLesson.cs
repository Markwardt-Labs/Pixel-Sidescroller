namespace Markwardt.PixelSidescroller;

/// <summary>What a trainer can teach, and how it is asked for and given.</summary>
internal sealed record DialogueLesson
{
    /// <summary>Gets what the player says to ask for it.</summary>
    public required string Ask { get; init; }

    /// <summary>Gets what is said in giving it.</summary>
    public required IReadOnlyList<string> Lines { get; init; }

    /// <summary>Gets the traits it discovers.</summary>
    public required IReadOnlyList<Trait> Traits { get; init; }
}
