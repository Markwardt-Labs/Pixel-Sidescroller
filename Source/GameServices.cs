namespace Markwardt.PixelSidescroller;

/// <summary>
/// Composition root autoload. In Debug builds, launching with <c>--run-tests</c> runs the GoDotTest suite
/// instead of building the service container.
/// </summary>
internal sealed partial class GameServices : ServiceManager
{
#if DEBUG
    private static bool testsStarted;
#endif

    /// <summary>Registers the player's tuning values and this project's scenes and inputs.</summary>
    /// <param name="services">The service collection to register into.</param>
    protected override void Configure(IServiceCollection services)
    {
        services.AddSingleton(new PlayerSettings());
        services.AddScene(SceneKeys.Game, "res://Scenes/Game.tscn");
        services.AddScene(SceneKeys.Cottage, "res://Scenes/Cottage.tscn");
        services.AddScene(SceneKeys.Tavern, "res://Scenes/Tavern.tscn");
        services.AddScene(SceneKeys.Cave, "res://Scenes/Cave.tscn");
        services.AddInputAxis(ActionKeys.Move, "move_left", "move_right");
        services.AddInput(ActionKeys.Jump, "jump");
        services.AddInput(ActionKeys.Attack, "attack");
        services.AddInput(ActionKeys.Interact, "interact");
    }

#if DEBUG
    /// <inheritdoc />
    protected override bool IsTestLaunch() => TestEnvironment.From(OS.GetCmdlineArgs()).ShouldRunTests;

    /// <inheritdoc />
    protected override void OnTestLaunch()
    {
        if (!testsStarted)
        {
            testsStarted = true;
            _ = GoTest.RunTests(Assembly.GetExecutingAssembly(), this, TestEnvironment.From(OS.GetCmdlineArgs()));
        }
    }
#endif
}
