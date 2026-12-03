namespace Markwardt.PixelSidescroller;

/// <summary>A mixture the cauldron turns into a potion.</summary>
internal sealed record BrewRecipe
{
    /// <summary>Gets the item it makes.</summary>
    public required string Result { get; init; }

    /// <summary>Gets the ingredients and how many of each.</summary>
    public required IReadOnlyDictionary<string, int> Ingredients { get; init; }

    /// <summary>Gets whether it is written in the book from the start.</summary>
    public bool Known { get; init; }

    /// <summary>Gets the clue given while it is undiscovered.</summary>
    public string Hint { get; init; } = string.Empty;
}
