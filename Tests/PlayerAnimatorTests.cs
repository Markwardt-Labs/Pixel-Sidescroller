namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks which sheet frame is shown for each kind of movement.</summary>
internal sealed class PlayerAnimatorTests(Node testScene) : TestClass(testScene)
{
    private int Row(int frame) => frame / PlayerSheet.Columns;

    /// <summary>Standing uses the idle row and running the run row.</summary>
    [Test]
    public void PicksIdleAndRun()
    {
        PlayerAnimator animator = new();

        Row(animator.Update(Vector2.Zero, true, null, 0.016)).ShouldBe(PlayerSheet.IdleRow);
        Row(animator.Update(new Vector2(140, 0), true, null, 0.016)).ShouldBe(PlayerSheet.RunRow);
    }

    /// <summary>The airborne pose follows vertical speed.</summary>
    [Test]
    public void PicksJumpPoseByVerticalSpeed()
    {
        PlayerAnimator animator = new();
        int start = PlayerSheet.JumpRow * PlayerSheet.Columns;

        animator.Update(new Vector2(0, -300), false, null, 0.016).ShouldBe(start + 1);
        animator.Update(new Vector2(0, -100), false, null, 0.016).ShouldBe(start + 2);
        animator.Update(new Vector2(0, 0), false, null, 0.016).ShouldBe(start + 3);
        animator.Update(new Vector2(0, 200), false, null, 0.016).ShouldBe(start + 4);
        animator.Update(Vector2.Zero, true, null, 0.016).ShouldBe(start + 5);
    }

    /// <summary>The swing frame follows how far through the swing the player is.</summary>
    [Test]
    public void PicksSwingFrameByProgress()
    {
        PlayerAnimator animator = new();
        int start = PlayerSheet.AttackRow * PlayerSheet.Columns;

        animator.Update(Vector2.Zero, true, 0, 0.016).ShouldBe(start);
        animator.Update(Vector2.Zero, true, 0.5f, 0.016).ShouldBe(start + 3);
        animator.Update(Vector2.Zero, true, 1, 0.016).ShouldBe(start + 5);
    }
}
