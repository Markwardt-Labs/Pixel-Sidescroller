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

    /// <summary>Gets whether the player is sprinting on foot, so that a jump from here is a leap.</summary>
    public bool Sprinting { get; init; }

    /// <summary>Gets what the jumping speed is multiplied by.</summary>
    public float JumpFactor { get; init; } = 1;

    /// <summary>Gets what the acceleration is multiplied by.</summary>
    public float AccelerationFactor { get; init; } = 1;

    /// <summary>Combines the limits of a mount with those of its rider's action.</summary>
    /// <param name="rider">The rider's limits, or null when nothing limits them.</param>
    /// <returns>Movement bound by both, with the mount's push taking precedence.</returns>
    public Movement With(Movement? rider)
        => rider is null ? this : new Movement
        {
            SpeedFactor = SpeedFactor * rider.SpeedFactor,
            Rooted = Rooted || rider.Rooted,
            CanJump = CanJump && rider.CanJump,
            CanTurn = CanTurn && rider.CanTurn,
            Sprinting = Sprinting || rider.Sprinting,
            Push = Push != 0 ? Push : rider.Push,
            JumpFactor = JumpFactor * rider.JumpFactor,
            AccelerationFactor = AccelerationFactor * rider.AccelerationFactor,
        };
}
