namespace Markwardt.PixelSidescroller;

/// <summary>Everything the character tab says.</summary>
internal sealed record CharacterSummary
{
    /// <summary>Gets the line naming who this is.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the experience earned towards the next level.</summary>
    public required int Into { get; init; }

    /// <summary>Gets the experience the next level takes, or 0 at the top level.</summary>
    public required int Needed { get; init; }

    /// <summary>Gets the talent points not yet spent.</summary>
    public required int Points { get; init; }

    /// <summary>Gets the health left.</summary>
    public required float Health { get; init; }

    /// <summary>Gets the stamina left.</summary>
    public required float Stamina { get; init; }

    /// <summary>Gets the mana left.</summary>
    public required float Mana { get; init; }

    /// <summary>Gets the most health, stamina and mana.</summary>
    public required float Max { get; init; }

    /// <summary>Gets what stands under the bars.</summary>
    public required IReadOnlyList<StatGroup> Self { get; init; }

    /// <summary>Gets what stands in the second column.</summary>
    public required IReadOnlyList<StatGroup> Arms { get; init; }
}
