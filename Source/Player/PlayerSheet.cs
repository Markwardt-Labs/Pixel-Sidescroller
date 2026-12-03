namespace Markwardt.PixelSidescroller;

/// <summary>Layout of the player's animation sheet and of the art it is put together from.</summary>
internal static class PlayerSheet
{
    /// <summary>Gets the number of frames in each row.</summary>
    public static int Columns { get; } = 6;

    /// <summary>Gets the number of rows of poses in the body and weapon art.</summary>
    public static int PoseRows { get; } = 10;

    /// <summary>
    /// Gets the number of rows of the composed sheet: every pose with the weapon in hand, every pose again with it put
    /// away, then the frames of putting it away and taking it out.
    /// </summary>
    public static int Rows { get; } = 27;

    /// <summary>Gets how far on from a pose with the weapon in hand the same pose with it put away is.</summary>
    public static int Stowed { get; } = 60;

    /// <summary>Gets the first frame of changing the weapon over.</summary>
    public static int SwitchStart { get; } = 120;

    /// <summary>Gets the pictures of taking a weapon out: the reach, the pull and the swing forward.</summary>
    public static int SwitchSteps { get; } = 3;

    /// <summary>Gets the legs that weapon is taken out over when standing.</summary>
    public static int SwitchStanding { get; } = 0;

    /// <summary>Gets the first of the six running legs.</summary>
    public static int SwitchRunning { get; } = 1;

    /// <summary>Gets the legs of keeping still and low.</summary>
    public static int SwitchCrouching { get; } = 7;

    /// <summary>Gets the first of the four creeping legs.</summary>
    public static int SwitchCreeping { get; } = 8;

    /// <summary>Gets the legs of being off the ground.</summary>
    public static int SwitchAirborne { get; } = 12;

    /// <summary>Gets the number of frames in the composed sheet that are used.</summary>
    public static int Frames { get; } = 159;

    /// <summary>Gets the width of a frame.</summary>
    public static int CellWidth { get; } = 128;

    /// <summary>Gets the height of a frame.</summary>
    public static int CellHeight { get; } = 96;

    /// <summary>Gets where the feet are in a frame.</summary>
    public static Vector2 Feet { get; } = new(64, 96);

    /// <summary>Gets the point of a hair or hat image that sits on the crown of the head.</summary>
    public static Vector2I PartAnchor { get; } = new(24, 16);

    /// <summary>Gets the width and height of a cell of the art of a weapon put away.</summary>
    public static int StowCell { get; } = 96;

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

    /// <summary>Gets the frame of changing the weapon over.</summary>
    /// <param name="legs">Which legs it is done over.</param>
    /// <param name="step">The picture, counted in the order of taking it out.</param>
    /// <returns>The frame.</returns>
    public static int Switching(int legs, int step) => SwitchStart + (legs * SwitchSteps) + step;

    /// <summary>Tells what a frame of the composed sheet is made of.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="onBack">Whether the weapon is put away on the back rather than at the hip.</param>
    /// <returns>The plan.</returns>
    public static FramePlan Plan(int frame, bool onBack)
    {
        if (frame < Stowed)
        {
            return new FramePlan { Pose = frame, Legs = frame, Held = frame, Behind = PassesBehind(frame / Columns, frame % Columns) };
        }

        if (frame < SwitchStart)
        {
            return new FramePlan { Pose = frame - Stowed, Legs = frame - Stowed };
        }

        int legs = (frame - SwitchStart) / SwitchSteps;
        int step = (frame - SwitchStart) % SwitchSteps;
        int Of(int row, int column) => (row * Columns) + column;
        int under = legs == SwitchStanding ? Of(IdleRow, 0)
            : legs < SwitchCrouching ? Of(RunRow, legs - SwitchRunning)
            : legs == SwitchCrouching ? Of(CrouchRow, 0)
            : legs < SwitchAirborne ? Of(CrouchRow, 2 + legs - SwitchCreeping)
            : Of(JumpRow, 2);

        // The blade leaving its scabbard lies as it does trailed behind a runner.
        int trailing = Of(RunRow, 3);

        // Keeping low the whole figure stays as it is, and only the weapon changes places.
        if (legs >= SwitchCrouching && legs < SwitchAirborne)
        {
            return new FramePlan { Pose = under, Legs = under, Held = step == 0 ? null : step == 1 ? trailing : under, Gripping = step == 0 };
        }

        // Over the shoulder, overhead and forward for the back; to the belt, up across the body and forward for the hip.
        int pose = onBack
            ? step switch { 0 => Of(AttackRow, 2), 1 => Of(CastRow, 1), _ => Of(AttackRow, 1) }
            : step switch { 0 => Of(AttackRow, 0), 1 => Of(CastRow, 0), _ => Of(AttackRow, 1) };
        int? held = step == 0 ? null : step == 1 && !onBack ? trailing : pose;
        return new FramePlan { Pose = pose, Legs = under, Held = held, Behind = onBack && step == 1, Gripping = !onBack && step == 0 };
    }

    // The weapon hand is the far one: its weapon passes behind the body when swung back or carried in a sprint,
    // as does any weapon wound up behind the head.
    private static bool PassesBehind(int row, int column)
        => (row == AttackRow && column == 2)
            || (row == ComboRow && column == 5)
            || (row == RunRow && column >= Columns / 2)
            || row == SprintRow;
}
