namespace Markwardt.PixelSidescroller;

/// <summary>Picks the frame of the player's sprite sheet to show.</summary>
internal interface IPlayerAnimator
{
    /// <summary>Advances the animation.</summary>
    /// <param name="velocity">How the player is moving.</param>
    /// <param name="onFloor">Whether the player is standing on something.</param>
    /// <param name="pose">What the player's body is doing beyond ordinary movement.</param>
    /// <param name="delta">Seconds since the previous update.</param>
    /// <returns>The frame index in a sheet of <see cref="PlayerSheet.Columns"/> columns.</returns>
    int Update(Vector2 velocity, bool onFloor, PlayerPose pose, double delta);
}

/// <inheritdoc cref="IPlayerAnimator" />
[Transient]
internal sealed class PlayerAnimator : IPlayerAnimator
{
    private readonly float sprintSpeed = 160;

    // How far the body goes in one frame of walking behind a guard, so that the feet do not slide.
    private readonly double guardStep = 4;
    private double walked;
    private double elapsed;
    private double landing;
    private int row = PlayerSheet.IdleRow;
    private bool airborne;
    private bool leapt;
    private PlayerPose last;

    /// <inheritdoc />
    public int Update(Vector2 velocity, bool onFloor, PlayerPose pose, double delta)
    {
        landing = airborne && onFloor ? 0.08 : landing - delta;
        airborne = !onFloor;
        bool running = Mathf.Abs(velocity.X) > 5;

        // Whether a blow came out of a sprint is settled as it begins, so that it does not change halfway through.
        if (pose.Kind != last.Kind || pose.Variant != last.Variant || pose.Progress < last.Progress)
        {
            leapt = Mathf.Abs(velocity.X) > sprintSpeed;
        }

        last = pose;

        if (pose.Kind is PoseKind.Sheathe or PoseKind.Unsheathe)
        {
            return Change(pose, running, onFloor, delta);
        }

        // Once the guard is up, it is carried along on walking legs. A rider's mount does the walking.
        if (pose is { Kind: PoseKind.Guard, Progress: >= 0.5f, Mounted: false, Stowed: false } && running && onFloor)
        {
            return Walk(velocity.X * (pose.FacingLeft ? -1 : 1), delta);
        }

        walked = 0;

        // A blow struck off the ground has its own pictures, since those of the standing swing have planted feet.
        if (pose is { Kind: PoseKind.AirStrike or PoseKind.Strike, Mounted: false, Stowed: false } && !onFloor)
        {
            return Leap(pose, delta);
        }

        // With the weapon put away, every other picture is its twin with the weapon on the back or hip.
        return Pick(velocity, running, onFloor, pose, delta) + (pose.Stowed ? PlayerSheet.Stowed : 0);
    }

    // The stride is measured in ground covered, so it keeps pace with any speed and runs backwards when backing away.
    private int Walk(float forward, double delta)
    {
        Enter(PlayerSheet.GuardWalkRow, delta);
        walked += forward * delta;
        return PlayerSheet.GuardWalkStart + Mathf.PosMod((int)Math.Floor(walked / guardStep), PlayerSheet.Columns);
    }

    private int Leap(PlayerPose pose, double delta)
    {
        Enter(PlayerSheet.AerialRow, delta);

        // Raise, strike and follow through. A rogue's blow keeps its own beats.
        int step = pose.Kind == PoseKind.AirStrike
            ? Spread(pose, 0, 1, 2)
            : SwingBeats.Combo[pose.Variant].Beat(pose.Progress) switch { 0 or 1 => 0, 2 => 1, _ => 2 };
        return PlayerSheet.AerialStart + (leapt ? 3 : 0) + step;
    }

    // The arms change the weapon over while the legs carry on with whatever they are doing.
    private int Change(PlayerPose pose, bool running, bool onFloor, double delta)
    {
        bool low = pose.Variant == 1;
        int motion = low ? PlayerSheet.CrouchRow : !onFloor ? PlayerSheet.JumpRow : running ? PlayerSheet.RunRow : PlayerSheet.IdleRow;
        Enter(motion, delta);
        int legs = low ? running ? PlayerSheet.SwitchCreeping + ((int)(elapsed * 7) % 4) : PlayerSheet.SwitchCrouching
            : !onFloor ? PlayerSheet.SwitchAirborne
            : running ? PlayerSheet.SwitchRunning + ((int)(elapsed * 11) % PlayerSheet.Columns)
            : PlayerSheet.SwitchStanding;

        // The pictures are in the order of taking the weapon out, and putting it away plays them backwards.
        int last = PlayerSheet.SwitchSteps - 1;
        int step = Math.Clamp((int)(pose.Progress * PlayerSheet.SwitchSteps), 0, last);
        return PlayerSheet.Switching(legs, pose.Kind == PoseKind.Unsheathe ? step : last - step);
    }

    private int Pick(Vector2 velocity, bool running, bool onFloor, PlayerPose pose, double delta)
    {
        if (pose.Kind == PoseKind.Crouch)
        {
            Enter(PlayerSheet.CrouchRow, delta);
            return Frame(PlayerSheet.CrouchRow, running ? 2 + ((int)(elapsed * 7) % 4) : (int)(elapsed * 2) % 2);
        }

        if (pose.Kind != PoseKind.None)
        {
            (int sheetRow, int column) = Act(pose);
            Enter(sheetRow, delta);
            return Frame(sheetRow, column);
        }

        if (!onFloor)
        {
            Enter(PlayerSheet.JumpRow, delta);
            int jump = velocity.Y switch
            {
                < -150 => 1,
                < -40 => 2,
                < 60 => 3,
                _ => 4,
            };
            return Frame(PlayerSheet.JumpRow, jump);
        }

        // Only a sprint is this fast on foot, so one that runs out of stamina or meets a wall drops out by itself.
        if (Mathf.Abs(velocity.X) > sprintSpeed)
        {
            Enter(PlayerSheet.SprintRow, delta);
            return Frame(PlayerSheet.SprintRow, (int)(elapsed * 14) % PlayerSheet.Columns);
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

    private (int Row, int Column) Act(PlayerPose pose)
    {
        int swing = PlayerSheet.AttackRow;
        int guard = PlayerSheet.GuardRow;
        int bow = PlayerSheet.BowRow;
        int cast = PlayerSheet.CastRow;
        return pose.Kind switch
        {
            PoseKind.Strike => Blow(pose),
            // A rider cannot lunge, so the heavy blow ends in an ordinary follow-through.
            PoseKind.Heavy => pose.Progress < 0.55f ? (cast, 1) : pose.Progress < 0.7f ? (swing, 3) : pose.Mounted ? (swing, 4) : (cast, 5),
            PoseKind.DashStrike => pose.Mounted ? pose.Progress < 0.35f ? (swing, 1) : (cast, 2) : (cast, pose.Progress < 0.35f ? 4 : 2),
            PoseKind.AirStrike => (swing, Spread(pose, 2, 3, 4)),
            PoseKind.Guard => (guard, pose.Progress < 0.5f ? 0 : 1),
            PoseKind.GuardImpact => (guard, 2),
            PoseKind.Hurt => (guard, 3),
            PoseKind.Down => (guard, pose.Progress < 0.5f ? 4 : 5),
            PoseKind.Draw when pose.Variant == 1 => (bow, 4),
            PoseKind.Draw => (bow, pose.Progress < 0.25f ? 0 : pose.Progress < 0.9f ? 1 : 2),
            PoseKind.Loose when pose.Variant == 1 => (bow, pose.Progress < 0.4f ? 4 : 5),
            PoseKind.Loose => (bow, 3),
            PoseKind.Hawk => (bow, pose.Progress < 0.15f ? 1 : pose.Progress < 0.55f ? 2 : 3),
            // Held out through the spin, which the figure's turning about carries round.
            PoseKind.Whirl => (swing, (int)(pose.Progress * 12) % 2 == 0 ? 2 : 3),
            // The deeper lean of the second release would show standing legs below the saddle.
            PoseKind.Cast => (cast, pose.Progress < 0.4f ? (pose.Variant is 0 ? 0 : 1) : pose.Variant is 1 or 3 && !pose.Mounted ? 3 : 2),
            PoseKind.Execute => (cast, pose.Progress < 0.5f ? 4 : 5),
            PoseKind.Drink => (cast, pose.Progress < 0.4f ? 0 : 1),
            PoseKind.Dodge when pose.Progress >= 0.7f => (PlayerSheet.JumpRow, 5),
            PoseKind.Dodge when pose.Variant == 1 => (PlayerSheet.JumpRow, 3),
            PoseKind.Dodge => (PlayerSheet.SprintRow, 2),
            _ => (PlayerSheet.IdleRow, 0),
        };
    }

    private (int Row, int Column) Blow(PlayerPose pose)
    {
        int swing = PlayerSheet.AttackRow;
        int combo = PlayerSheet.ComboRow;

        // Raise, hold, smear, follow-through and recover. A rider cannot lunge, so the finisher stays upright.
        (int Row, int Column)[] frames = pose.Variant switch
        {
            1 => [(swing, 4), (swing, 4), (combo, 0), (combo, 1), (swing, 5)],
            2 => [(swing, 1), (combo, 5), pose.Mounted ? (swing, 3) : (combo, 2), pose.Mounted ? (combo, 4) : (combo, 3), (swing, 5)],
            _ => [(swing, 1), (swing, 2), (swing, 3), (combo, 4), (swing, 5)],
        };
        return frames[SwingBeats.Combo[pose.Variant].Beat(pose.Progress)];
    }

    private int Spread(PlayerPose pose, params int[] columns) => columns[Math.Clamp((int)(pose.Progress * columns.Length), 0, columns.Length - 1)];

    private void Enter(int next, double delta)
    {
        elapsed = next == row ? elapsed + delta : 0;
        row = next;
    }

    private int Frame(int sheetRow, int column) => (sheetRow * PlayerSheet.Columns) + column;
}
