namespace Markwardt.PixelSidescroller;

/// <summary>A reply the player can give.</summary>
internal sealed record DialogueChoice
{
    /// <summary>Gets what the player says.</summary>
    public required string Text { get; init; }

    /// <summary>Gets the node the reply leads to, or null to end the conversation.</summary>
    public string? Goto { get; init; }

    /// <summary>Gets the quest the reply takes on, or null.</summary>
    public string? Accepts { get; init; }

    /// <summary>Gets the traits the reply is taught, none for most.</summary>
    public IReadOnlyList<Trait> Teaches { get; init; } = [];
}
