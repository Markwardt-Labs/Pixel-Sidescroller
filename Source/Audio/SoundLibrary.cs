namespace Markwardt.PixelSidescroller;

/// <summary>Reads the sound effects.</summary>
internal interface ISoundLibrary
{
    /// <summary>Loads an effect.</summary>
    /// <param name="sound">The effect.</param>
    /// <param name="cancellation">Cancels the load.</param>
    /// <returns>The effect's stream.</returns>
    Task<AudioStream> Load(Sound sound, CancellationToken cancellation = default);
}

/// <inheritdoc cref="ISoundLibrary" />
internal sealed class SoundLibrary(IServiceProvider services) : ISoundLibrary
{
    /// <inheritdoc />
    public async Task<AudioStream> Load(Sound sound, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        return await services.GetRequiredKeyedService<IAsset<AudioStream>>(sound.ToString()).Load();
    }
}
