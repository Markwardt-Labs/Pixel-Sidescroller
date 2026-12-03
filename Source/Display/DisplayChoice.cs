namespace Markwardt.PixelSidescroller;

/// <summary>Remembers between runs whether the game is shown fullscreen or in a window.</summary>
internal interface IDisplayChoice
{
    /// <summary>Shows the game as last chosen, leaving it be when nothing was chosen.</summary>
    /// <param name="cancellation">Cancels the read.</param>
    /// <returns>A task that completes once applied.</returns>
    Task Restore(CancellationToken cancellation = default);

    /// <summary>Saves how the game is shown now; a failure is only warned about.</summary>
    /// <param name="cancellation">Cancels the write.</param>
    /// <returns>A task that completes once saved.</returns>
    Task Remember(CancellationToken cancellation = default);
}

/// <inheritdoc cref="IDisplayChoice" />
internal sealed class DisplayChoice(DisplayFile file, IGameWindow window) : IDisplayChoice
{
    private readonly SemaphoreSlim writing = new(1, 1);
    private readonly string fullscreen = "fullscreen";
    private readonly string windowed = "window";

    /// <inheritdoc />
    public async Task Restore(CancellationToken cancellation = default)
    {
        try
        {
            if (!File.Exists(file.Path))
            {
                return;
            }

            string saved = (await File.ReadAllTextAsync(file.Path, cancellation)).Trim();

            // Setting the mode it already has would still move a window the player had placed.
            if ((saved == fullscreen || saved == windowed) && window.Fullscreen != (saved == fullscreen))
            {
                window.Fullscreen = saved == fullscreen;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not read the saved display choice: {exception.Message}");
        }
    }

    /// <inheritdoc />
    public async Task Remember(CancellationToken cancellation = default)
    {
        await writing.WaitAsync(cancellation);
        try
        {
            await File.WriteAllTextAsync(file.Path, window.Fullscreen ? fullscreen : windowed, cancellation);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save the display choice: {exception.Message}");
        }
        finally
        {
            writing.Release();
        }
    }
}
