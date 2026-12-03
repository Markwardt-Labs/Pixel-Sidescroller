namespace Markwardt.PixelSidescroller;

/// <summary>The sky over the outdoor places.</summary>
internal interface IWeather
{
    /// <summary>Gets how hard it is raining, from 0 under a clear sky to 1.</summary>
    float Rain { get; }
}

/// <summary>
/// Showers come round by the clock rather than by chance, so that everyone in a shared game stands in the same one
/// without anything being sent between them.
/// </summary>
/// <param name="time">The clock.</param>
internal sealed class Weather(TimeProvider time) : IWeather
{
    private readonly double cycle = 240;
    private readonly double dry = 170;
    private readonly double gathering = 6;

    /// <inheritdoc />
    public float Rain
    {
        get
        {
            double at = time.GetUtcNow().ToUnixTimeMilliseconds() / 1000.0 % cycle;
            return (float)Math.Clamp(Math.Min(at - dry, cycle - at) / gathering, 0, 1);
        }
    }
}
