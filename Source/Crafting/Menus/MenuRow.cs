namespace Markwardt.PixelSidescroller;

/// <summary>One line of a menu.</summary>
internal sealed record MenuRow
{
    /// <summary>Gets the line's text.</summary>
    public required string Label { get; init; }

    /// <summary>Gets the text at the line's right.</summary>
    public string Value { get; init; } = string.Empty;

    /// <summary>Gets the item icon shown before it.</summary>
    public int? Icon { get; init; }

    /// <summary>Gets whether choosing it does something now.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>Gets what is explained while it is highlighted.</summary>
    public string Detail { get; init; } = string.Empty;

    /// <summary>Gets the materials it calls for.</summary>
    public IReadOnlyList<MenuNeed> Needs { get; init; } = [];

    /// <summary>Gets what the button under the explanation says; empty offers none.</summary>
    public string Action { get; init; } = string.Empty;

    /// <summary>Gets what choosing it sounds like.</summary>
    public Sound Sound { get; init; } = Sound.MenuSelect;

    /// <summary>Gets whether the menu closes once what it does is done.</summary>
    public bool Closes { get; init; }

    /// <summary>Gets what choosing it does, returning what to tell the player; null closes the menu.</summary>
    public Func<string>? Choose { get; init; }
}
