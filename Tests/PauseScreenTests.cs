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
    private int remembered;

    /// <summary>Opens a fresh menu.</summary>
    [Setup]
    public void Open()
    {
        pressed.Clear();
        fullscreen = true;
        quits = closes = wardrobes = satchels = remembered = 0;
        Mock<IGameWindow> window = new Mock<IGameWindow>();
        window.Setup(view => view.Fullscreen).Returns(() => fullscreen);
        window.ArrangeSetter(view => view.Fullscreen = The<bool>.IsAnyValue).Callback<bool>(value => fullscreen = value);
        Mock<IDisplayChoice> display = new Mock<IDisplayChoice>();
        display.Setup(d => d.Remember(The<CancellationToken>.IsAnyValue)).Returns(() =>
        {
            remembered++;
            return Task.CompletedTask;
        });
        screen = new PauseScreen
        {
            Display = display.Object,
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
        screen.QuitChosen += () => quits++;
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
        screen.Open(false, false, false);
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

    /// <summary>The journal line closes the menu and asks for the journal.</summary>
    [Test]
    public void AsksForTheJournal()
    {
        int journals = 0;
        screen.JournalChosen += () => journals++;

        screen.Find<Button>("Journal").EmitSignal(BaseButton.SignalName.Pressed);

        (journals, closes).ShouldBe((1, 1));
    }

    /// <summary>The sound line steps the volume, says what it is now and plays at it.</summary>
    [Test]
    public void ChangesTheVolume()
    {
        float level = 0.7f;
        Mock<ILoudness> loudness = new Mock<ILoudness>();
        loudness.Setup(l => l.Level).Returns(() => level);
        loudness.Setup(l => l.Next(The<CancellationToken>.IsAnyValue)).Returns(() =>
        {
            level = level > 0.5f ? 0.4f : 0;
            return Task.CompletedTask;
        });
        List<Sound> played = [];
        Sounds sounds = new();
        sounds.Played += played.Add;
        screen.Loudness = loudness.Object;
        screen.Sounds = sounds;
        Step();
        screen.Find<Button>("Sound").Text.ShouldBe("Sound: 70%");

        screen.Find<Button>("Sound").EmitSignal(BaseButton.SignalName.Pressed);
        Step();
        screen.Find<Button>("Sound").Text.ShouldBe("Sound: 40%");
        screen.Find<Button>("Sound").EmitSignal(BaseButton.SignalName.Pressed);
        Step();

        screen.Find<Button>("Sound").Text.ShouldBe("Sound: off");
        screen.Visible.ShouldBeTrue();
        played.Count(sound => sound == Sound.MenuSelect).ShouldBe(4);
    }

    /// <summary>The music line steps the music's volume and says what it is now.</summary>
    [Test]
    public void ChangesTheMusicVolume()
    {
        float music = 0.4f;
        Mock<ILoudness> loudness = new Mock<ILoudness>();
        loudness.Setup(l => l.Level).Returns(1);
        loudness.Setup(l => l.Music).Returns(() => music);
        loudness.Setup(l => l.NextMusic(The<CancellationToken>.IsAnyValue)).Returns(() =>
        {
            music = 0;
            return Task.CompletedTask;
        });
        screen.Loudness = loudness.Object;
        Step();
        screen.Find<Button>("Music").Text.ShouldBe("Music: 40%");

        screen.Find<Button>("Music").EmitSignal(BaseButton.SignalName.Pressed);
        Step();

        screen.Find<Button>("Music").Text.ShouldBe("Music: off");
        screen.Find<Button>("Sound").Text.ShouldBe("Sound: 100%");
        screen.Visible.ShouldBeTrue();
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
        remembered.ShouldBe(1);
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

    /// <summary>Leaving for the main menu closes the pause menu and says the game is saved.</summary>
    [Test]
    public void AsksForTheMainMenu()
    {
        int menus = 0;
        screen.MainMenuChosen += () => menus++;
        screen.Find<Button>("MainMenu").EmitSignal(Control.SignalName.MouseEntered);
        screen.Find<Label>("Note").Text.ShouldContain("saved");

        screen.Find<Button>("MainMenu").EmitSignal(BaseButton.SignalName.Pressed);

        (menus, closes).ShouldBe((1, 1));
        screen.Visible.ShouldBeFalse();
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
