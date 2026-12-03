namespace Markwardt.PixelSidescroller;

/// <summary>Picks the frame of the player's sprite sheet to show.</summary>
internal interface IPlayerAnimator
{
    /// <summary>Advances the animation.</summary>
    /// <param name="velocity">How the player is moving.</param>
    /// <param name="onFloor">Whether the player is standing on something.</param>
    /// <param name="attackProgress">How far through a sword swing the player is, or null when not attacking.</param>
    /// <param name="delta">Seconds since the previous update.</param>
    /// <returns>The frame index in a sheet of <see cref="PlayerSheet.Columns"/> columns.</returns>
    int Update(Vector2 velocity, bool onFloor, float? attackProgress, double delta);
}

/// <inheritdoc cref="IPlayerAnimator" />
[Transient]
internal sealed class PlayerAnimator : IPlayerAnimator
{
    private double elapsed;
    private double landing;
    private int row = PlayerSheet.IdleRow;
    private bool airborne;

    /// <inheritdoc />
    public int Update(Vector2 velocity, bool onFloor, float? attackProgress, double delta)
    {
        landing = airborne && onFloor ? 0.08 : landing - delta;
        airborne = !onFloor;
        bool running = Mathf.Abs(velocity.X) > 5;

        if (attackProgress is float progress)
        {
            Enter(PlayerSheet.AttackRow, delta);
            return Frame(PlayerSheet.AttackRow, Mathf.Clamp((int)(progress * PlayerSheet.Columns), 0, PlayerSheet.Columns - 1));
        }

        if (!onFloor)
        {
            Enter(PlayerSheet.JumpRow, delta);
            int pose = velocity.Y switch
            {
                < -150 => 1,
                < -40 => 2,
                < 60 => 3,
                _ => 4,
            };
            return Frame(PlayerSheet.JumpRow, pose);
        }

        if (running)
        {
            Enter(PlayerSheet.RunRow, delta);
            return Frame(PlayerSheet.RunRow, (int)(elapsed * 11) % PlayerSheet.Columns);
        }

        if (landing > 0)
        {
            Enter(PlayerSheet.JumpRow, delta);
            return Frame(PlayerSheet.JumpRow, 5);
        }

        Enter(PlayerSheet.IdleRow, delta);
        return Frame(PlayerSheet.IdleRow, (int)(elapsed * 5) % PlayerSheet.Columns);
    }

    private void Enter(int next, double delta)
    {
        elapsed = next == row ? elapsed + delta : 0;
        row = next;
    }

    private int Frame(int sheetRow, int column) => (sheetRow * PlayerSheet.Columns) + column;
}
