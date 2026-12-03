namespace Markwardt.PixelSidescroller.Tests;

/// <summary>The screen the game opens on.</summary>
internal sealed class MainMenuTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> pressed = [];
    private readonly List<Campaign> saves = [];
    private readonly List<string> deleted = [];
    private MainMenu menu = null!;
    private CampaignSession session = null!;
    private Soundtrack soundtrack = null!;
    private bool fullscreen;
    private int quits;
    private int opened;

    /// <summary>Starts with nothing saved.</summary>
    [Setup]
    public void Prepare()
    {
        pressed.Clear();
        saves.Clear();
        deleted.Clear();
        fullscreen = true;
        quits = opened = 0;
    }

    /// <summary>Removes the menu.</summary>
    [Cleanup]
    public void Remove() => menu.Free();

    /// <summary>With nothing saved there is no Continue, and Load cannot be chosen.</summary>
    [Test]
    public void HidesContinueWithNothingSaved()
    {
        Open();

        menu.Find<Button>("Continue").Visible.ShouldBeFalse();
        menu.Find<Button>("Load").Disabled.ShouldBeTrue();
        menu.Selected.ShouldBe("Start");
        Press("down");
        menu.Selected.ShouldBe("Settings");
        soundtrack.Track.ShouldBe(MusicTrack.Village);
    }

    /// <summary>Continue takes up the campaign saved last.</summary>
    [Test]
    public void ContinuesTheLatestCampaign()
    {
        Open(Save("newer"), Save("older"));
        menu.Find<Button>("Continue").Visible.ShouldBeTrue();
        menu.Selected.ShouldBe("Continue");

        Press("accept");
        Press("accept");

        session.Current!.Id.ShouldBe("newer");
        opened.ShouldBe(1);
    }

    /// <summary>Start begins a new campaign and leaves the saved ones alone.</summary>
    [Test]
    public void StartsANewCampaign()
    {
        Open(Save("older"));

        menu.Find<Button>("Start").EmitSignal(BaseButton.SignalName.Pressed);

        session.Current!.Id.ShouldBe("new");
        (opened, deleted.Count).ShouldBe((1, 0));
    }

    /// <summary>Load lists every campaign and takes up the one chosen.</summary>
    [Test]
    public void LoadsAChosenCampaign()
    {
        Open(Save("newer"), Save("older") with { Location = Location.Cave, Satchel = new SatchelState { Coins = 4, Completed = ["herbs"] } });
        Press("down");
        Press("down");
        Press("accept");

        menu.Page.ShouldBe(MainMenuPage.Load);
        menu.Find<Button>("Save1").Text.ShouldStartWith("Cave, Warrior\n");
        menu.Find<Button>("Save1").Text.ShouldContain("4 coins  |  1 quest done");
        Press("down");
        Press("accept");

        session.Current!.Id.ShouldBe("older");
        opened.ShouldBe(1);
    }

    /// <summary>The load page goes back to the first choices.</summary>
    [Test]
    public void LeavesTheLoadPage()
    {
        Open(Save("only"));
        menu.Find<Button>("Load").EmitSignal(BaseButton.SignalName.Pressed);

        Press("back");
        (menu.Page, menu.Selected).ShouldBe((MainMenuPage.Home, "Load"));

        menu.Find<Button>("Load").EmitSignal(BaseButton.SignalName.Pressed);
        Press("up");
        menu.Selected.ShouldBe("LoadBack");
        Press("right");
        Press("accept");
        menu.Page.ShouldBe(MainMenuPage.Home);
    }

    /// <summary>A save is deleted only when its cross is chosen twice.</summary>
    [Test]
    public void DeletesASaveWhenAskedTwice()
    {
        Open(Save("newer"), Save("older"));
        menu.Find<Button>("Load").EmitSignal(BaseButton.SignalName.Pressed);
        Press("right");
        menu.Selected.ShouldBe("Delete0");

        Press("accept");
        deleted.ShouldBeEmpty();
        menu.Find<Label>("Note").Text.ShouldContain("again");
        Press("left");
        Press("right");
        Press("accept");
        deleted.ShouldBeEmpty();
        Press("accept");

        deleted.ShouldBe(["newer"]);
        menu.Selected.ShouldBe("Save0");
        menu.Find<Button>("Delete0").EmitSignal(BaseButton.SignalName.Pressed);
        menu.Find<Button>("Delete0").EmitSignal(BaseButton.SignalName.Pressed);

        deleted.ShouldBe(["newer", "older"]);
        menu.Selected.ShouldBe("LoadBack");
        Press("back");
        menu.Find<Button>("Continue").Visible.ShouldBeFalse();
        menu.Find<Button>("Load").Disabled.ShouldBeTrue();
        opened.ShouldBe(0);
    }

    /// <summary>Settings change the display and lead to the list of controls.</summary>
    [Test]
    public void ChangesSettings()
    {
        Open();
        menu.Find<Button>("Settings").EmitSignal(BaseButton.SignalName.Pressed);
        Step();
        menu.Page.ShouldBe(MainMenuPage.Settings);
        menu.Find<Button>("Display").Text.ShouldBe("Display: fullscreen");
        menu.Find<Button>("Sound").Text.ShouldBe("Sound: 100%");

        Press("accept");
        fullscreen.ShouldBeFalse();
        menu.Find<Button>("Controls").EmitSignal(BaseButton.SignalName.Pressed);
        menu.Page.ShouldBe(MainMenuPage.Controls);
        menu.Find<Label>("Logo").Visible.ShouldBeFalse();
        Press("back");
        menu.Find<Label>("Logo").Visible.ShouldBeTrue();
        (menu.Page, menu.Selected).ShouldBe((MainMenuPage.Settings, "Controls"));
        menu.Find<Button>("Controls").EmitSignal(BaseButton.SignalName.Pressed);
        menu.Find<Button>("ControlsBack").EmitSignal(BaseButton.SignalName.Pressed);
        menu.Find<Button>("SettingsBack").EmitSignal(BaseButton.SignalName.Pressed);

        (menu.Page, menu.Selected).ShouldBe((MainMenuPage.Home, "Settings"));
    }

    /// <summary>Quit closes the game.</summary>
    [Test]
    public void Quits()
    {
        Open();

        menu.Find<Button>("Quit").EmitSignal(BaseButton.SignalName.Pressed);

        quits.ShouldBe(1);
    }

    private Campaign Save(string id) => new() { Id = id, Saved = DateTimeOffset.Now };

    private void Open(params Campaign[] campaigns)
    {
        saves.AddRange(campaigns);
        Mock<ICampaignStore> store = new Mock<ICampaignStore>();
        store.Setup(s => s.List(The<CancellationToken>.IsAnyValue)).Returns(() => Task.FromResult<IReadOnlyList<Campaign>>(saves.ToList()));
        store.Setup(s => s.Begin()).Returns(Save("new"));
        store.Setup(s => s.Delete(The<string>.IsAnyValue, The<CancellationToken>.IsAnyValue))
            .Returns<string, CancellationToken>((id, _) =>
            {
                deleted.Add(id);
                return Task.CompletedTask;
            });
        Mock<IGameWindow> window = new Mock<IGameWindow>();
        window.Setup(view => view.Fullscreen).Returns(() => fullscreen);
        window.ArrangeSetter(view => view.Fullscreen = The<bool>.IsAnyValue).Callback<bool>(value => fullscreen = value);
        window.Setup(view => view.Close()).Callback(() => quits++);
        Mock<ISceneAsset> scene = new Mock<ISceneAsset>();
        scene.Setup(s => s.Open()).Returns(() =>
        {
            opened++;
            return Task.CompletedTask;
        });
        Mock<ILoudness> loudness = new Mock<ILoudness>();
        loudness.Setup(l => l.Level).Returns(1);
        loudness.Setup(l => l.Load(The<CancellationToken>.IsAnyValue)).Returns(Task.CompletedTask);
        session = new CampaignSession();
        soundtrack = new Soundtrack();
        menu = new MainMenu
        {
            Campaigns = store.Object,
            Session = session,
            GameScene = scene.Object,
            View = window.Object,
            Loudness = loudness.Object,
            Soundtrack = soundtrack,
            Up = Input("up"),
            Down = Input("down"),
            Left = Input("left"),
            Right = Input("right"),
            Accept = Input("accept"),
            Interact = Input("interact"),
            Back = Input("back"),
        };
        TestScene.AddChild(menu);
        Step();
    }

    private void Step() => menu._PhysicsProcess(1.0 / 60);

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
