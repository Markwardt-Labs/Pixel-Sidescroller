namespace Markwardt.PixelSidescroller;

/// <summary>How loud the sound effects and the music are, kept between runs.</summary>
internal interface ILoudness
{
    /// <summary>Gets the volume of the effects, from 0 for silence to 1.</summary>
    float Level { get; }

    /// <summary>Gets the volume of the music, from 0 for silence to 1.</summary>
    float Music { get; }

    /// <summary>Reads the saved volumes, keeping the starting one for any that cannot be read.</summary>
    /// <param name="cancellation">Cancels the read.</param>
    /// <returns>A task that completes once read.</returns>
    Task Load(CancellationToken cancellation = default);

    /// <summary>Changes the effects to the next quieter volume, and from silence back to full, and saves it.</summary>
    /// <param name="cancellation">Cancels the write.</param>
    /// <returns>A task that completes once saved; a failure is only warned about.</returns>
    Task Next(CancellationToken cancellation = default);

    /// <summary>Changes the music as <see cref="Next"/> changes the effects.</summary>
    /// <param name="cancellation">Cancels the write.</param>
    /// <returns>A task that completes once saved; a failure is only warned about.</returns>
    Task NextMusic(CancellationToken cancellation = default);
}

/// <inheritdoc cref="ILoudness" />
internal sealed class Loudness(LoudnessFile file) : ILoudness
{
    private readonly SemaphoreSlim writing = new(1, 1);
    private readonly float[] steps = [1, 0.7f, 0.4f, 0];

    /// <inheritdoc />
    public float Level { get; private set; } = 0.7f;

    /// <inheritdoc />
    public float Music { get; private set; } = 0.7f;

    /// <inheritdoc />
    public async Task Load(CancellationToken cancellation = default)
    {
        try
        {
            if (File.Exists(file.Path))
            {
                string[] lines = await File.ReadAllLinesAsync(file.Path, cancellation);
                Level = Read(lines, 0, Level);
                Music = Read(lines, 1, Music);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not read the saved volume: {exception.Message}");
        }
    }

    /// <inheritdoc />
    public Task Next(CancellationToken cancellation = default)
    {
        Level = Quieter(Level);
        return Save(cancellation);
    }

    /// <inheritdoc />
    public Task NextMusic(CancellationToken cancellation = default)
    {
        Music = Quieter(Music);
        return Save(cancellation);
    }

    private float Quieter(float level) => steps.FirstOrDefault(step => step < level - 0.01f, level > 0.01f ? 0 : 1);

    private float Read(string[] lines, int line, float otherwise)
        => line < lines.Length && float.TryParse(lines[line], System.Globalization.CultureInfo.InvariantCulture, out float saved) && float.IsFinite(saved)
            ? Math.Clamp(saved, 0, 1)
            : otherwise;

    private async Task Save(CancellationToken cancellation = default)
    {
        await writing.WaitAsync(cancellation);
        try
        {
            string[] lines = [.. new[] { Level, Music }.Select(level => level.ToString(System.Globalization.CultureInfo.InvariantCulture))];
            await File.WriteAllLinesAsync(file.Path, lines, cancellation);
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
