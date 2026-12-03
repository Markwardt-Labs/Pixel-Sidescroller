namespace Markwardt.PixelSidescroller;

/// <summary>What music the game wants playing, so that choosing it does not have to know how it is played.</summary>
internal interface ISoundtrack
{
    /// <summary>Gets or sets the piece wanted, or null for silence.</summary>
    MusicTrack? Track { get; set; }
}

/// <inheritdoc cref="ISoundtrack" />
internal sealed class Soundtrack : ISoundtrack
{
    /// <inheritdoc />
    public MusicTrack? Track { get; set; }
}
