namespace Markwardt.PixelSidescroller;

/// <summary>A skill that must be waited for before it can be used again.</summary>
internal enum Cooldown
{
    /// <summary>The frost nova.</summary>
    FrostNova,

    /// <summary>Lightning.</summary>
    Lightning,

    /// <summary>Healing.</summary>
    Heal,

    /// <summary>The arrow volley.</summary>
    Volley,

    /// <summary>The smoke bomb.</summary>
    Smoke,

    /// <summary>Using another item.</summary>
    Item,

    /// <summary>Dodging again.</summary>
    Dodge,

    /// <summary>Surviving another defeating blow.</summary>
    LastStand,
}
