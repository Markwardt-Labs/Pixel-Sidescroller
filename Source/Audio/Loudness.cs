namespace Markwardt.PixelSidescroller;

/// <summary>How loud the sound effects are, kept between runs.</summary>
internal interface ILoudness
{
    /// <summary>Gets the volume, from 0 for silence to 1.</summary>
    float Level { get; }

    /// <summary>Reads the saved volume, keeping the starting one when there is none that can be read.</summary>
    /// <param name="cancellation">Cancels the read.</param>
    /// <returns>A task that completes once read.</returns>
    Task Load(CancellationToken cancellation = default);

    /// <summary>Changes to the next quieter volume, and from silence back to full, and saves it.</summary>
    /// <param name="cancellation">Cancels the write.</param>
    /// <returns>A task that completes once saved; a failure is only warned about.</returns>
    Task Next(CancellationToken cancellation = default);
}

/// <inheritdoc cref="ILoudness" />
internal sealed class Loudness(LoudnessFile file) : ILoudness
{
    private readonly SemaphoreSlim writing = new(1, 1);
    private readonly float[] steps = [1, 0.7f, 0.4f, 0];

    /// <inheritdoc />
    public float Level { get; private set; } = 0.7f;

    /// <inheritdoc />
    public async Task Load(CancellationToken cancellation = default)
    {
        try
        {
            if (File.Exists(file.Path) && float.TryParse(await File.ReadAllTextAsync(file.Path, cancellation), System.Globalization.CultureInfo.InvariantCulture, out float saved) && float.IsFinite(saved))
            {
                Level = Math.Clamp(saved, 0, 1);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not read the saved volume: {exception.Message}");
        }
    }

    /// <inheritdoc />
    public async Task Next(CancellationToken cancellation = default)
    {
        Level = steps.FirstOrDefault(step => step < Level - 0.01f, Level > 0.01f ? 0 : 1);
        await writing.WaitAsync(cancellation);
        try
        {
            await File.WriteAllTextAsync(file.Path, Level.ToString(System.Globalization.CultureInfo.InvariantCulture), cancellation);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save the volume: {exception.Message}");
        }
        finally
        {
            writing.Release();
        }
    }
}
