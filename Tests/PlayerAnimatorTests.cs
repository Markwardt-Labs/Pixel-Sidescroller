namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks which sheet frame is shown for movement and for each pose.</summary>
internal sealed class PlayerAnimatorTests(Node testScene) : TestClass(testScene)
{
    private int Row(int frame) => frame / PlayerSheet.Columns;

    private int Show(PoseKind kind, float progress = 0, int variant = 0)
        => new PlayerAnimator().Update(Vector2.Zero, true, new PlayerPose(kind, progress, variant), 0.016);

    private int At(int row, int column) => (row * PlayerSheet.Columns) + column;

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

    /// <summary>Each blow of a combo looks different, and the swing follows its progress.</summary>
    [Test]
    public void ShowsEachBlowOfACombo()
    {
        Show(PoseKind.Strike, 0.5f).ShouldBe(At(PlayerSheet.AttackRow, 3));
        Show(PoseKind.Strike, 1).ShouldBe(At(PlayerSheet.AttackRow, 5));
        Show(PoseKind.Strike, 0, 1).ShouldBe(At(PlayerSheet.AttackRow, 4));
        Show(PoseKind.Strike, 0, 2).ShouldBe(At(PlayerSheet.AttackRow, 1));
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
