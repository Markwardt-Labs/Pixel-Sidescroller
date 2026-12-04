namespace Markwardt.PixelSidescroller;

/// <summary>A way of fighting, with its own moves, which the weapon in hand decides.</summary>
internal enum PlayStyle
{
    /// <summary>Melee combos, heavy strikes, blocking and parrying.</summary>
    Warrior,

    /// <summary>Spells that cost mana.</summary>
    Mage,

    /// <summary>Drawn bow shots, fans of arrows and volleys.</summary>
    Ranger,

    /// <summary>Sneaking, sneak attacks, executions, distractions and smoke.</summary>
    Rogue,
}

/// <summary>What goes with each <see cref="PlayStyle"/>.</summary>
internal static class PlayStyleExtensions
{
    extension(PlayStyle style)
    {
        /// <summary>Gets what the style's art is called.</summary>
        public string ArtName
            => style switch
            {
                PlayStyle.Warrior => "Tempest",
                PlayStyle.Mage => "Starfall",
                PlayStyle.Ranger => "Hawk Shot",
                _ => "Knife Dance",
            };
    }
}
