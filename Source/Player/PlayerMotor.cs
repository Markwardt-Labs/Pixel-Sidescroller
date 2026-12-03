namespace Markwardt.PixelSidescroller;

/// <summary>Turns the player's commands into movement.</summary>
internal interface IPlayerMotor
{
    /// <summary>Gets whether the player faces right.</summary>
    bool FacingRight { get; }

    /// <summary>Advances one physics step.</summary>
    /// <param name="command">What the player is asking for.</param>
    /// <param name="velocity">The velocity left over from the previous step.</param>
    /// <param name="onFloor">Whether the player is standing on something.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    /// <param name="movement">How an action limits the movement, or null when nothing does.</param>
    /// <returns>The velocity to move with.</returns>
    Vector2 Step(PlayerCommand command, Vector2 velocity, bool onFloor, double delta, Movement? movement = null);

    /// <summary>Turns the player.</summary>
    /// <param name="right">Whether to face right.</param>
    void Face(bool right);

    /// <summary>Forgets any jump in progress and faces right.</summary>
    void Reset();
}

/// <inheritdoc cref="IPlayerMotor" />
[Transient]
internal sealed class PlayerMotor(PlayerSettings settings) : IPlayerMotor
{
    private double coyote;
    private double buffer;
    private bool jumping;

    /// <inheritdoc />
    public bool FacingRight { get; private set; } = true;

    /// <inheritdoc />
    public Vector2 Step(PlayerCommand command, Vector2 velocity, bool onFloor, double delta, Movement? movement = null)
    {
        Movement limits = movement ?? Movement.Free;
        if (limits.CanTurn && command.Move != 0)
        {
            FacingRight = command.Move > 0;
        }

        float target = limits.Rooted && onFloor ? 0 : command.Move * settings.RunSpeed * limits.SpeedFactor;
        float acceleration = (onFloor ? settings.GroundAcceleration : settings.AirAcceleration) * limits.AccelerationFactor;
        float horizontal = Mathf.MoveToward(velocity.X, target, acceleration * (float)delta);
        if (limits.Push != 0)
        {
            horizontal = FacingRight ? limits.Push : -limits.Push;
        }

        float vertical = Mathf.Min(velocity.Y + (settings.Gravity * (float)delta), settings.MaxFallSpeed);

        coyote = onFloor ? settings.CoyoteTime : coyote - delta;
        buffer = command.JumpPressed ? settings.JumpBufferTime : buffer - delta;
        if (buffer > 0 && coyote > 0 && limits.CanJump)
        {
            vertical = -settings.JumpSpeed * limits.JumpFactor;
            buffer = 0;
            coyote = 0;
            jumping = true;
        }
        else if (jumping && !command.JumpHeld && vertical < 0)
        {
            vertical *= settings.JumpCutFactor;
            jumping = false;
        }
        else if (vertical >= 0)
        {
            jumping = false;
        }

        return new Vector2(horizontal, vertical);
    }

    /// <inheritdoc />
    public void Face(bool right) => FacingRight = right;

    /// <inheritdoc />
    public void Reset()
    {
        coyote = 0;
        buffer = 0;
        jumping = false;
        FacingRight = true;
    }
}
