namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the keys bound to each action.</summary>
internal sealed class InputMapTests(Node testScene) : TestClass(testScene)
{
    /// <summary>The documented keys reach their actions.</summary>
    [Test]
    public void BindsTheDocumentedKeys()
    {
        (Key Key, string Action)[] bindings =
        [
            (Key.A, "move_left"), (Key.Left, "move_left"), (Key.D, "move_right"), (Key.Right, "move_right"),
            (Key.Space, "jump"), (Key.W, "jump"), (Key.Up, "jump"), (Key.J, "attack"), (Key.E, "interact"),
        ];

        foreach ((Key key, string action) in bindings)
        {
            InputMap.EventIsAction(new InputEventKey { PhysicalKeycode = key, Pressed = true }, action).ShouldBeTrue($"{key} -> {action}");
        }
    }
}
