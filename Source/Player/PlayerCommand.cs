namespace Markwardt.PixelSidescroller;

/// <summary>What the player is asking for during one physics step.</summary>
/// <param name="Move">Horizontal direction, from -1 (left) to 1 (right).</param>
/// <param name="JumpPressed">Whether jump was pressed during this step.</param>
/// <param name="JumpHeld">Whether jump is being held.</param>
/// <param name="AttackPressed">Whether attack was pressed during this step.</param>
internal readonly record struct PlayerCommand(float Move, bool JumpPressed, bool JumpHeld, bool AttackPressed)
{
    /// <summary>Gets whether attack is being held.</summary>
    public bool AttackHeld { get; init; }

    /// <summary>Gets whether the secondary action was pressed during this step.</summary>
    public bool SecondaryPressed { get; init; }

    /// <summary>Gets whether the secondary action is being held.</summary>
    public bool SecondaryHeld { get; init; }

    /// <summary>Gets whether the special action was pressed during this step.</summary>
    public bool SpecialPressed { get; init; }

    /// <summary>Gets whether the extra action was pressed during this step.</summary>
    public bool ExtraPressed { get; init; }

    /// <summary>Gets whether sprint is being held.</summary>
    public bool Sprint { get; init; }

    /// <summary>Gets whether crouch, which also aims down, is being held.</summary>
    public bool Crouch { get; init; }

    /// <summary>Gets whether the mount's attack was pressed during this step.</summary>
    public bool MountAttackPressed { get; init; }

    /// <summary>Gets whether using the item at hand was pressed during this step.</summary>
    public bool UsePressed { get; init; }

    /// <summary>Gets whether dodge was pressed during this step.</summary>
    public bool DodgePressed { get; init; }

    /// <summary>Gets whether putting the weapon away or taking it out was pressed during this step.</summary>
    public bool SheathePressed { get; init; }

    /// <summary>Gets whether aim up is being held.</summary>
    public bool AimUp { get; init; }

    /// <summary>
    /// Gets where the pointer is from the point a bow turns about, x toward the way faced and y upward. Null when aiming
    /// is done with keys or a stick.
    /// </summary>
    public Vector2? AimAt { get; init; }

    /// <summary>Gets whether the style's art was called for during this step.</summary>
    public bool ArtPressed { get; init; }

    /// <summary>Adds the presses of an earlier step that could not be acted on, keeping what is held now.</summary>
    /// <param name="earlier">The earlier command.</param>
    /// <returns>This command with those presses.</returns>
    public PlayerCommand Remembering(PlayerCommand earlier)
        => this with
        {
            JumpPressed = JumpPressed || earlier.JumpPressed,
            AttackPressed = AttackPressed || earlier.AttackPressed,
            SecondaryPressed = SecondaryPressed || earlier.SecondaryPressed,
            SpecialPressed = SpecialPressed || earlier.SpecialPressed,
            ExtraPressed = ExtraPressed || earlier.ExtraPressed,
            MountAttackPressed = MountAttackPressed || earlier.MountAttackPressed,
            UsePressed = UsePressed || earlier.UsePressed,
            DodgePressed = DodgePressed || earlier.DodgePressed,
            SheathePressed = SheathePressed || earlier.SheathePressed,
            ArtPressed = ArtPressed || earlier.ArtPressed,
        };
}
