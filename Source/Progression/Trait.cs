namespace Markwardt.PixelSidescroller;

/// <summary>
/// Something trained with trait points. Each path holds six, in the order of its tree: the root, the two of its left
/// branch from the lower up, the two of its right branch likewise, and the one that crowns both. The paths follow one
/// another in the order of <see cref="TraitPath"/>.
/// </summary>
internal enum Trait
{
    /// <summary>Warrior root: melee hits harder.</summary>
    HeavyHands,

    /// <summary>Blocking tires less.</summary>
    ShieldArm,

    /// <summary>Parrying is easier and readies a stronger attack.</summary>
    KeenGuard,

    /// <summary>The heavy blow costs less and hits harder.</summary>
    Sunder,

    /// <summary>Finishing blows strike behind as well.</summary>
    Whirlwind,

    /// <summary>A defeating blow is survived, once in a while.</summary>
    LastStand,

    /// <summary>Mage root: spells hit harder.</summary>
    ArcaneStudy,

    /// <summary>Firebolts burst wider.</summary>
    Wildfire,

    /// <summary>Lightning leaps to a second foe.</summary>
    ChainLightning,

    /// <summary>Spells cost less mana.</summary>
    ClearMind,

    /// <summary>The frost nova reaches further and returns sooner.</summary>
    DeepWinter,

    /// <summary>Mana takes part of every blow.</summary>
    ManaWard,

    /// <summary>Ranger root: arrows hit harder.</summary>
    SteadyAim,

    /// <summary>The bow draws faster.</summary>
    QuickDraw,

    /// <summary>Fully drawn arrows pass through foes.</summary>
    PiercingArrows,

    /// <summary>The bow tires less.</summary>
    Fletcher,

    /// <summary>The fan shot looses five arrows.</summary>
    WideFan,

    /// <summary>The volley is thicker and returns sooner.</summary>
    ArrowStorm,

    /// <summary>Rogue root: creeping is faster.</summary>
    LightFeet,

    /// <summary>Sneak attacks hit harder.</summary>
    Ambusher,

    /// <summary>Executions overcome the mighty.</summary>
    Assassin,

    /// <summary>Backstabs hit harder.</summary>
    Cutthroat,

    /// <summary>Smoke hides longer and returns sooner.</summary>
    SmokeMaster,

    /// <summary>A dodge slips out of sight.</summary>
    Shadowstep,

    /// <summary>Rider root: the mount is tougher.</summary>
    Horsemanship,

    /// <summary>The mount tires less.</summary>
    LongWind,

    /// <summary>Charging and trampling hit harder.</summary>
    ThunderCharge,

    /// <summary>The saddle is not lost to a heavy blow.</summary>
    SureSeat,

    /// <summary>A bolted mount returns sooner.</summary>
    LoyalBeast,

    /// <summary>The mount fights harder and is tougher still.</summary>
    WarBeast,

    /// <summary>Wayfarer root: more health, stamina and mana.</summary>
    Vigor,

    /// <summary>Foes hurt less.</summary>
    Warding,

    /// <summary>Stamina and mana come back sooner.</summary>
    Renewal,

    /// <summary>Foes scatter more coins.</summary>
    Fortune,

    /// <summary>Potions and flasks are stronger and last longer.</summary>
    Alchemy,

    /// <summary>More of everything.</summary>
    Paragon,
}
