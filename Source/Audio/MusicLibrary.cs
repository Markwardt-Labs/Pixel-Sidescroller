namespace Markwardt.PixelSidescroller;

/// <summary>Reads the music.</summary>
internal interface IMusicLibrary
{
    /// <summary>Loads a piece.</summary>
    /// <param name="track">The piece.</param>
    /// <param name="cancellation">Cancels the load.</param>
    /// <returns>The piece's stream.</returns>
    Task<AudioStream> Load(MusicTrack track, CancellationToken cancellation = default);
}

/// <inheritdoc cref="IMusicLibrary" />
internal sealed class MusicLibrary(IServiceProvider services) : IMusicLibrary
{
    /// <inheritdoc />
    public async Task<AudioStream> Load(MusicTrack track, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        return await services.GetRequiredKeyedService<IAsset<AudioStream>>($"{track}Music").Load();
    }
}
