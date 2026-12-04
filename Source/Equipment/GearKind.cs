namespace Markwardt.PixelSidescroller;

/// <summary>What sort of thing a piece of gear is, and so where it goes.</summary>
internal enum GearKind
{
    /// <summary>Carried in the hand, and what says how the player fights.</summary>
    Weapon,

    /// <summary>Worn on the body.</summary>
    Outfit,

    /// <summary>Worn on the head.</summary>
    Hat,

    /// <summary>Carried on the arm beside a weapon that needs only one hand.</summary>
    Shield,
}
