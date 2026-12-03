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
            (Key.Space, "jump"), (Key.W, "jump"), (Key.Up, "jump"), (Key.J, "attack"), (Key.E, "interact"), (Key.R, "ride"), (Key.F, "mount_attack"), (Key.F, "dodge"), (Key.Q, "use_item"), (Key.Z, "next_item"), (Key.B, "satchel"), (Key.F11, "toggle_fullscreen"),
            (Key.K, "secondary"), (Key.L, "special"), (Key.I, "extra"), (Key.Shift, "sprint"), (Key.S, "crouch"), (Key.Down, "crouch"), (Key.W, "aim_up"),
            (Key.Key1, "style_warrior"), (Key.Key2, "style_mage"), (Key.Key3, "style_ranger"), (Key.Key4, "style_rogue"), (Key.Tab, "style_next"),
            (Key.C, "customize"), (Key.C, "menu_close"), (Key.Escape, "menu_close"), (Key.Escape, "pause"), (Key.Enter, "menu_accept"), (Key.Space, "menu_accept"),
            (Key.W, "menu_up"), (Key.S, "menu_down"), (Key.A, "menu_left"), (Key.D, "menu_right"),
        ];

        foreach ((Key key, string action) in bindings)
        {
            InputMap.EventIsAction(new InputEventKey { PhysicalKeycode = key, Pressed = true }, action).ShouldBeTrue($"{key} -> {action}");
        }
    }
}
