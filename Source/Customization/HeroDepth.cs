namespace Markwardt.PixelSidescroller;

/// <summary>
/// How near the viewer each part of the player is, from the farthest. A part is drawn over every part listed before it
/// and under every part listed after, whatever order they are put on the canvas in, so a new part of a figure only has
/// to be given its place here. The far side is the one the figure turns away from, which changes with the way it faces
/// for what hangs at one hip.
/// </summary>
internal enum HeroDepth : byte
{
    /// <summary>A weapon passing behind the whole figure.</summary>
    Behind = 1,

    /// <summary>A shield on the far arm, seen from behind, as it is held facing right.</summary>
    FarShield,

    /// <summary>The arm on the far side.</summary>
    FarArm,

    /// <summary>
    /// What is worn between the far arm and the body: a weapon or shield on the back, or a scabbard on the far hip and
    /// the blade coming out of it.
    /// </summary>
    FarGear,

    /// <summary>The head, torso and legs, and a rider's seated legs.</summary>
    Body,

    /// <summary>A scabbard on the near hip.</summary>
    NearGear,

    /// <summary>A hand taking hold of a weapon put away, and a blade coming out of the near scabbard.</summary>
    Reach,

    /// <summary>The hair.</summary>
    Hair,

    /// <summary>The hat.</summary>
    Hat,

    /// <summary>The weapon in the far hand, as it is held facing left, which reaches out in front of the body.</summary>
    Weapon,

    /// <summary>The far hand where it wraps round the grip of that weapon.</summary>
    Fist,

    /// <summary>The arm on the near side.</summary>
    NearArm,

    /// <summary>A shield on the near arm, as it is held facing left, which hides the hand behind it.</summary>
    NearShield,

    /// <summary>The weapon in the near hand, as it is held facing right.</summary>
    NearWeapon,

    /// <summary>The near hand where it wraps round the grip of that weapon.</summary>
    NearFist,
}
