namespace Markwardt.PixelSidescroller;

/// <summary>A lasting effect on the player.</summary>
internal enum Buff
{
    /// <summary>Harder hits.</summary>
    Strength,

    /// <summary>Softer blows taken.</summary>
    Stoneskin,

    /// <summary>Hidden from enemies.</summary>
    Veil,

    /// <summary>Losing health, though never the last of it.</summary>
    Poison,

    /// <summary>Caught in web: slow, and unable to sprint or leap, until a dodge tears free.</summary>
    Webbed,

    /// <summary>Blades and arrowheads that set alight.</summary>
    Cinder,

    /// <summary>Blades and arrowheads that chill.</summary>
    Rime,

    /// <summary>Warmed through, so that the cold only recedes.</summary>
    Warmth,

    /// <summary>Light on the feet, so that bog water does not slow.</summary>
    Wading,

    /// <summary>Warded against fire.</summary>
    Fireward,
}
