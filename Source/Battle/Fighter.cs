namespace Markwardt.PixelSidescroller;

/// <summary>A player as the fight sees them this step, whether here or at another machine.</summary>
internal sealed record Fighter
{
    /// <summary>Gets which player this is.</summary>
    public required int Id { get; init; }

    /// <summary>Gets where their feet are.</summary>
    public Vector2 Position { get; init; }

    /// <summary>Gets how fast they are moving.</summary>
    public Vector2 Velocity { get; init; }

    /// <summary>Gets whether they face right.</summary>
    public bool FacingRight { get; init; } = true;

    /// <summary>Gets whether they are in the saddle.</summary>
    public bool Mounted { get; init; }

    /// <summary>Gets how far the saddle moves them from where someone standing is drawn, and zero on foot.</summary>
    public Vector2 Seat { get; init; }

    /// <summary>Gets whether their mount is galloping.</summary>
    public bool Galloping { get; init; }

    /// <summary>Gets how conspicuous their movement makes them.</summary>
    public Stance Stance { get; init; }

    /// <summary>Gets their way of fighting.</summary>
    public PlayStyle Style { get; init; }

    /// <summary>Gets their melee weapon.</summary>
    public Weapon Weapon { get; init; } = Weapon.Sword;

    /// <summary>Gets whether enemies cannot see them.</summary>
    public bool Concealed { get; init; }

    /// <summary>Gets whether they are defeated.</summary>
    public bool Down { get; init; }

    /// <summary>Gets whether they are out of the fight for now, as with a screen open: neither seen nor harmed.</summary>
    public bool Away { get; init; }

    /// <summary>Gets whether they are dodging, and cannot be touched.</summary>
    public bool Evading { get; init; }

    /// <summary>Gets whether they are performing an execution.</summary>
    public bool Executing { get; init; }

    /// <summary>Gets the space they can be hit in.</summary>
    public Rect2 Body { get; init; }

    /// <summary>Gets what is smeared on their blades and arrowheads.</summary>
    public Coating Coating { get; init; }

    /// <summary>Gets their traits that count just now.</summary>
    public TraitSet Traits { get; init; }

    /// <summary>Gets the factor on their melee damage.</summary>
    public float Melee { get; init; } = 1;

    /// <summary>Gets the factor on their arrows' damage.</summary>
    public float Arrows { get; init; } = 1;

    /// <summary>Gets the factor on their spells' damage.</summary>
    public float Spells { get; init; } = 1;

    /// <summary>Gets how well they know each enemy.</summary>
    public MasterySet Mastery { get; init; }

    /// <summary>Gets what their mount does to whoever it rides down.</summary>
    public float TrampleDamage { get; init; }

    /// <summary>Gets the weight of that blow.</summary>
    public HitKind TrampleHit { get; init; }
}
