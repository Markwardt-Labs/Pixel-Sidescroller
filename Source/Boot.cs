namespace Markwardt.PixelSidescroller;

/// <summary>The first scene: applies the display choice and opens the main menu, unless this launch is a test run.</summary>
internal sealed partial class Boot : Node
{
    /// <summary>Gets or sets the main menu's scene.</summary>
    [Inject(SceneKeys.MainMenu)]
    public ISceneAsset? MenuScene { get; set; }

    /// <summary>Gets or sets the remembered choice between fullscreen and a window.</summary>
    [Inject]
    public IDisplayChoice? Display { get; set; }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage]
    public override async void _Ready()
    {
#if DEBUG
        if (TestEnvironment.From(OS.GetCmdlineArgs()).ShouldRunTests)
        {
            return;
        }
#endif
        if (Display is not null)
        {
            await Display.Restore();
        }

        if (MenuScene is not null)
        {
            await MenuScene.Open();
        }
    }
}
