namespace Markwardt.PixelSidescroller;

/// <summary>What the tabbed screen shows. A tab with nothing given for it cannot be opened.</summary>
internal sealed record TabContent
{
    /// <summary>Gets what tells of the character, asked again as long as the tab is up.</summary>
    public Func<CharacterSummary>? Character { get; init; }

    /// <summary>Gets the character's animation sheet, for their picture.</summary>
    public Texture2D? Portrait { get; init; }

    /// <summary>Gets what tells how the player looks, asked each time the wardrobe is turned to.</summary>
    public Func<Appearance>? Look { get; init; }

    /// <summary>Gets whether the look can be changed here and now.</summary>
    public bool CanDress { get; init; }

    /// <summary>Gets the list of what is carried.</summary>
    public IMenu? Inventory { get; init; }

    /// <summary>Gets the trait trees.</summary>
    public ITraits? Traits { get; init; }

    /// <summary>Gets the way of fighting in use, whose path the traits tab shows first.</summary>
    public PlayStyle Style { get; init; }

    /// <summary>Gets the list of quests.</summary>
    public IMenu? Journal { get; init; }

    /// <summary>Gets the list of recipes.</summary>
    public IMenu? Recipes { get; init; }

    /// <summary>Gets the list of what has been felled.</summary>
    public IMenu? Bestiary { get; init; }

    /// <summary>Gets what is drawn on the map.</summary>
    public MapState? Map { get; init; }
}
