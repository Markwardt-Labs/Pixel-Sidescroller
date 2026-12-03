namespace Markwardt.PixelSidescroller;

/// <summary>The turn of day and night over the outdoor places.</summary>
internal interface IDaylight
{
    /// <summary>Gets how far night has come on, from 0 in daylight to 1 in the dead of night.</summary>
    float Night { get; }
}

/// <summary>
/// Days go by the clock, as showers do, so that everyone in a shared game stands in the same night without anything
/// being sent between them.
/// </summary>
/// <param name="time">The clock.</param>
internal sealed class Daylight(TimeProvider time) : IDaylight
{
    private readonly double cycle = 600;
    private readonly double dusk = 360;
    private readonly double fading = 30;

    /// <inheritdoc />
    public float Night
    {
        get
        {
            double at = time.GetUtcNow().ToUnixTimeMilliseconds() / 1000.0 % cycle;
            return (float)Math.Clamp(Math.Min(at - dusk, cycle - at) / fading, 0, 1);
        }
    }
}
