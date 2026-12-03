namespace Markwardt.PixelSidescroller;

/// <summary>Remembers the satchel between runs.</summary>
internal interface ISatchelStore
{
    /// <summary>Reads the saved satchel.</summary>
    /// <param name="cancellation">Cancels the read.</param>
    /// <returns>The saved contents, or a new satchel's when there are none that can be read.</returns>
    Task<SatchelState> Load(CancellationToken cancellation = default);

    /// <summary>Saves the satchel; a failure is only warned about.</summary>
    /// <param name="state">What to save.</param>
    /// <param name="cancellation">Cancels the write.</param>
    /// <returns>A task that completes once saved.</returns>
    Task Save(SatchelState state, CancellationToken cancellation = default);
}

/// <inheritdoc cref="ISatchelStore" />
internal sealed class SatchelStore(SatchelFile file) : ISatchelStore
{
    private readonly SemaphoreSlim writing = new(1, 1);
    private readonly JsonSerializerOptions options = new() { WriteIndented = true };

    /// <inheritdoc />
    public async Task<SatchelState> Load(CancellationToken cancellation = default)
    {
        try
        {
            if (File.Exists(file.Path))
            {
                string text = await File.ReadAllTextAsync(file.Path, cancellation);
                return JsonSerializer.Deserialize<SatchelState>(text, options) ?? new SatchelState();
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not read the saved satchel: {exception.Message}");
        }

        return new SatchelState();
    }

    /// <inheritdoc />
    public async Task Save(SatchelState state, CancellationToken cancellation = default)
    {
        await writing.WaitAsync(cancellation);
        try
        {
            await File.WriteAllTextAsync(file.Path, JsonSerializer.Serialize(state, options), cancellation);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save the satchel: {exception.Message}");
        }
        finally
        {
            writing.Release();
        }
    }
}
