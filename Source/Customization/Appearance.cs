namespace Markwardt.PixelSidescroller;

/// <summary>Everything the player has chosen about how their character looks.</summary>
internal sealed record Appearance
{
    /// <summary>Gets the figure.</summary>
    public BodyType Body { get; init; } = BodyType.Masculine;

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

/// <summary>What appearance means in play.</summary>
internal static class AppearanceExtensions
{
    extension(Appearance appearance)
    {
        /// <summary>Gets the appearance with what a way of fighting puts in the hand.</summary>
        /// <param name="style">The way of fighting; a warrior carries the chosen weapon.</param>
        /// <returns>The appearance as drawn.</returns>
        public Appearance Holding(PlayStyle style)
            => style switch
            {
                PlayStyle.Mage => appearance with { Weapon = Weapon.Staff },
                PlayStyle.Ranger => appearance with { Weapon = Weapon.Bow },
                PlayStyle.Rogue => appearance with { Weapon = Weapon.Dagger },
                _ => appearance,
            };

        /// <summary>Gets the appearance with an outfit its figure can wear: the one chosen, or else the tunic.</summary>
        /// <returns>The appearance.</returns>
        public Appearance Fitted()
            => appearance.Outfit.Fits(appearance.Body) ? appearance : appearance with { Outfit = Outfit.Tunic };

        /// <summary>Gets the appearance as sent to others.</summary>
        /// <returns>The message.</returns>
        public Look ToLook()
            => new()
            {
                Body = (int)appearance.Body,
                Outfit = (int)appearance.Outfit,
                OutfitColor = (int)appearance.OutfitColor,
                TrimColor = (int)appearance.TrimColor,
                Skin = (int)appearance.Skin,
                Hair = (int)appearance.Hair,
                HairColor = (int)appearance.HairColor,
                Hat = (int)appearance.Hat,
                Weapon = (int)appearance.Weapon,
            };
    }

    extension(Look look)
    {
        /// <summary>
        /// Gets the appearance another sent, with anything unknown left as at the start and an outfit the figure can wear.
        /// </summary>
        /// <returns>The appearance.</returns>
        public Appearance ToAppearance()
        {
            Appearance start = new();
            return new Appearance
            {
                Body = Known((BodyType)look.Body, start.Body),
                Outfit = Known((Outfit)look.Outfit, start.Outfit),
                OutfitColor = Known((ClothColor)look.OutfitColor, start.OutfitColor),
                TrimColor = Known((ClothColor)look.TrimColor, start.TrimColor),
                Skin = Known((SkinTone)look.Skin, start.Skin),
                Hair = Known((HairStyle)look.Hair, start.Hair),
                HairColor = Known((HairColor)look.HairColor, start.HairColor),
                Hat = Known((Hat)look.Hat, start.Hat),
                Weapon = Known((Weapon)look.Weapon, start.Weapon),
            }.Fitted();
        }
    }

    private static T Known<T>(T value, T otherwise)
        where T : struct, Enum
        => Enum.IsDefined(value) ? value : otherwise;
}
