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

    /// <summary>Gets the story conditions the reply is offered under, none for always.</summary>
    public IReadOnlyList<string> If { get; init; } = [];

    /// <summary>Gets the story flags the reply sets.</summary>
    public IReadOnlyList<string> Sets { get; init; } = [];

    /// <summary>Gets how the reply moves each faction's standing, by faction key.</summary>
    public IReadOnlyDictionary<string, int> Shift { get; init; } = new Dictionary<string, int>();

    /// <summary>Gets the coins the reply costs.</summary>
    public int Pays { get; init; }

    /// <summary>Gets the items the reply hands over.</summary>
    public IReadOnlyDictionary<string, int> Gives { get; init; } = new Dictionary<string, int>();

    /// <summary>Gets the charm the reply hands over, or none.</summary>
    public Charm? Grants { get; init; }
}
