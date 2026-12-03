namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks what enemies notice.</summary>
internal sealed class PerceptionTests(Node testScene) : TestClass(testScene)
{
    private readonly Perception perception = new();

    private float Notice(float x, Stance stance, bool hidden = false, bool alert = false, float y = 0)
        => perception.Notice(new Vector2(x, y), true, 170, stance, hidden, alert);

    /// <summary>Ahead, nearer is noticed faster, and keeping low much less.</summary>
    [Test]
    public void SeesAhead()
    {
        Notice(60, Stance.Walking).ShouldBeGreaterThan(Notice(150, Stance.Walking));
        Notice(200, Stance.Walking).ShouldBe(0);
        Notice(200, Stance.Sprinting).ShouldBeGreaterThan(0);
        Notice(100, Stance.Crouching).ShouldBe(0);
        Notice(50, Stance.Crouching).ShouldBeLessThan(Notice(50, Stance.Walking));
    }

    /// <summary>Behind, only noise gives the player away.</summary>
    [Test]
    public void HearsBehind()
    {
        Notice(-30, Stance.Walking).ShouldBeGreaterThan(0);
        Notice(-30, Stance.Still).ShouldBe(0);
        Notice(-30, Stance.Crouching).ShouldBe(0);
        Notice(-100, Stance.Sprinting).ShouldBeGreaterThan(0);
        Notice(-100, Stance.Walking).ShouldBe(0);
    }

    /// <summary>The hidden and the far above go unseen, while a hunter keeps track either way round.</summary>
    [Test]
    public void LosesTheHiddenAndTracksTheFound()
    {
        Notice(20, Stance.Walking, hidden: true, alert: true).ShouldBe(0);
        Notice(20, Stance.Walking, y: 150).ShouldBe(0);
        Notice(-180, Stance.Still, alert: true).ShouldBeGreaterThan(0);
        Notice(-300, Stance.Still, alert: true).ShouldBe(0);
    }
}
