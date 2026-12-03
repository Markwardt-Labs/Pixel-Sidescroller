namespace Markwardt.PixelSidescroller;

/// <summary>Tuning values for the player, in pixels and seconds.</summary>
internal sealed record PlayerSettings
{
    /// <summary>Gets the top horizontal speed.</summary>
    public float RunSpeed { get; init; } = 140;

    /// <summary>Gets how fast horizontal speed changes on the ground.</summary>
    public float GroundAcceleration { get; init; } = 1200;

    /// <summary>Gets how fast horizontal speed changes in the air.</summary>
    public float AirAcceleration { get; init; } = 800;

    /// <summary>Gets the upward speed a jump starts with.</summary>
    public float JumpSpeed { get; init; } = 390;

    /// <summary>Gets what the upward speed of a jump taken at a sprint is multiplied by.</summary>
    public float SprintJumpFactor { get; init; } = 1.08f;

    /// <summary>Gets the downward acceleration.</summary>
    public float Gravity { get; init; } = 980;

    /// <summary>Gets the fastest the player can fall.</summary>
    public float MaxFallSpeed { get; init; } = 500;

    /// <summary>Gets the share of upward speed kept when the jump button is released early.</summary>
    public float JumpCutFactor { get; init; } = 0.45f;

    /// <summary>Gets how long after walking off a ledge a jump is still allowed.</summary>
    public double CoyoteTime { get; init; } = 0.1;

    /// <summary>Gets how long a jump pressed just before landing is remembered.</summary>
    public double JumpBufferTime { get; init; } = 0.12;
}
