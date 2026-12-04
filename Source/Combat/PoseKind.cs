namespace Markwardt.PixelSidescroller;

/// <summary>What the player's body is doing beyond ordinary movement.</summary>
internal enum PoseKind
{
    /// <summary>Standing, running or in the air.</summary>
    None,

    /// <summary>Keeping low.</summary>
    Crouch,

    /// <summary>A swing of the weapon.</summary>
    Strike,

    /// <summary>A slow, hard blow.</summary>
    Heavy,

    /// <summary>A lunge out of a sprint.</summary>
    DashStrike,

    /// <summary>A swing while airborne.</summary>
    AirStrike,

    /// <summary>Blocking.</summary>
    Guard,

    /// <summary>Blocking a blow that has just landed.</summary>
    GuardImpact,

    /// <summary>Flinching.</summary>
    Hurt,

    /// <summary>Defeated.</summary>
    Down,

    /// <summary>Drawing the bow.</summary>
    Draw,

    /// <summary>Having just loosed.</summary>
    Loose,

    /// <summary>Casting or throwing.</summary>
    Cast,

    /// <summary>Drinking a potion.</summary>
    Drink,

    /// <summary>Finishing off an enemy.</summary>
    Execute,

    /// <summary>Darting out of the way.</summary>
    Dodge,

    /// <summary>Putting the weapon away.</summary>
    Sheathe,

    /// <summary>Taking the weapon out.</summary>
    Unsheathe,

    /// <summary>Spinning about, in a warrior's or a rogue's art.</summary>
    Whirl,

    /// <summary>Holding a full draw for a ranger's art, then letting fly.</summary>
    Hawk,
}
