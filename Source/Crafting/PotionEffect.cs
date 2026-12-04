namespace Markwardt.PixelSidescroller;

/// <summary>What using an item does.</summary>
internal enum PotionEffect
{
    /// <summary>Nothing; it is only an ingredient.</summary>
    None,

    /// <summary>Restores health.</summary>
    Heal,

    /// <summary>Restores mana.</summary>
    Mana,

    /// <summary>Restores stamina.</summary>
    Stamina,

    /// <summary>Makes blows, arrows and spells hit harder for a while.</summary>
    Strength,

    /// <summary>Softens blows taken for a while.</summary>
    Stoneskin,

    /// <summary>Hides from enemies for a while.</summary>
    Veil,

    /// <summary>Thrown, and bursts into flame.</summary>
    Fire,

    /// <summary>Ends poison and restores a little health.</summary>
    Cure,

    /// <summary>Thrown, and holds fast what it bursts over.</summary>
    Snare,

    /// <summary>Smeared on blades and arrowheads, which then set alight for a while.</summary>
    Cinder,

    /// <summary>Smeared on blades and arrowheads, which then chill for a while.</summary>
    Rime,

    /// <summary>Thrown, and drenches what it bursts over.</summary>
    Water,

    /// <summary>Keeps the cold off for a while.</summary>
    Warmth,

    /// <summary>Lets bog water be crossed freely for a while.</summary>
    Wading,

    /// <summary>Keeps flames off for a while.</summary>
    Fireward,
}
