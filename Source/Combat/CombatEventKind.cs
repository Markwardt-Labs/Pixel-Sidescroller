namespace Markwardt.PixelSidescroller;

/// <summary>Something a move does to the world.</summary>
internal enum CombatEventKind
{
    /// <summary>A melee blow in front of the player.</summary>
    Strike,

    /// <summary>An arrow is loosed.</summary>
    Arrow,

    /// <summary>A bolt of fire is thrown.</summary>
    Firebolt,

    /// <summary>Frost bursts around the player.</summary>
    FrostNova,

    /// <summary>Lightning strikes the nearest enemy ahead.</summary>
    Lightning,

    /// <summary>The player is healed.</summary>
    Heal,

    /// <summary>Arrows rain on an area ahead.</summary>
    Volley,

    /// <summary>A stone is thrown to draw enemies away.</summary>
    Stone,

    /// <summary>A smoke bomb hides the player.</summary>
    Smoke,

    /// <summary>An open enemy is finished off.</summary>
    Execute,

    /// <summary>The mount attacks what is in front of it.</summary>
    MountStrike,

    /// <summary>The item at hand is drunk or thrown.</summary>
    UseItem,

    /// <summary>The player darts out of the way.</summary>
    Dodge,

    /// <summary>A warrior's art: one turn of a spinning blow, striking to both sides.</summary>
    Tempest,

    /// <summary>A mage's art: burning stones called down ahead.</summary>
    Starfall,

    /// <summary>A ranger's art: one great arrow that passes through everything.</summary>
    Hawkshot,

    /// <summary>A rogue's art: knives thrown all round, behind which the rogue slips from sight.</summary>
    Knives,
}
