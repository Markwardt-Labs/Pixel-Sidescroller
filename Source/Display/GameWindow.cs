namespace Markwardt.PixelSidescroller;

/// <summary>The window the game is shown in.</summary>
internal interface IGameWindow
{
    /// <summary>Gets or sets whether the game covers the whole screen rather than sitting in a window.</summary>
    bool Fullscreen { get; set; }

    /// <summary>Ends the game.</summary>
    void Close();
}

/// <inheritdoc cref="IGameWindow" />
[ExcludeFromCodeCoverage]
internal sealed class GameWindow : IGameWindow
{
    /// <inheritdoc />
    public bool Fullscreen
    {
        get => DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
        set
        {
            DisplayServer.WindowSetMode(value ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
            if (!value)
            {
                Shrink();
            }
        }
    }

    /// <inheritdoc />
    public void Close() => ((SceneTree)Engine.GetMainLoop()).Quit();

    // A game that started fullscreen has no earlier window to go back to, so it is given one.
    private void Shrink()
    {
        Vector2I size = new(Setting("window_width_override"), Setting("window_height_override"));
        Rect2I area = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
        DisplayServer.WindowSetSize(size);
        DisplayServer.WindowSetPosition(area.Position + ((area.Size - size) / 2));
    }

    private int Setting(string name) => Godot.ProjectSettings.GetSetting($"display/window/size/{name}").AsInt32();
}
