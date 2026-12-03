namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the back-and-forth walk.</summary>
internal sealed class PatrolTests(Node testScene) : TestClass(testScene)
{
    /// <summary>The walker reaches the far end, rests, then heads back.</summary>
    [Test]
    public void WalksRestsAndReturns()
    {
        Patrol patrol = new();

        patrol.Advance(10, 5, 1).ShouldBe(new PatrolStep(5, true, true));
        patrol.Advance(10, 5, 1).ShouldBe(new PatrolStep(10, false, false));
        patrol.Advance(10, 5, 2).Walking.ShouldBeFalse();
        patrol.Advance(10, 5, 1).ShouldBe(new PatrolStep(5, false, true));
    }
}
