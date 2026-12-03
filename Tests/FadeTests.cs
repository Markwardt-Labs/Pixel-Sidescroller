namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the timing of the fade between locations.</summary>
internal sealed class FadeTests(Node testScene) : TestClass(testScene)
{
    /// <summary>The screen darkens, signals the swap once while black, then clears.</summary>
    [Test]
    public void SignalsTheSwapOnceAtFullBlack()
    {
        Fade fade = new();
        fade.Advance(1).ShouldBeFalse();
        fade.Start();

        fade.Advance(0.1).ShouldBeFalse();
        fade.Opacity.ShouldBe(0.5f, 0.01f);
        fade.Advance(0.15).ShouldBeTrue();
        fade.Opacity.ShouldBe(1);
        fade.Advance(0.1).ShouldBeFalse();
        fade.Running.ShouldBeTrue();
        fade.Advance(0.15).ShouldBeFalse();

        fade.Running.ShouldBeFalse();
        fade.Opacity.ShouldBe(0);
    }
}
