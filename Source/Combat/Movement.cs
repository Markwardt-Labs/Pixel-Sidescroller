namespace Markwardt.PixelSidescroller;

/// <summary>How an action limits or drives the player's movement.</summary>
internal sealed record Movement
{
    /// <summary>Gets movement with nothing limiting it.</summary>
    public static Movement Free { get; } = new();

    /// <summary>Gets the share of running speed available.</summary>
    public float SpeedFactor { get; init; } = 1;

    /// <summary>Gets whether the player is held in place while on the ground.</summary>
    public bool Rooted { get; init; }

    /// <summary>Gets whether a jump may start.</summary>
    public bool CanJump { get; init; } = true;

    /// <summary>Gets whether the player may turn around.</summary>
    public bool CanTurn { get; init; } = true;

    /// <summary>Gets a forward speed that overrides steering, or 0 for none.</summary>
    public float Push { get; init; }
}
