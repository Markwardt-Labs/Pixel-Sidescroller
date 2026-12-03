namespace Markwardt.PixelSidescroller;

/// <summary>Remembers between runs the address and ports last used for playing together.</summary>
internal interface IJoinMemory
{
    /// <summary>Reads what was last used.</summary>
    /// <param name="cancellation">Cancels the read.</param>
    /// <returns>What was remembered, or the defaults.</returns>
    Task<JoinTarget> Load(CancellationToken cancellation = default);

    /// <summary>Saves what is being used; a failure is only warned about.</summary>
    /// <param name="target">What to remember.</param>
    /// <param name="cancellation">Cancels the write.</param>
    /// <returns>A task that completes once saved.</returns>
    Task Save(JoinTarget target, CancellationToken cancellation = default);
}

/// <inheritdoc cref="IJoinMemory" />
internal sealed class JoinMemory(JoinFile file) : IJoinMemory
{
    private readonly SemaphoreSlim access = new(1, 1);

    /// <inheritdoc />
    public async Task<JoinTarget> Load(CancellationToken cancellation = default)
    {
        await access.WaitAsync(cancellation);
        try
        {
            if (File.Exists(file.Path))
            {
                return JsonSerializer.Deserialize<JoinTarget>(await File.ReadAllTextAsync(file.Path, cancellation)) ?? new();
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not read the last used address: {exception.Message}");
        }
        finally
        {
            access.Release();
        }

        return new();
    }

    /// <inheritdoc />
    public async Task Save(JoinTarget target, CancellationToken cancellation = default)
    {
        await access.WaitAsync(cancellation);
        try
        {
            await File.WriteAllTextAsync(file.Path, JsonSerializer.Serialize(target), cancellation);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not remember the address: {exception.Message}");
        }
        finally
        {
            access.Release();
        }
    }
}
