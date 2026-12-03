namespace Markwardt.PixelSidescroller;

/// <summary>What an enemy is doing.</summary>
internal enum EnemyState
{
    /// <summary>Unaware, walking its rounds.</summary>
    Patrol,

    /// <summary>Looking into something.</summary>
    Suspicious,

    /// <summary>Hunting the player.</summary>
    Alert,

    /// <summary>About to attack.</summary>
    WindUp,

    /// <summary>Diving at the player.</summary>
    Swoop,

    /// <summary>Finishing an attack.</summary>
    Recover,

    /// <summary>Flinching.</summary>
    Hurt,

    /// <summary>Reeling and open.</summary>
    Staggered,

    /// <summary>Held in ice.</summary>
    Frozen,

    /// <summary>Defeated.</summary>
    Dead,

    /// <summary>Held fast in a web.</summary>
    Snared,
}
