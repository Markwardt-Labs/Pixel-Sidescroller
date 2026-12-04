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
            (Key.Space, "jump"), (Key.W, "jump"), (Key.Up, "jump"), (Key.E, "interact"), (Key.R, "ride"), (Key.F, "mount_attack"), (Key.F, "dodge"), (Key.G, "sheathe"), (Key.X, "use_item"), (Key.Z, "next_item"), (Key.B, "satchel"), (Key.T, "traits"), (Key.F11, "toggle_fullscreen"),
            (Key.Q, "special"), (Key.V, "extra"), (Key.Shift, "sprint"), (Key.S, "crouch"), (Key.Down, "crouch"), (Key.W, "aim_up"),
            (Key.Tab, "screens"), (Key.J, "journal"), (Key.M, "map"),
            (Key.C, "customize"), (Key.C, "menu_close"), (Key.Escape, "menu_close"), (Key.Escape, "pause"), (Key.Enter, "menu_accept"), (Key.Space, "menu_accept"),
            (Key.W, "menu_up"), (Key.S, "menu_down"), (Key.A, "menu_left"), (Key.D, "menu_right"),
        ];

        foreach ((Key key, string action) in bindings)
        {
            InputMap.EventIsAction(new InputEventKey { PhysicalKeycode = key, Pressed = true }, action).ShouldBeTrue($"{key} -> {action}");
        }
    }

    /// <summary>The two moves used most are on the mouse buttons.</summary>
    [Test]
    public void BindsTheMouseButtons()
    {
        foreach ((MouseButton button, string action) in new[] { (MouseButton.Left, "attack"), (MouseButton.Right, "secondary") })
        {
            InputMap.EventIsAction(new InputEventMouseButton { ButtonIndex = button, Pressed = true }, action).ShouldBeTrue($"{button} -> {action}");
        }
    }

    /// <summary>The way of fighting comes with the weapon equipped, so nothing is bound to change it.</summary>
    [Test]
    public void BindsNothingToChangeStyle()
        => InputMap.GetActions().Select(action => action.ToString()).Where(action => action.StartsWith("style", StringComparison.Ordinal)).ShouldBeEmpty();

    /// <summary>A fight never takes the left hand off its keys around WASD, nor the right off the mouse.</summary>
    [Test]
    public void KeepsCombatByTheLeftHand()
    {
        Key[] reach =
        [
            Key.Q, Key.W, Key.E, Key.R, Key.A, Key.S, Key.D, Key.F, Key.G,
            Key.Shift, Key.Z, Key.X, Key.C, Key.V, Key.Ctrl, Key.Space,
        ];
        string[] actions =
        [
            "attack", "secondary", "special", "extra", "dodge", "sheathe", "mount_attack", "sprint", "use_item", "next_item",
        ];

        foreach (string action in actions)
        {
            Key[] keys = [.. InputMap.ActionGetEvents(action).OfType<InputEventKey>().Select(key => key.PhysicalKeycode)];

            keys.ShouldBeSubsetOf(reach, action);
        }
    }
}
