namespace Markwardt.PixelSidescroller;

/// <summary>The art an appearance is put together from.</summary>
internal sealed record HeroLayers
{
    /// <summary>Gets the outfit's animation sheet.</summary>
    public required PixelImage Body { get; init; }

    /// <summary>
    /// Gets the outfit's sheet with the other arm engaged, by a shield or a two-handed weapon, laid out as
    /// <see cref="Body"/> is. Null when that arm is free.
    /// </summary>
    public PixelImage? Braced { get; init; }

    /// <summary>
    /// Gets the outfit's archer's stance with neither arm, one cell, onto which a bow aimed freely is drawn. Null without
    /// a bow.
    /// </summary>
    public PixelImage? Aim { get; init; }

    /// <summary>Gets the shield's art, or null without one.</summary>
    public PixelImage? Shield { get; init; }

    /// <summary>Gets the hairstyle, or null when bald.</summary>
    public PixelImage? Hair { get; init; }

    /// <summary>Gets the hat, or null when bare headed.</summary>
    public PixelImage? Hat { get; init; }

    /// <summary>Gets the seated legs of a rider, or null for someone on their own feet.</summary>
    public PixelImage? Seat { get; init; }

    /// <summary>Gets the weapon's animation sheet, or null when empty handed.</summary>
    public PixelImage? Weapon { get; init; }

    /// <summary>
    /// Gets the weapon's art for the back or hip, two cells side by side: with it put away, and what stays there while
    /// it is in hand. Null when empty handed.
    /// </summary>
    public PixelImage? Stow { get; init; }
}
