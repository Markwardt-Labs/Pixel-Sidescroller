namespace Markwardt.PixelSidescroller;

/// <summary>Remembers the player's appearance between runs.</summary>
internal interface IAppearanceStore
{
    /// <summary>Reads the saved appearance.</summary>
    /// <param name="cancellation">Cancels the read.</param>
    /// <returns>The saved appearance, or the starting one when there is none that can be read.</returns>
    Task<Appearance> Load(CancellationToken cancellation = default);

    /// <summary>Saves an appearance; a failure is only warned about.</summary>
    /// <param name="appearance">What to save.</param>
    /// <param name="cancellation">Cancels the write.</param>
    /// <returns>A task that completes once saved.</returns>
    Task Save(Appearance appearance, CancellationToken cancellation = default);
}

/// <inheritdoc cref="IAppearanceStore" />
internal sealed class AppearanceStore(AppearanceFile file) : IAppearanceStore
{
    private readonly SemaphoreSlim writing = new(1, 1);
    private readonly JsonSerializerOptions options = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter(null, false) } };

    /// <inheritdoc />
    public async Task<Appearance> Load(CancellationToken cancellation = default)
    {
        try
        {
            if (File.Exists(file.Path))
            {
                string text = await File.ReadAllTextAsync(file.Path, cancellation);
                return JsonSerializer.Deserialize<Appearance>(text, options) ?? new Appearance();
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not read the saved appearance: {exception.Message}");
        }

        return new Appearance();
    }

    /// <inheritdoc />
    public async Task Save(Appearance appearance, CancellationToken cancellation = default)
    {
        await writing.WaitAsync(cancellation);
        try
        {
            await File.WriteAllTextAsync(file.Path, JsonSerializer.Serialize(appearance, options), cancellation);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save the appearance: {exception.Message}");
        }
        finally
        {
            writing.Release();
        }
    }
}
