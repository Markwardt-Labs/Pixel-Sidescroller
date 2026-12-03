namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Drives the pause menu with scripted input.</summary>
internal sealed class PauseScreenTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> pressed = [];
    private PauseScreen screen = null!;
    private bool fullscreen;
    private int quits;
    private int closes;
    private int wardrobes;
    private int satchels;

    /// <summary>Opens a fresh menu.</summary>
    [Setup]
    public void Open()
    {
        pressed.Clear();
        fullscreen = true;
        quits = closes = wardrobes = satchels = 0;
        Mock<IGameWindow> window = new Mock<IGameWindow>();
        window.Setup(view => view.Fullscreen).Returns(() => fullscreen);
        window.ArrangeSetter(view => view.Fullscreen = The<bool>.IsAnyValue).Callback<bool>(value => fullscreen = value);
        window.Setup(view => view.Close()).Callback(() => quits++);
        screen = new PauseScreen
        {
            View = window.Object,
            Up = Input("up"),
            Down = Input("down"),
            Accept = Input("accept"),
            Interact = Input("interact"),
            Back = Input("back"),
            Pause = Input("pause"),
        };
        screen.Closed += () => closes++;
        screen.WardrobeChosen += () => wardrobes++;
        screen.SatchelChosen += () => satchels++;
        TestScene.AddChild(screen);
        screen.Open();
        Step();
    }

    /// <summary>Removes the menu.</summary>
    [Cleanup]
    public void Remove() => screen.Free();

    /// <summary>Either key that opens it also closes it, and so does the first line.</summary>
    [Test]
    public void Resumes()
    {
        foreach (string key in new[] { "pause", "back", "accept" })
        {
            screen.Open();
            Step();
            Press(key);
            screen.Visible.ShouldBeFalse(key);
        }

        closes.ShouldBe(3);
    }

    /// <summary>The press that opened the menu does not also close it.</summary>
    [Test]
    public void IgnoresInputInTheStepItOpens()
    {
        screen.Open();
        Press("pause");

        screen.Visible.ShouldBeTrue();
    }

    /// <summary>Lines that cannot be used now are stepped over.</summary>
    [Test]
    public void SkipsWhatCannotBeUsed()
    {
        screen.Open(false, false);
        Step();

        Press("down");
        screen.Selected.ShouldBe(PauseChoice.Controls);
        screen.Find<Button>("Wardrobe").Disabled.ShouldBeTrue();
        screen.Find<Button>("Wardrobe").EmitSignal(Control.SignalName.MouseEntered);
        screen.Selected.ShouldBe(PauseChoice.Controls);

        Press("up");
        screen.Selected.ShouldBe(PauseChoice.Resume);
    }

    /// <summary>The wardrobe and satchel lines close the menu and ask for their screen.</summary>
    [Test]
    public void AsksForOtherScreens()
    {
        Press("down");
        Press("accept");
        screen.Open();
        screen.Find<Button>("Satchel").EmitSignal(BaseButton.SignalName.Pressed);

        (wardrobes, satchels, closes).ShouldBe((1, 1, 2));
    }

    /// <summary>The controls page is shown and left again without resuming.</summary>
    [Test]
    public void ShowsTheControls()
    {
        screen.Find<Button>("Controls").EmitSignal(BaseButton.SignalName.Pressed);
        screen.ShowingControls.ShouldBeTrue();

        Press("back");
        screen.ShowingControls.ShouldBeFalse();

        screen.Find<Button>("Controls").EmitSignal(BaseButton.SignalName.Pressed);
        screen.Find<Button>("ControlsBack").EmitSignal(BaseButton.SignalName.Pressed);
        screen.ShowingControls.ShouldBeFalse();
        screen.Visible.ShouldBeTrue();
    }

    /// <summary>The display line switches between fullscreen and a window and says which it is.</summary>
    [Test]
    public void SwitchesTheDisplay()
    {
        screen.Find<Button>("Display").Text.ShouldBe("Display: fullscreen");

        screen.Find<Button>("Display").EmitSignal(BaseButton.SignalName.Pressed);
        Step();

        fullscreen.ShouldBeFalse();
        screen.Find<Button>("Display").Text.ShouldBe("Display: window");
    }

    /// <summary>Quitting takes two choices in a row.</summary>
    [Test]
    public void AsksBeforeQuitting()
    {
        Press("up");
        Press("accept");
        quits.ShouldBe(0);
        screen.Find<Button>("Quit").Text.ShouldBe("Choose again to quit");

        Press("up");
        Press("down");
        Press("accept");
        quits.ShouldBe(0);

        Press("accept");
        quits.ShouldBe(1);
    }

    private void Step() => screen._PhysicsProcess(1.0 / 60);

    private void Press(string name)
    {
        pressed.Add(name);
        Step();
        pressed.Remove(name);
    }

    private IInput Input(string name)
    {
        Mock<IInput> input = new Mock<IInput>();
        input.Setup(i => i.IsJustPressed()).Returns(() => pressed.Contains(name));
        return input.Object;
    }
}
