namespace Markwardt.PixelSidescroller;

/// <summary>Switches between fullscreen and a window when asked, whatever the game is showing.</summary>
internal sealed partial class FullscreenToggle : Node
{
    /// <summary>Gets or sets the input that switches.</summary>
    [Inject(ActionKeys.Fullscreen)]
    public IInput? Toggle { get; set; }

    /// <summary>Gets or sets the window to switch.</summary>
    [Inject]
    public IGameWindow? View { get; set; }

    /// <summary>Gets or sets where the choice is remembered.</summary>
    [Inject]
    public IDisplayChoice? Choice { get; set; }

    /// <inheritdoc />
    public override async void _Process(double delta)
    {
        if (View is not null && Toggle?.IsJustPressed() == true)
        {
            View.Fullscreen = !View.Fullscreen;
            if (Choice is not null)
            {
                await Choice.Remember();
            }
        }
    }
}
