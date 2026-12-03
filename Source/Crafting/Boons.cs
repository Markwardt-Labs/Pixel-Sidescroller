namespace Markwardt.PixelSidescroller;

/// <summary>What forged gear and potions do to a fight.</summary>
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
}
