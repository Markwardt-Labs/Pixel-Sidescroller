namespace Markwardt.PixelSidescroller;

/// <summary>Layout of the player's animation sheet and of the art it is put together from.</summary>
internal static class PlayerSheet
{
    /// <summary>Gets the number of frames in each row.</summary>
    public static int Columns { get; } = 6;

    /// <summary>
    /// Gets the number of rows of drawn poses in the body art; the weapon art stops short of the last three, which hold
    /// the weapon as other poses do. The body art has as many rows again under them, the same poses with the weapon in
    /// the near hand.
    /// </summary>
    public static int PoseRows { get; } = 13;

    /// <summary>
    /// Gets how far on in the body art from a pose the same pose with the weapon in the near hand is.
    /// </summary>
    public static int NearHandArt { get; } = 78;

    /// <summary>
    /// Gets the number of rows of the composed sheet. Its first half is made for facing right: every pose with the
    /// weapon in hand, every pose again with it put away, the frames of putting it away and taking it out, those of
    /// walking behind a guard, then those of striking in mid-air. The second half holds the same frames for facing left,
    /// since the right hand and what hangs at one hip are behind the figure from there.
    /// </summary>
    public static int Rows { get; } = 58;

    /// <summary>Gets how far on from a frame made for facing right the same frame made for facing left is.</summary>
    public static int FarSide { get; } = 174;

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

    /// <summary>Gets the first frame of walking behind a guard, one stride of <see cref="Columns"/> frames.</summary>
    public static int GuardWalkStart { get; } = 159;

    /// <summary>
    /// Gets the first frame of striking in mid-air: raise, strike and follow through from a jump, then the same from a
    /// sprinting leap.
    /// </summary>
    public static int AerialStart { get; } = 165;

    /// <summary>Gets the number of frames that are used for each way of facing.</summary>
    public static int Frames { get; } = 171;

    /// <summary>Gets the width of a frame.</summary>
    public static int CellWidth { get; } = 128;

    /// <summary>Gets the height of a frame.</summary>
    public static int CellHeight { get; } = 96;

    /// <summary>Gets where the feet are in a frame.</summary>
    public static Vector2 Feet { get; } = new(64, 96);

    /// <summary>Gets the point of a hair or hat image that sits on the crown of the head.</summary>
    public static Vector2I PartAnchor { get; } = new(24, 16);

    /// <summary>
    /// Gets the width of a picture of hair or of a hat. A hair image may hold a second picture beside the first, which
    /// is the style as worn under a hat that hides part of it.
    /// </summary>
    public static int PartCell { get; } = 48;

    /// <summary>Gets the width and height of a cell of the art of a weapon put away.</summary>
    public static int StowCell { get; } = 96;

    /// <summary>
    /// Gets the width and height of a picture of a shield. Its art is a row of them: its face, its back, then slung on
    /// the back as upright as each <see cref="Lean"/>.
    /// </summary>
    public static int ShieldCell { get; } = 32;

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

    /// <summary>
    /// Gets how many rows higher than on foot a rider is put together in a frame, so that seated boots, which hang
    /// below where standing feet would be, stay inside it.
    /// </summary>
    public static int RiderRise { get; } = 4;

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

    /// <summary>
    /// Gets the row of the body art for running with a weapon in hand, which is carried low in front instead of swung
    /// with the stride.
    /// </summary>
    public static int CarryRow { get; } = 10;

    /// <summary>Gets the row of the body art for walking behind a guard: the guard above the waist, over a short step.</summary>
    public static int GuardWalkRow { get; } = 11;

    /// <summary>
    /// Gets the row of the body art for striking in mid-air: three frames over the legs of a jump, then three over those
    /// of a sprint.
    /// </summary>
    public static int AerialRow { get; } = 12;

    // The poses whose upper bodies MakeSprites builds the mid-air frames from, which hold the weapon as they do.
    private static IReadOnlyList<int> AerialHeld { get; } = [43, 21, 22, 46, 56, 44];

    // Slumping, finishing and following the third cut through leave the hand so near the floor that a long weapon's
    // head would fall outside the cell: it is held out level there instead, as a thrust is.
    private static IReadOnlyList<int> Low { get; } = [35, 47, 57];

    private static int LevelHeld { get; } = 45;

    // The strikes drawn with the near arm, and what is shown in their place facing left, where the right hand is the far
    // one: other cuts of the same shape, and for those in mid-air the leaps built from those.
    private static IReadOnlyDictionary<int, int> LeftHandedStandIns { get; } = new Dictionary<int, int>
    {
        [21] = 56,
        [22] = 57,
        [46] = 20,
        [54] = 55,
        [58] = 57,
        [166] = 169,
        [167] = 170,
        [168] = 165,
    };

    /// <summary>Gets the frame of the sheet to draw, which is still mirrored when facing left.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="facingRight">The way the figure faces.</param>
    /// <returns>The frame of the sheet.</returns>
    public static int Facing(int frame, bool facingRight) => facingRight ? frame : frame + FarSide;

    /// <summary>
    /// Tells how far forward a pose bends the back, which a weapon slung there slants with: 0 not at all, 1 as walking
    /// or creeping, 2 as sprinting.
    /// </summary>
    /// <param name="pose">The pose of the body art.</param>
    /// <returns>The lean.</returns>
    public static int Lean(int pose)
    {
        int row = pose / Columns;
        return row == SprintRow ? 2 : row == RunRow || row == CrouchRow || row == CarryRow ? 1 : 0;
    }

    /// <summary>Gets the frame of changing the weapon over.</summary>
    /// <param name="legs">Which legs it is done over.</param>
    /// <param name="step">The picture, counted in the order of taking it out.</param>
    /// <returns>The frame.</returns>
    public static int Switching(int legs, int step) => SwitchStart + (legs * SwitchSteps) + step;

    /// <summary>Tells what a frame of the composed sheet is made of.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="weapon">The weapon in hand or put away, which decides how the figure runs and where it is stowed.</param>
    /// <param name="facingRight">
    /// The way the figure faces. The weapon stays in the right hand, which is the near one facing right and the far one
    /// facing left, and a shield in the left.
    /// </param>
    /// <param name="shielded">Whether a shield is carried.</param>
    /// <returns>The plan.</returns>
    public static FramePlan Plan(int frame, Weapon weapon, bool facingRight = true, bool shielded = false)
    {
        // Bare hands with nothing on either arm are the same from either side.
        bool sided = weapon != Weapon.None || shielded;
        if (!facingRight && sided && LeftHandedStandIns.TryGetValue(frame, out int standIn))
        {
            frame = standIn;
        }

        bool nearHanded = facingRight && sided;
        if (frame < Stowed)
        {
            int row = frame / Columns;
            int column = frame % Columns;

            // Running armed has poses of its own, with the weapon held just as it is standing.
            bool carrying = row == RunRow && weapon != Weapon.None;
            int shown = carrying ? (CarryRow * Columns) + column : frame;
            bool level = Low.Contains(frame) && (weapon.Gripped || weapon is Weapon.Axe or Weapon.Hammer or Weapon.Staff or Weapon.Spear);
            int hold = carrying ? IdleRow * Columns : level ? LevelHeld : frame;

            // A haft held in both hands stays in front on the move, where the other hand is on it.
            bool behind = !facingRight && PassesBehind(row, column) && !(weapon.Gripped && (row == RunRow || row == SprintRow));
            return new FramePlan { Pose = shown, Legs = shown, Held = hold, Behind = behind, NearHanded = nearHanded, Braced = true };
        }

        if (frame < SwitchStart)
        {
            return new FramePlan { Pose = frame - Stowed, Legs = frame - Stowed };
        }

        int Of(int row, int column) => (row * Columns) + column;
        if (frame >= AerialStart)
        {
            int leaping = Of(AerialRow, frame - AerialStart);
            return new FramePlan { Pose = leaping, Legs = leaping, Held = AerialHeld[frame - AerialStart], NearHanded = nearHanded, Braced = true };
        }

        if (frame >= GuardWalkStart)
        {
            int walking = Of(GuardWalkRow, frame - GuardWalkStart);

            // The weapon stays exactly as the standing guard holds it.
            return new FramePlan { Pose = walking, Legs = walking, Held = Of(GuardRow, 1), NearHanded = nearHanded, Braced = true };
        }

        bool onBack = weapon.StowsOnBack;
        int legs = (frame - SwitchStart) / SwitchSteps;
        int step = (frame - SwitchStart) % SwitchSteps;
        int under = legs == SwitchStanding ? Of(IdleRow, 0)
            : legs < SwitchCrouching ? Of(RunRow, legs - SwitchRunning)
            : legs == SwitchCrouching ? Of(CrouchRow, 0)
            : legs < SwitchAirborne ? Of(CrouchRow, 2 + legs - SwitchCreeping)
            : Of(JumpRow, 2);

        // The blade leaving its scabbard points down and back, as the sheets draw it late in the stride.
        int trailing = Of(RunRow, 3);

        // Keeping low the whole figure stays as it is, and only the weapon changes places.
        if (legs >= SwitchCrouching && legs < SwitchAirborne)
        {
            // A weapon off the back comes over already facing the way it is held at rest.
            int drawn = onBack ? IdleRow * Columns : trailing;
            return new FramePlan
            {
                Pose = under,
                Legs = under,
                Held = step == 0 ? null : step == 1 ? drawn : under,
                Gripping = step == 0,
                Pulling = step == 1 && !onBack,
                NearHanded = nearHanded,
                Braced = step == 2,
            };
        }

        // Over the shoulder, overhead and forward for the back; to the belt, up across the body and forward for the hip.
        int pose = onBack
            ? step switch { 0 => Of(AttackRow, 2), 1 => Of(CastRow, 1), _ => Of(AttackRow, 1) }
            : step switch { 0 => Of(AttackRow, 0), 1 => Of(CastRow, 0), _ => Of(AttackRow, 1) };
        // A dagger is short enough to be wholly hidden as it trails, so it comes straight out point up.
        bool trails = !onBack && step == 1 && weapon != Weapon.Dagger;
        int? held = step == 0 ? null : trails ? trailing : pose;
        return new FramePlan
        {
            Pose = pose,
            Legs = under,
            Held = held,
            Behind = !facingRight && onBack && step == 1,
            Gripping = !onBack && step == 0,
            Pulling = trails,
            NearHanded = nearHanded,
            Braced = step == 2,
        };
    }

    // Facing left the weapon hand is the far one: its weapon passes behind the body when carried on the move or wound up
    // behind the head.
    private static bool PassesBehind(int row, int column)
        => (row == AttackRow && column == 2)
            || (row == ComboRow && column == 5)
            || row == RunRow
            || row == SprintRow;
}
