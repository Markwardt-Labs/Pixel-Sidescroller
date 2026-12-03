namespace Markwardt.PixelSidescroller;

/// <summary>One thing said of the character.</summary>
internal sealed record StatLine
{
    /// <summary>Gets what it is.</summary>
    public required string Label { get; init; }

    /// <summary>Gets its reading.</summary>
    public string Value { get; init; } = string.Empty;

    /// <summary>Gets the item icon shown before it.</summary>
    public int? Icon { get; init; }
}
