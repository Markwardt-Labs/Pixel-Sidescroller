namespace Markwardt.PixelSidescroller;

/// <summary>The first scene: opens the game, unless this launch is a test run.</summary>
internal sealed partial class Boot : Node
{
    /// <summary>Gets or sets the playable scene.</summary>
    [Inject(SceneKeys.Game)]
    public ISceneAsset? GameScene { get; set; }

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
        if (GameScene is not null)
        {
            await GameScene.Open();
        }
    }
}
