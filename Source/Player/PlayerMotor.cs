namespace Markwardt.PixelSidescroller;

/// <summary>Turns the player's commands into movement.</summary>
internal interface IPlayerMotor
{
    /// <summary>Gets how far through the current sword swing the player is (0 to 1), or null when not attacking.</summary>
    float? AttackProgress { get; }

    /// <summary>Gets whether the player faces right.</summary>
    bool FacingRight { get; }

    /// <summary>Advances one physics step.</summary>
    /// <param name="command">What the player is asking for.</param>
    /// <param name="velocity">The velocity left over from the previous step.</param>
    /// <param name="onFloor">Whether the player is standing on something.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    /// <returns>The velocity to move with.</returns>
    Vector2 Step(PlayerCommand command, Vector2 velocity, bool onFloor, double delta);

    /// <summary>Turns the player.</summary>
    /// <param name="right">Whether to face right.</param>
    void Face(bool right);

    /// <summary>Forgets any jump or attack in progress and faces right.</summary>
    void Reset();
}

/// <inheritdoc cref="IPlayerMotor" />
[Transient]
internal sealed class PlayerMotor(PlayerSettings settings) : IPlayerMotor
{
    private double coyote;
    private double buffer;
    private double attackElapsed;
    private bool attacking;
    private bool jumping;

    /// <inheritdoc />
    public float? AttackProgress => attacking ? (float)(attackElapsed / settings.AttackDuration) : null;

    /// <inheritdoc />
    public bool FacingRight { get; private set; } = true;

    /// <inheritdoc />
    public Vector2 Step(PlayerCommand command, Vector2 velocity, bool onFloor, double delta)
    {
        UpdateAttack(command, delta);
        if (!attacking && command.Move != 0)
        {
            FacingRight = command.Move > 0;
        }

        bool rooted = attacking && onFloor;
        float target = rooted ? 0 : command.Move * settings.RunSpeed;
        float acceleration = onFloor ? settings.GroundAcceleration : settings.AirAcceleration;
        float horizontal = Mathf.MoveToward(velocity.X, target, acceleration * (float)delta);
        float vertical = Mathf.Min(velocity.Y + (settings.Gravity * (float)delta), settings.MaxFallSpeed);

        coyote = onFloor ? settings.CoyoteTime : coyote - delta;
        buffer = command.JumpPressed ? settings.JumpBufferTime : buffer - delta;
        if (buffer > 0 && coyote > 0 && !rooted)
        {
            vertical = -settings.JumpSpeed;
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
        attackElapsed = 0;
        attacking = false;
        jumping = false;
        FacingRight = true;
    }

    private void UpdateAttack(PlayerCommand command, double delta)
    {
        if (attacking)
        {
            attackElapsed += delta;
            attacking = attackElapsed < settings.AttackDuration;
        }

        if (!attacking && command.AttackPressed)
        {
            attacking = true;
            attackElapsed = 0;
        }
    }
}
