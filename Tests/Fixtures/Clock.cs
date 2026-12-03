namespace Markwardt.PixelSidescroller.Tests;

/// <summary>A clock that says whatever a test sets it to.</summary>
internal sealed class Clock : TimeProvider
{
    /// <summary>Gets or sets the seconds since the start of 1970.</summary>
    public double Seconds { get; set; }

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddSeconds(Seconds);
}
