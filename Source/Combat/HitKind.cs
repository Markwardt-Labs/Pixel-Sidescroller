namespace Markwardt.PixelSidescroller;

/// <summary>The sort of blow, which decides how a target reacts.</summary>
internal enum HitKind
{
    /// <summary>A quick blow.</summary>
    Light,

    /// <summary>The last blow of a combo.</summary>
    Finisher,

    /// <summary>A guard-breaking blow.</summary>
    Heavy,

    /// <summary>An arrow.</summary>
    Arrow,

    /// <summary>Fire.</summary>
    Fire,

    /// <summary>Frost, which freezes.</summary>
    Frost,

    /// <summary>Lightning, which staggers.</summary>
    Lightning,

    /// <summary>A killing blow on an open enemy.</summary>
    Execution,

    /// <summary>A poisoning blow.</summary>
    Venom,

    /// <summary>Web, which clings and slows.</summary>
    Web,

    /// <summary>Rock falling on someone or spikes rising under them, which no guard stops.</summary>
    Crush,

    /// <summary>The wearing of flames on whoever is alight, which neither staggers nor is turned by armour.</summary>
    Burn,

    /// <summary>A snowball, which stings a little and chills.</summary>
    Snow,

    /// <summary>A lashing tongue, which drags whoever it catches towards its owner rather than knocking them away.</summary>
    Tongue,

    /// <summary>Fire coming up out of the ground, which no guard stops.</summary>
    Flame,
}
