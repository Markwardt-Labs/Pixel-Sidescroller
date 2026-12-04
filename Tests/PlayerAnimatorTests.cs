namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks which sheet frame is shown for movement and for each pose.</summary>
internal sealed class PlayerAnimatorTests(Node testScene) : TestClass(testScene)
{
    private int Row(int frame) => frame / PlayerSheet.Columns;

    private int Show(PoseKind kind, float progress = 0, int variant = 0)
        => new PlayerAnimator().Update(Vector2.Zero, true, new PlayerPose(kind, progress, variant), 0.016);

    private int At(int row, int column) => (row * PlayerSheet.Columns) + column;

    // The frame in the middle of each beat of a blow; a beat that takes no time shows whatever follows it.
    private IReadOnlyList<int> Beats(int variant)
    {
        SwingBeats beats = SwingBeats.Combo[variant];
        double[] lengths = [beats.Raise, beats.Hold, beats.Smear, beats.Follow, beats.Recover];
        return [.. lengths.Select((length, i) => Show(PoseKind.Strike, (float)((lengths.Take(i).Sum() + (length / 2)) / beats.Length), variant))];
    }

    /// <summary>Standing uses the idle row and running the run row.</summary>
    [Test]
    public void PicksIdleAndRun()
    {
        PlayerAnimator animator = new();

        Row(animator.Update(Vector2.Zero, true, default, 0.016)).ShouldBe(PlayerSheet.IdleRow);
        Row(animator.Update(new Vector2(140, 0), true, default, 0.016)).ShouldBe(PlayerSheet.RunRow);
    }

    /// <summary>Moving faster than a run shows the sprint's own frames, cycling through the whole row either way.</summary>
    [Test]
    public void SprintsWithItsOwnFrames()
    {
        PlayerAnimator animator = new();
        HashSet<int> shown = [];

        for (int step = 0; step < 60; step++)
        {
            shown.Add(animator.Update(new Vector2(step < 30 ? 217 : -217, 0), true, default, 0.016));
        }

        shown.Order().ShouldBe(Enumerable.Range(At(PlayerSheet.SprintRow, 0), PlayerSheet.Columns));
        Row(animator.Update(new Vector2(140, 0), true, default, 0.016)).ShouldBe(PlayerSheet.RunRow);
        Row(animator.Update(new Vector2(217, 0), false, default, 0.016)).ShouldBe(PlayerSheet.JumpRow);
        Row(animator.Update(new Vector2(217, 0), true, new PlayerPose(PoseKind.Hurt), 0.016)).ShouldBe(PlayerSheet.GuardRow);
    }

    /// <summary>A raised guard walks as it moves, a frame for every few pixels, and stands when still.</summary>
    [Test]
    public void WalksBehindAGuard()
    {
        PlayerAnimator animator = new();
        PlayerPose guard = new(PoseKind.Guard, 1);
        int standing = At(PlayerSheet.GuardRow, 1);
        int[] stride = [.. Enumerable.Range(PlayerSheet.GuardWalkStart, PlayerSheet.Columns)];

        // Starting half way through a frame's worth of ground keeps rounding away from the changes of frame.
        animator.Update(new Vector2(40, 0), true, guard, 0.05).ShouldBe(stride[0]);
        List<int> shown = [.. Enumerable.Range(0, 7).Select(_ => animator.Update(new Vector2(40, 0), true, guard, 0.1))];

        shown.ShouldBe([stride[1], stride[2], stride[3], stride[4], stride[5], stride[0], stride[1]]);
        animator.Update(Vector2.Zero, true, guard, 0.1).ShouldBe(standing);
        animator.Update(new Vector2(-40, 0), true, guard with { FacingLeft = true }, 0.05).ShouldBe(stride[0]);
        animator.Update(new Vector2(-40, 0), true, guard with { FacingLeft = true }, 0.1).ShouldBe(stride[1]);
    }

    /// <summary>Backing away behind a guard takes the same stride in reverse.</summary>
    [Test]
    public void BacksAwayBehindAGuard()
    {
        PlayerAnimator animator = new();
        PlayerPose guard = new(PoseKind.Guard, 1);

        List<int> shown = [.. Enumerable.Range(0, 3).Select(_ => animator.Update(new Vector2(-40, 0), true, guard, 0.1) - PlayerSheet.GuardWalkStart)];

        shown.ShouldBe([5, 4, 3]);
    }

    /// <summary>Only a guard already raised, on foot and moving along the ground, walks.</summary>
    [Test]
    public void WalksOnlyWhenOnItsFeet()
    {
        Vector2 moving = new(40, 0);
        PlayerPose guard = new(PoseKind.Guard, 1);

        new PlayerAnimator().Update(moving, true, new PlayerPose(PoseKind.Guard, 0.2f), 0.1).ShouldBe(At(PlayerSheet.GuardRow, 0));
        new PlayerAnimator().Update(moving, false, guard, 0.1).ShouldBe(At(PlayerSheet.GuardRow, 1));
        new PlayerAnimator().Update(moving, true, guard with { Mounted = true }, 0.1).ShouldBe(At(PlayerSheet.GuardRow, 1));
        new PlayerAnimator().Update(moving, true, new PlayerPose(PoseKind.GuardImpact), 0.1).ShouldBe(At(PlayerSheet.GuardRow, 2));
    }

    /// <summary>The airborne pose follows vertical speed, and landing shows briefly.</summary>
    [Test]
    public void PicksJumpPoseByVerticalSpeed()
    {
        PlayerAnimator animator = new();
        int start = PlayerSheet.JumpRow * PlayerSheet.Columns;

        animator.Update(new Vector2(0, -300), false, default, 0.016).ShouldBe(start + 1);
        animator.Update(new Vector2(0, -100), false, default, 0.016).ShouldBe(start + 2);
        animator.Update(new Vector2(0, 0), false, default, 0.016).ShouldBe(start + 3);
        animator.Update(new Vector2(0, 200), false, default, 0.016).ShouldBe(start + 4);
        animator.Update(Vector2.Zero, true, default, 0.016).ShouldBe(start + 5);
    }

    /// <summary>Keeping low creeps when moving and waits when not.</summary>
    [Test]
    public void CreepsWhenCrouched()
    {
        PlayerAnimator animator = new();

        animator.Update(Vector2.Zero, true, new PlayerPose(PoseKind.Crouch), 0.016).ShouldBe(At(PlayerSheet.CrouchRow, 0));
        animator.Update(new Vector2(60, 0), true, new PlayerPose(PoseKind.Crouch), 0.016).ShouldBe(At(PlayerSheet.CrouchRow, 2));
    }

    /// <summary>Each blow of a combo winds up, lands, follows through and recovers with its own frames.</summary>
    [Test]
    public void ShowsEachBlowOfACombo()
    {
        int swing = PlayerSheet.AttackRow;
        int combo = PlayerSheet.ComboRow;

        Beats(0).ShouldBe([At(swing, 1), At(swing, 2), At(swing, 3), At(combo, 4), At(swing, 5)]);
        Beats(1).Skip(1).ShouldBe([At(swing, 4), At(combo, 0), At(combo, 1), At(swing, 5)]);
        Beats(2).ShouldBe([At(swing, 1), At(combo, 5), At(combo, 2), At(combo, 3), At(swing, 5)]);
    }

    /// <summary>A blow's own frame appears exactly as it lands, after a wind-up long enough to be seen.</summary>
    [Test]
    public void ShowsTheSmearAsTheBlowLands()
    {
        foreach (SwingBeats beats in SwingBeats.Combo)
        {
            (beats.Raise + beats.Hold).ShouldBeGreaterThanOrEqualTo(0.16);
            beats.Beat((float)beats.Impact).ShouldBe(2);
            beats.Beat((float)beats.Impact - 0.01f).ShouldBe(1);
            beats.Beat(1).ShouldBe(4);
        }
    }

    /// <summary>A rider's finisher stays upright in the saddle.</summary>
    [Test]
    public void KeepsARidersFinisherUpright()
    {
        int Mounted(float progress)
            => new PlayerAnimator().Update(Vector2.Zero, true, new PlayerPose(PoseKind.Strike, progress, 2) { Mounted = true }, 0.016);

        Mounted((float)SwingBeats.Combo[2].Impact).ShouldBe(At(PlayerSheet.AttackRow, 3));
        Mounted(0.7f).ShouldBe(At(PlayerSheet.ComboRow, 4));
    }

    /// <summary>A rider is never shown in a pose that bends at the knee, which would draw a second pair of legs.</summary>
    [Test]
    public void NeverLungesInTheSaddle()
    {
        List<int> lunges =
        [
            At(PlayerSheet.CastRow, 3), At(PlayerSheet.CastRow, 4), At(PlayerSheet.CastRow, 5),
            At(PlayerSheet.ComboRow, 2), At(PlayerSheet.ComboRow, 3),
        ];
        PoseKind[] ridden = [PoseKind.Strike, PoseKind.Heavy, PoseKind.DashStrike, PoseKind.Cast, PoseKind.Drink, PoseKind.Guard, PoseKind.GuardImpact, PoseKind.Hurt, PoseKind.Draw, PoseKind.Loose];
        foreach (PoseKind kind in ridden)
        {
            for (int variant = 0; variant < (kind == PoseKind.Strike ? 3 : 4); variant++)
            {
                for (int step = 0; step <= 20; step++)
                {
                    PlayerPose pose = new(kind, step / 20f, variant) { Mounted = true };
                    lunges.ShouldNotContain(new PlayerAnimator().Update(Vector2.Zero, true, pose, 0.016), $"{kind} {variant} at {step}");
                }
            }
        }
    }

    /// <summary>A blow struck from a jump has pictures of its own, raised, struck and followed through.</summary>
    [Test]
    public void StrikesInMidAirWithItsOwnPictures()
    {
        PlayerAnimator animator = new();
        int Air(float progress) => animator.Update(new Vector2(140, -50), false, new PlayerPose(PoseKind.AirStrike, progress), 0.016);

        Air(0).ShouldBe(PlayerSheet.AerialStart);
        Air(0.5f).ShouldBe(PlayerSheet.AerialStart + 1);
        Air(1).ShouldBe(PlayerSheet.AerialStart + 2);
    }

    /// <summary>
    /// Out of a sprinting leap the blow is a flying lunge, which it stays however the speed changes after it begins.
    /// </summary>
    [Test]
    public void LungesThroughTheAirOutOfASprint()
    {
        PlayerAnimator animator = new();
        int Air(float speed, float progress) => animator.Update(new Vector2(speed, -50), false, new PlayerPose(PoseKind.AirStrike, progress), 0.016);

        Air(-217, 0).ShouldBe(PlayerSheet.AerialStart + 3);
        Air(-140, 0.5f).ShouldBe(PlayerSheet.AerialStart + 4);
        Air(0, 1).ShouldBe(PlayerSheet.AerialStart + 5);

        // The next blow is judged afresh.
        Air(140, 0).ShouldBe(PlayerSheet.AerialStart);
        Air(217, 0.5f).ShouldBe(PlayerSheet.AerialStart + 1);
    }

    /// <summary>A rogue's blow keeps its own beats in mid-air.</summary>
    [Test]
    public void StrikesInMidAirOnARoguesBeats()
    {
        int Air(float progress) => new PlayerAnimator().Update(Vector2.Zero, false, new PlayerPose(PoseKind.Strike, progress), 0.016);

        Air(0).ShouldBe(PlayerSheet.AerialStart);
        Air((float)SwingBeats.Combo[0].Impact + 0.01f).ShouldBe(PlayerSheet.AerialStart + 1);
        Air(1).ShouldBe(PlayerSheet.AerialStart + 2);
    }

    /// <summary>On the ground or in the saddle the swing is the standing one.</summary>
    [Test]
    public void KeepsTheStandingSwingWithSomethingUnderfoot()
    {
        PlayerAnimator animator = new();
        animator.Update(new Vector2(217, -50), false, new PlayerPose(PoseKind.AirStrike, 0), 0.016);

        animator.Update(new Vector2(217, 0), true, new PlayerPose(PoseKind.AirStrike, 0.9f), 0.016).ShouldBe(At(PlayerSheet.AttackRow, 4));
        new PlayerAnimator().Update(Vector2.Zero, false, new PlayerPose(PoseKind.Strike, 0) { Mounted = true }, 0.016).ShouldBeLessThan(PlayerSheet.Stowed);
    }

    /// <summary>The other poses use their own rows.</summary>
    [Test]
    public void ShowsEveryPose()
    {
        Show(PoseKind.Guard, 1).ShouldBe(At(PlayerSheet.GuardRow, 1));
        Show(PoseKind.GuardImpact).ShouldBe(At(PlayerSheet.GuardRow, 2));
        Show(PoseKind.Hurt).ShouldBe(At(PlayerSheet.GuardRow, 3));
        Show(PoseKind.Down, 1).ShouldBe(At(PlayerSheet.GuardRow, 5));
        Show(PoseKind.Draw, 1).ShouldBe(At(PlayerSheet.BowRow, 2));
        Show(PoseKind.Draw, 1, 1).ShouldBe(At(PlayerSheet.BowRow, 4));
        Show(PoseKind.Loose).ShouldBe(At(PlayerSheet.BowRow, 3));
        Show(PoseKind.Cast).ShouldBe(At(PlayerSheet.CastRow, 0));
        Show(PoseKind.Cast, 1, 2).ShouldBe(At(PlayerSheet.CastRow, 2));
        Show(PoseKind.Heavy).ShouldBe(At(PlayerSheet.CastRow, 1));
        Show(PoseKind.DashStrike).ShouldBe(At(PlayerSheet.CastRow, 4));
        Show(PoseKind.AirStrike, 1).ShouldBe(At(PlayerSheet.AttackRow, 4));
        Show(PoseKind.Execute, 1).ShouldBe(At(PlayerSheet.CastRow, 5));
        Show(PoseKind.Drink, 1).ShouldBe(At(PlayerSheet.CastRow, 1));
    }
}
