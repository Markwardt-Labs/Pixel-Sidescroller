namespace Markwardt.PixelSidescroller;

/// <summary>The screen the game opens on: continue, start, load or join a game, change settings or quit.</summary>
internal sealed partial class MainMenu : Control
{
    private readonly List<Button> home = [];
    private readonly List<Button> settings = [];
    private readonly List<Button> rows = [];
    private readonly List<IconButton> crosses = [];
    private readonly Dictionary<MainMenuPage, Control> pages = new();
    private List<Campaign> campaigns = [];
    private Button resume = null!;
    private Button load = null!;
    private Button loadBack = null!;
    private ScrollContainer scroll = null!;
    private VBoxContainer saves = null!;
    private Label note = null!;
    private ControlsPage controls = null!;
    private JoinPage join = null!;
    private Label logo = null!;
    private HBoxContainer keys = null!;
    private MainMenuPage page;
    private int selected;
    private bool removing;
    private int doomed = -1;
    private bool opening = true;
    private bool leaving;

    /// <summary>Gets or sets where campaigns are saved.</summary>
    [Inject]
    public ICampaignStore? Campaigns { get; set; }

    /// <summary>Gets or sets the connection of a shared game.</summary>
    [Inject]
    public ICoopSession? Coop { get; set; }

    /// <summary>Gets or sets where the chosen campaign is handed to the game.</summary>
    [Inject]
    public ICampaignSession? Session { get; set; }

    /// <summary>Gets or sets the playable scene.</summary>
    [Inject(SceneKeys.Game)]
    public ISceneAsset? GameScene { get; set; }

    /// <summary>Gets or sets the sound and music volumes.</summary>
    [Inject]
    public ILoudness? Loudness { get; set; }

    /// <summary>Gets or sets what plays sound effects.</summary>
    [Inject]
    public ISounds? Sounds { get; set; }

    /// <summary>Gets or sets the music being asked for.</summary>
    [Inject]
    public ISoundtrack? Soundtrack { get; set; }

    /// <summary>Gets or sets the game's window.</summary>
    [Inject]
    public IGameWindow? View { get; set; }

    /// <summary>Gets or sets where the display choice is remembered.</summary>
    [Inject]
    public IDisplayChoice? Display { get; set; }

    /// <summary>Gets or sets the input that moves up.</summary>
    [Inject(ActionKeys.MenuUp)]
    public IInput? Up { get; set; }

    /// <summary>Gets or sets the input that moves down.</summary>
    [Inject(ActionKeys.MenuDown)]
    public IInput? Down { get; set; }

    /// <summary>Gets or sets the input that moves left.</summary>
    [Inject(ActionKeys.MenuLeft)]
    public IInput? Left { get; set; }

    /// <summary>Gets or sets the input that moves right.</summary>
    [Inject(ActionKeys.MenuRight)]
    public IInput? Right { get; set; }

    /// <summary>Gets or sets the input that chooses.</summary>
    [Inject(ActionKeys.MenuAccept)]
    public IInput? Accept { get; set; }

    /// <summary>Gets or sets the other input that chooses.</summary>
    [Inject(ActionKeys.Interact)]
    public IInput? Interact { get; set; }

    /// <summary>Gets or sets the input that goes back.</summary>
    [Inject(ActionKeys.MenuClose)]
    public IInput? Back { get; set; }

    /// <summary>Gets the page being shown.</summary>
    public MainMenuPage Page => page;

    /// <summary>Gets the name of the highlighted button.</summary>
    public string Selected => page == MainMenuPage.Join ? join.Selected : removing ? crosses[selected].Name : Choices()[selected].Name;

    /// <inheritdoc />
    public override async void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        this.Add(new ColorRect { Color = new Color(0.03f, 0.02f, 0.05f, 0.35f), Size = new Vector2(640, 360), MouseFilter = MouseFilterEnum.Ignore });
        logo = this.Add(new Label { Name = "Logo", Text = "Pixel Sidescroller", ThemeTypeVariation = "Logo", Position = new Vector2(0, 28), Size = new Vector2(640, 48), HorizontalAlignment = HorizontalAlignment.Center });
        BuildHome();
        BuildLoad();
        BuildSettings();
        join = this.Add(new JoinPage());
        join.Closed += () => Show(MainMenuPage.Home, "Join");
        join.Joined += OnJoined;
        controls = this.Add(new ControlsPage());
        controls.Closed += () => Show(MainMenuPage.Settings, "Controls");
        keys = this.Add(new HBoxContainer { Position = new Vector2(170, 336), Size = new Vector2(300, 12), Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore });
        keys.AddThemeConstantOverride("separation", 9);
        Show(MainMenuPage.Home, "Start");

        // Back from a shared game that ended: why is said where it can be joined again.
        if (Coop?.Farewell.Length > 0)
        {
            Show(MainMenuPage.Join);
        }

        if (Soundtrack is not null)
        {
            Soundtrack.Track = MusicTrack.Village;
        }

        if (Loudness is not null)
        {
            await Loudness.Load();
        }

        if (Campaigns is null)
        {
            return;
        }

        IReadOnlyList<Campaign> saved = await Campaigns.List();
        if (!IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        campaigns = [.. saved];
        ListSaves();

        // Carrying on is what is wanted most, unless something else was already picked out.
        if (page == MainMenuPage.Join)
        {
            return;
        }

        Show(page, page == MainMenuPage.Home && Selected == "Start" && campaigns.Count > 0 ? "Continue" : Selected);
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        // F11 can change this while the menu is up.
        settings[0].Text = View?.Fullscreen == true ? "Display: fullscreen" : "Display: window";
        settings[1].Text = Volume("Sound", Loudness?.Level ?? 1);
        settings[2].Text = Volume("Music", Loudness?.Music ?? 1);

        // A key held down as the menu opens is not a choice made on it.
        if (opening || leaving)
        {
            opening = false;
            return;
        }

        bool back = Back?.IsJustPressed() == true;
        bool accept = Accept?.IsJustPressed() == true || Interact?.IsJustPressed() == true;
        if (page == MainMenuPage.Join)
        {
            join.Press(Up?.IsJustPressed() == true, Down?.IsJustPressed() == true, accept, back);
            join.Advance(delta);
        }
        else if (page == MainMenuPage.Controls)
        {
            if (back || accept)
            {
                Show(MainMenuPage.Settings, "Controls");
            }
        }
        else if (back)
        {
            GoBack();
        }
        else if (Up?.IsJustPressed() == true)
        {
            Move(-1);
        }
        else if (Down?.IsJustPressed() == true)
        {
            Move(1);
        }
        else if (page == MainMenuPage.Load && Right?.IsJustPressed() == true)
        {
            Aim(true);
        }
        else if (page == MainMenuPage.Load && Left?.IsJustPressed() == true)
        {
            Aim(false);
        }
        else if (accept)
        {
            Choose();
        }
    }

    private List<Button> Choices()
        => page switch
        {
            MainMenuPage.Load => [.. rows, loadBack],
            MainMenuPage.Settings => settings,
            _ => home,
        };

    private void BuildHome()
    {
        Control panel = Panel(MainMenuPage.Home, new Vector2(230, 104), new Vector2(180, 165));
        VBoxContainer column = panel.Add(new VBoxContainer { Position = new Vector2(245, 114), Size = new Vector2(150, 145), Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore });
        column.AddThemeConstantOverride("separation", 3);
        resume = Choice(home, column, "Continue", "Continue");
        Choice(home, column, "Start", "Start");
        load = Choice(home, column, "Load", "Load");
        Choice(home, column, "Join", "Join");
        Choice(home, column, "Settings", "Settings");
        Choice(home, column, "Quit", "Quit");
        resume.Visible = false;
        load.Disabled = true;
    }

    private void BuildLoad()
    {
        Control panel = Panel(MainMenuPage.Load, new Vector2(170, 90), new Vector2(300, 236));
        panel.Add(new Label { Text = "Load game", ThemeTypeVariation = "Title", Position = new Vector2(170, 97), Size = new Vector2(300, 20), HorizontalAlignment = HorizontalAlignment.Center });
        scroll = panel.Add(new ScrollContainer { Name = "Saves", Position = new Vector2(186, 122), Size = new Vector2(276, 164), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled });
        saves = scroll.Add(new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        saves.AddThemeConstantOverride("separation", 3);
        note = panel.Add(new Label { Name = "Note", ThemeTypeVariation = "Small", Position = new Vector2(170, 290), Size = new Vector2(300, 10), HorizontalAlignment = HorizontalAlignment.Center });
        loadBack = panel.Add(new Button { Name = "LoadBack", Text = "Back", Position = new Vector2(270, 302), FocusMode = FocusModeEnum.None });
        loadBack.Size = new Vector2(100, 18);
        loadBack.MouseEntered += () => Select(rows.Count, false);
        loadBack.Pressed += GoBack;
    }

    private void BuildSettings()
    {
        Control panel = Panel(MainMenuPage.Settings, new Vector2(230, 90), new Vector2(180, 164));
        panel.Add(new Label { Text = "Settings", ThemeTypeVariation = "Title", Position = new Vector2(230, 97), Size = new Vector2(180, 20), HorizontalAlignment = HorizontalAlignment.Center });
        VBoxContainer column = panel.Add(new VBoxContainer { Position = new Vector2(245, 124), Size = new Vector2(150, 120), MouseFilter = MouseFilterEnum.Ignore });
        column.AddThemeConstantOverride("separation", 3);
        Choice(settings, column, "Display", "Display");
        Choice(settings, column, "Sound", "Sound");
        Choice(settings, column, "Music", "Music");
        Choice(settings, column, "Controls", "Controls");
        Choice(settings, column, "SettingsBack", "Back");
    }

    private Control Panel(MainMenuPage kind, Vector2 position, Vector2 size)
    {
        Control panel = this.Add(new Control { Name = $"{kind}Page", MouseFilter = MouseFilterEnum.Ignore });
        panel.Add(new PanelContainer { ThemeTypeVariation = "Frame", Position = position, Size = size });
        pages[kind] = panel;
        return panel;
    }

    private Button Choice(List<Button> list, Container column, string name, string text)
    {
        Button button = column.Add(new Button { Name = name, Text = text, CustomMinimumSize = new Vector2(150, 20), FocusMode = FocusModeEnum.None });
        int index = list.Count;
        button.MouseEntered += () => Select(index, false);
        button.Pressed += () =>
        {
            Select(index, false);
            Choose();
        };
        list.Add(button);
        return button;
    }

    private void ListSaves()
    {
        foreach (Node row in saves.GetChildren())
        {
            saves.RemoveChild(row);
            row.QueueFree();
        }

        rows.Clear();
        crosses.Clear();
        doomed = -1;
        for (int i = 0; i < campaigns.Count; i++)
        {
            int index = i;
            HBoxContainer line = saves.Add(new HBoxContainer { MouseFilter = MouseFilterEnum.Pass });
            line.AddThemeConstantOverride("separation", 3);
            Button row = line.Add(new Button { Name = $"Save{i}", Text = Describe(campaigns[i]), CustomMinimumSize = new Vector2(244, 30), FocusMode = FocusModeEnum.None });
            row.MouseEntered += () => Select(index, false);
            row.Pressed += () =>
            {
                Select(index, false);
                Choose();
            };
            IconButton cross = line.Add(new IconButton { Name = $"Delete{i}", Mark = ButtonIcon.Close, CustomMinimumSize = new Vector2(20, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter });
            cross.MouseEntered += () => Select(index, true);
            cross.Pressed += () =>
            {
                Select(index, true);
                Choose();
            };
            rows.Add(row);
            crosses.Add(cross);
        }

        resume.Visible = campaigns.Count > 0;
        load.Disabled = campaigns.Count == 0;
    }

    private string Describe(Campaign campaign)
    {
        string saved = campaign.Saved.ToLocalTime().ToString("d MMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        int done = campaign.Satchel.Completed.Count;

        // A game saved before weapons were equipped says its style outright.
        PlayStyle style = campaign.Satchel.Equipped?.Weapon.Style ?? campaign.Style ?? PlayStyle.Warrior;
        return $"{campaign.Location}, {style}\n{saved}  |  {campaign.Satchel.Coins} coins  |  {done} {(done == 1 ? "quest" : "quests")} done";
    }

    private string Volume(string name, float level) => level > 0 ? $"{name}: {Mathf.RoundToInt(level * 100)}%" : $"{name}: off";

    private void Show(MainMenuPage shown, string? choice = null)
    {
        page = shown;
        foreach ((MainMenuPage kind, Control panel) in pages)
        {
            panel.Visible = kind == shown;
        }

        controls.Visible = shown == MainMenuPage.Controls;
        if (shown == MainMenuPage.Join)
        {
            join.Open();
        }
        else
        {
            join.Visible = false;
        }

        // The controls fill the screen, and the title would show through them.
        logo.Visible = !controls.Visible;
        removing = false;
        doomed = -1;
        List<Button> choices = Choices();
        int found = choices.FindIndex(button => (string)button.Name == choice && Usable(button));
        selected = found >= 0 ? found : choices.FindIndex(Usable);
        ShowKeys();
        Refresh();
    }

    // Asked of each button rather than the screen, which hides the pages not being shown.
    private bool Usable(Button button) => button.Visible && !button.Disabled;

    private void ShowKeys()
    {
        foreach (Node hint in keys.GetChildren())
        {
            keys.RemoveChild(hint);
            hint.QueueFree();
        }

        keys.Visible = page != MainMenuPage.Controls;
        keys.AddChild(new KeyHint { Cap = "W/S", Text = "Choose" });
        if (page == MainMenuPage.Load)
        {
            keys.AddChild(new KeyHint { Cap = "A/D", Text = "Delete" });
        }

        keys.AddChild(new KeyHint { Cap = "Enter", Text = "Select" });
        if (page != MainMenuPage.Home)
        {
            keys.AddChild(new KeyHint { Cap = "Esc", Text = "Back" });
        }
    }

    private void Move(int step)
    {
        List<Button> choices = Choices();
        do
        {
            selected = Mathf.PosMod(selected + step, choices.Count);
        }
        while (!Usable(choices[selected]));

        removing &= selected < crosses.Count;
        doomed = -1;
        if (page == MainMenuPage.Load && selected < rows.Count)
        {
            scroll.EnsureControlVisible(rows[selected]);
        }

        Sounds?.Play(Sound.MenuMove);
        Refresh();
    }

    private void Aim(bool cross)
    {
        if (selected < crosses.Count && removing != cross)
        {
            Select(selected, cross);
            Sounds?.Play(Sound.MenuMove);
        }
    }

    private void Select(int index, bool cross)
    {
        if ((index != selected || cross != removing) && Usable(Choices()[index]))
        {
            selected = index;
            removing = cross;
            doomed = -1;
            Refresh();
        }
    }

    private void Refresh()
    {
        List<Button> choices = Choices();
        for (int i = 0; i < choices.Count; i++)
        {
            choices[i].ThemeTypeVariation = i == selected && !removing ? "RowSelected" : "Button";
        }

        for (int i = 0; i < crosses.Count; i++)
        {
            crosses[i].ThemeTypeVariation = i == selected && removing ? "RowSelected" : "Arrow";
        }

        note.Text = doomed >= 0 ? "Choose the cross again to delete this save for good"
            : campaigns.Count == 0 ? "There are no saved games" : string.Empty;
    }

    private void GoBack()
    {
        switch (page)
        {
            case MainMenuPage.Load:
                Show(MainMenuPage.Home, "Load");
                break;
            case MainMenuPage.Settings:
                Show(MainMenuPage.Home, "Settings");
                break;
        }
    }

    private async void OnJoined(Campaign character) => await Play(character);

    private async void Choose()
    {
        if (leaving)
        {
            return;
        }

        Sounds?.Play(Sound.MenuSelect);
        if (removing)
        {
            await Remove(selected);
            return;
        }

        switch ((string)Choices()[selected].Name)
        {
            case "Continue":
                await Play(campaigns[0]);
                break;
            case "Start":
                if (Campaigns is not null)
                {
                    await Play(Campaigns.Begin());
                }

                break;
            case "Load":
                Show(MainMenuPage.Load);
                scroll.ScrollVertical = 0;
                break;
            case "Join":
                Show(MainMenuPage.Join);
                break;
            case "Settings":
                Show(MainMenuPage.Settings);
                break;
            case "Quit":
                View?.Close();
                break;
            case "Display":
                if (View is not null)
                {
                    View.Fullscreen = !View.Fullscreen;
                    if (Display is not null)
                    {
                        await Display.Remember();
                    }
                }

                break;
            case "Sound":
                if (Loudness is not null)
                {
                    await Loudness.Next();

                    // Heard at the new volume.
                    Sounds?.Play(Sound.MenuSelect);
                }

                break;
            case "Music":
                if (Loudness is not null)
                {
                    await Loudness.NextMusic();
                }

                break;
            case "Controls":
                Show(MainMenuPage.Controls);
                break;
            case "SettingsBack":
            case "LoadBack":
                GoBack();
                break;
            default:
                await Play(campaigns[selected]);
                break;
        }
    }

    private async Task Play(Campaign campaign)
    {
        if (Session is null)
        {
            return;
        }

        leaving = true;
        Session.Current = campaign;
        if (GameScene is not null)
        {
            await GameScene.Open();
        }
    }

    // Asked twice, as there is no getting a deleted game back.
    private async Task Remove(int index)
    {
        if (doomed != index)
        {
            doomed = index;
            Refresh();
            return;
        }

        Campaign gone = campaigns[index];
        campaigns.RemoveAt(index);
        ListSaves();
        Show(MainMenuPage.Load, $"Save{Math.Min(index, campaigns.Count - 1)}");
        if (Campaigns is not null)
        {
            await Campaigns.Delete(gone.Id);
        }
    }
}
