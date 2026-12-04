namespace Markwardt.PixelSidescroller;

/// <summary>What forged upgrades, potions, traits, charms and equipped gear do to a fight.</summary>
internal sealed record Boons
{
    /// <summary>Gets a fight with no help at all.</summary>
    public static Boons None { get; } = new();

    /// <summary>Gets what melee damage is multiplied by.</summary>
    public float Melee { get; init; } = 1;

    /// <summary>Gets what arrow damage is multiplied by.</summary>
    public float Arrows { get; init; } = 1;

    /// <summary>Gets what spell damage is multiplied by.</summary>
    public float Spells { get; init; } = 1;

    /// <summary>Gets what damage taken by the player is multiplied by.</summary>
    public float Taken { get; init; } = 1;

    /// <summary>Gets what damage taken by the mount is multiplied by.</summary>
    public float MountTaken { get; init; } = 1;

    /// <summary>Gets whether the player is hidden from enemies.</summary>
    public bool Veiled { get; init; }

    /// <summary>Gets what is smeared on the player's blades and arrowheads.</summary>
    public Coating Coating { get; init; }

    /// <summary>Gets what the distance coins fly to the player from is multiplied by.</summary>
    public float CoinPull { get; init; } = 1;

    /// <summary>Gets whether poison cannot take hold of the player.</summary>
    public bool PoisonProof { get; init; }

    /// <summary>Gets the share by which worn furs slow the cold.</summary>
    public float Insulation { get; init; }

    /// <summary>Gets whether ice underfoot makes no difference to the player.</summary>
    public bool SureFooted { get; init; }

    /// <summary>Gets whether bog water does not slow the player.</summary>
    public bool Wading { get; init; }

    /// <summary>Gets whether flame vents and thrown coals cannot burn the player.</summary>
    public bool Fireproof { get; init; }

    /// <summary>Gets whether nothing can drag the player off their feet.</summary>
    public bool Anchored { get; init; }

    /// <summary>Gets whether holding jump in the air slows a fall to a glide.</summary>
    public bool Gliding { get; init; }

    /// <summary>Gets what the speed the player leaves the ground at is multiplied by.</summary>
    public float Leap { get; init; } = 1;

    /// <summary>Gets what resolve gathered is multiplied by.</summary>
    public float Valor { get; init; } = 1;

    /// <summary>Gets what the mana a spell costs is multiplied by.</summary>
    public float SpellCost { get; init; } = 1;

    /// <summary>Gets what the recovery of mana alone is multiplied by.</summary>
    public float ManaHaste { get; init; } = 1;

    /// <summary>Gets what the recovery of stamina alone is multiplied by.</summary>
    public float StaminaHaste { get; init; } = 1;

    /// <summary>Gets the traits that count just now, for what changes how a move works rather than how much it does.</summary>
    public TraitSet Traits { get; init; }

    /// <summary>Gets how well each enemy is known, which makes blows against it count for more.</summary>
    public MasterySet Mastery { get; init; }
}
