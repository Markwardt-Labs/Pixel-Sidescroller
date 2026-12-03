namespace Markwardt.PixelSidescroller;

/// <summary>What one line of the customization screen shows.</summary>
internal sealed record CustomizerRow
{
    /// <summary>Gets which line this is.</summary>
    public required CustomizerField Field { get; init; }

    /// <summary>Gets the line's name.</summary>
    public required string Label { get; init; }

    /// <summary>Gets the current choice, or null for a line that only does something.</summary>
    public string? Value { get; init; }

    /// <summary>Gets the color chosen, for a line that chooses a color.</summary>
    public Color? Swatch { get; init; }

    /// <summary>Gets every color on offer, in order, for a line that chooses a color.</summary>
    public IReadOnlyList<Color> Swatches { get; init; } = [];

    /// <summary>Gets the place of the current choice among them all, from zero.</summary>
    public int Index { get; init; }

    /// <summary>Gets how many choices there are; zero for a line that only does something.</summary>
    public int Count { get; init; }
}
