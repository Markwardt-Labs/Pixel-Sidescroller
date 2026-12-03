namespace Markwardt.PixelSidescroller;

/// <summary>Everything the player has chosen about how their character looks.</summary>
internal sealed record Appearance
{
    /// <summary>Gets the outfit.</summary>
    public Outfit Outfit { get; init; } = Outfit.Tunic;

    /// <summary>Gets the outfit's main color.</summary>
    public ClothColor OutfitColor { get; init; } = ClothColor.White;

    /// <summary>Gets the outfit's second color.</summary>
    public ClothColor TrimColor { get; init; } = ClothColor.Red;

    /// <summary>Gets the skin color.</summary>
    public SkinTone Skin { get; init; } = SkinTone.Fair;

    /// <summary>Gets the hairstyle.</summary>
    public HairStyle Hair { get; init; } = HairStyle.Short;

    /// <summary>Gets the hair color.</summary>
    public HairColor HairColor { get; init; } = HairColor.Auburn;

    /// <summary>Gets the hat.</summary>
    public Hat Hat { get; init; } = Hat.None;

    /// <summary>Gets the weapon.</summary>
    public Weapon Weapon { get; init; } = Weapon.Sword;
}
