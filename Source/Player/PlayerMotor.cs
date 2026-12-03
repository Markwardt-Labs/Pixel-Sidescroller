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

    /// <summary>Forgets any jump or sprint in progress and faces right.</summary>
    void Reset();
}

/// <inheritdoc cref="IPlayerMotor" />
[Transient]
internal sealed class PlayerMotor(PlayerSettings settings) : IPlayerMotor
{
    private double coyote;
    private double buffer;
    private bool jumping;

    // Signed speeds, 0 for none: the sprint last had underfoot, and the one a leap is carrying through the air.
    private float stride;
    private float leap;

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

        float pace = settings.RunSpeed * limits.SpeedFactor;
        if (onFloor)
        {
            // Only a sprint that has outpaced a run counts, so not one just begun or pressed against a wall.
            bool striding = limits.Sprinting && Math.Abs(velocity.X) > settings.RunSpeed && velocity.X * command.Move > 0;
            stride = striding ? Math.Sign(velocity.X) * pace : 0;
            leap = 0;
        }
        else if (command.Move * leap <= 0 || limits.SpeedFactor < 1 || limits.Push != 0)
        {
            leap = 0;
        }

        float target = limits.Rooted && onFloor ? 0 : command.Move * Math.Max(pace, Math.Abs(leap));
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
            leap = command.Move * stride > 0 ? stride : 0;
            vertical = -settings.JumpSpeed * limits.JumpFactor * (leap != 0 ? settings.SprintJumpFactor : 1);

            // Just off a ledge the sprint has already begun to fade, so the leap takes it up again.
            if (!onFloor && leap != 0)
            {
                horizontal = leap;
            }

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
        stride = 0;
        leap = 0;
        FacingRight = true;
    }
}
