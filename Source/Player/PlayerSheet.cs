namespace Markwardt.PixelSidescroller;

/// <summary>Layout of the player's animation sheet and of the art it is put together from.</summary>
internal static class PlayerSheet
{
    /// <summary>Gets the number of frames in each row.</summary>
    public static int Columns { get; } = 6;

    /// <summary>Gets the number of rows.</summary>
    public static int Rows { get; } = 10;

    /// <summary>Gets the width of a frame.</summary>
    public static int CellWidth { get; } = 128;

    /// <summary>Gets the height of a frame.</summary>
    public static int CellHeight { get; } = 96;

    /// <summary>Gets where the feet are in a frame.</summary>
    public static Vector2 Feet { get; } = new(64, 96);

    /// <summary>Gets the point of a hair or hat image that sits on the crown of the head.</summary>
    public static Vector2I PartAnchor { get; } = new(24, 16);

    /// <summary>Gets the width and height of a frame of a weapon sheet.</summary>
    public static int WeaponCell { get; } = 96;

    /// <summary>Gets the point of a weapon frame that sits in the hand.</summary>
    public static Vector2I WeaponGrip { get; } = new(48, 48);

    /// <summary>Gets the distance from the top of the head down to the waist.</summary>
    public static int TorsoHeight { get; } = 27;

    /// <summary>Gets the point of a seated-legs image that sits at the waist.</summary>
    public static Vector2I SeatHip { get; } = new(12, 2);

    /// <summary>Gets the height of a standing frame's waist, which a rider puts on the saddle.</summary>
    public static int WaistLine { get; } = 76;

    /// <summary>Gets the row of the standing loop.</summary>
    public static int IdleRow { get; } = 0;

    /// <summary>Gets the row of the running loop.</summary>
    public static int RunRow { get; } = 1;

    /// <summary>Gets the row of crouch, take-off, rise, apex, fall and landing poses.</summary>
    public static int JumpRow { get; } = 2;

    /// <summary>Gets the row of the weapon swing: ready, raise, wind up, strike, follow through, recover.</summary>
    public static int AttackRow { get; } = 3;

    /// <summary>Gets the row of keeping low: two still frames, then four of creeping.</summary>
    public static int CrouchRow { get; } = 4;

    /// <summary>Gets the row of raising guard, guarding, taking a blow, flinching, falling to a knee and slumping.</summary>
    public static int GuardRow { get; } = 5;

    /// <summary>Gets the row of the bow: lift, half draw, full draw, loose, then drawn and loosed upward.</summary>
    public static int BowRow { get; } = 6;

    /// <summary>Gets the row of casting (gather, raise, thrust, both hands) and finishing (lunge, stab).</summary>
    public static int CastRow { get; } = 7;

    /// <summary>Gets the row of the sprinting loop: two strides of contact, passing and flight.</summary>
    public static int SprintRow { get; } = 8;

    /// <summary>
    /// Gets the row of the rest of the combo: rising cut and its follow-through, finishing cut and its
    /// follow-through, the first cut's follow-through, and the glint of the finisher wound up.
    /// </summary>
    public static int ComboRow { get; } = 9;
}
