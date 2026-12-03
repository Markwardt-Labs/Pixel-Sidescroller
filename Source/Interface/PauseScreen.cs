namespace Markwardt.PixelSidescroller;

/// <summary>The pause menu, with a page listing every control.</summary>
internal sealed partial class PauseScreen : Control
{
    private readonly List<Button> choices = [];
    private Control main = null!;
    private Control controls = null!;
    private Label note = null!;
    private int selected;
    private bool opening;
    private bool quitting;
    private bool canDress;
    private bool canPack;
    private bool canRead;

    /// <summary>Raised when the menu closes, however it closes.</summary>
    public event Action? Closed;

    /// <summary>Raised after closing, when the player asked for the wardrobe.</summary>
    public event Action? WardrobeChosen;

    /// <summary>Raised after closing, when the player asked for the satchel.</summary>
    public event Action? SatchelChosen;

    /// <summary>Raised after closing, when the player asked for the journal.</summary>
    public event Action? JournalChosen;

    /// <summary>Gets or sets how loud the sound effects and the music are.</summary>
    [Inject]
    public ILoudness? Loudness { get; set; }

    /// <summary>Gets or sets where sound effects are asked for.</summary>
    [Inject]
    public ISounds? Sounds { get; set; }

    /// <summary>Gets or sets the window, for switching its size and closing the game.</summary>
    [Inject]
    public IGameWindow? View { get; set; }

    /// <summary>Gets or sets the input that highlights the line above.</summary>
    [Inject(ActionKeys.MenuUp)]
    public IInput? Up { get; set; }

    /// <summary>Gets or sets the input that highlights the line below.</summary>
    [Inject(ActionKeys.MenuDown)]
    public IInput? Down { get; set; }

    /// <summary>Gets or sets the input that chooses the highlighted line.</summary>
    [Inject(ActionKeys.MenuAccept)]
    public IInput? Accept { get; set; }

    /// <summary>Gets or sets the using input, which also chooses.</summary>
    [Inject(ActionKeys.Interact)]
    public IInput? Interact { get; set; }

    /// <summary>Gets or sets the input that goes back.</summary>
    [Inject(ActionKeys.MenuClose)]
    public IInput? Back { get; set; }

    /// <summary>Gets or sets the pause input, which also goes back.</summary>
    [Inject(ActionKeys.Pause)]
    public IInput? Pause { get; set; }

    /// <summary>Gets the highlighted line.</summary>
    public PauseChoice Selected => (PauseChoice)selected;

    /// <summary>Gets whether the page of controls is showing.</summary>
    public bool ShowingControls => controls.Visible;

    /// <inheritdoc />
    public override void _Ready()
    {
        this.Add(new ColorRect { Color = new Color(0.03f, 0.02f, 0.05f, 0.72f), Size = new Vector2(640, 360) });
        BuildMain();
        BuildControls();
        Visible = false;
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (!Visible)
        {
            return;
        }

        // F11 can change this while the menu is up.
        choices[(int)PauseChoice.Display].Text = View?.Fullscreen == true ? "Display: fullscreen" : "Display: window";
        choices[(int)PauseChoice.Sound].Text = Volume("Sound", Loudness?.Level ?? 1);
        choices[(int)PauseChoice.Music].Text = Volume("Music", Loudness?.Music ?? 1);

        // The press that opened the menu is still "just pressed" during the step it opened in.
        if (opening)
        {
            opening = false;
            return;
        }

        bool back = Back?.IsJustPressed() == true || Pause?.IsJustPressed() == true;
        bool accept = Accept?.IsJustPressed() == true || Interact?.IsJustPressed() == true;
        if (controls.Visible)
        {
            if (back || accept)
            {
                ShowControls(false);
            }
        }
        else if (back)
        {
            Close();
        }
        else if (Up?.IsJustPressed() == true)
        {
            Move(-1);
        }
        else if (Down?.IsJustPressed() == true)
        {
            Move(1);
        }
        else if (accept)
        {
            Choose();
        }
    }

    /// <summary>Shows the menu.</summary>
    /// <param name="dress">Whether the wardrobe can be opened from here and now.</param>
    /// <param name="pack">Whether the satchel can be opened from here and now.</param>
    /// <param name="read">Whether the journal can be opened from here and now.</param>
    public void Open(bool dress = true, bool pack = true, bool read = true)
    {
        canDress = dress;
        canPack = pack;
        canRead = read;
        selected = 0;
        quitting = false;
        opening = true;
        Visible = true;
        ShowControls(false);
        Refresh();
    }

    private void Close()
    {
        Visible = false;
        Closed?.Invoke();
    }

    private void Move(int step)
    {
        do
        {
            selected = Mathf.PosMod(selected + step, choices.Count);
        }
        while (choices[selected].Disabled);
        quitting = false;
        Sounds?.Play(Sound.MenuMove);
        Refresh();
    }

    private void Select(int index)
    {
        if (index != selected && !choices[index].Disabled)
        {
            selected = index;
            quitting = false;
            Refresh();
        }
    }

    private async void Choose()
    {
        Sounds?.Play(Sound.MenuSelect);
        switch (Selected)
        {
            case PauseChoice.Resume:
                Close();
                break;
            case PauseChoice.Wardrobe:
                Close();
                WardrobeChosen?.Invoke();
                break;
            case PauseChoice.Satchel:
                Close();
                SatchelChosen?.Invoke();
                break;
            case PauseChoice.Journal:
                Close();
                JournalChosen?.Invoke();
                break;
            case PauseChoice.Controls:
                ShowControls(true);
                break;
            case PauseChoice.Sound:
                if (Loudness is not null)
                {
                    await Loudness.Next();

                    // Heard at the new volume.
                    Sounds?.Play(Sound.MenuSelect);
                }

                break;
            case PauseChoice.Music:
                if (Loudness is not null)
                {
                    await Loudness.NextMusic();
                }

                break;
            case PauseChoice.Display:
                if (View is not null)
                {
                    View.Fullscreen = !View.Fullscreen;
                }

                break;
            case PauseChoice.Quit:
                // Asked twice, so that one slip does not end the game.
                if (quitting)
                {
                    View?.Close();
                }

                quitting = true;
                Refresh();
                break;
        }
    }

    private string Volume(string name, float level) => level > 0 ? $"{name}: {Mathf.RoundToInt(level * 100)}%" : $"{name}: off";

    private void ShowControls(bool shown)
    {
        controls.Visible = shown;
        main.Visible = !shown;
    }

    private void Refresh()
    {
        choices[(int)PauseChoice.Wardrobe].Disabled = !canDress;
        choices[(int)PauseChoice.Satchel].Disabled = !canPack;
        choices[(int)PauseChoice.Journal].Disabled = !canRead;
        choices[(int)PauseChoice.Quit].Text = quitting ? "Choose again to quit" : "Quit game";
        for (int i = 0; i < choices.Count; i++)
        {
            choices[i].ThemeTypeVariation = i == selected ? "RowSelected" : "Button";
        }

        note.Text = quitting ? "Your satchel, quests, gear and look are saved" : string.Empty;
    }

    private void BuildMain()
    {
        main = this.Add(new Control { Name = "Main", MouseFilter = MouseFilterEnum.Ignore });
        main.Add(new PanelContainer { ThemeTypeVariation = "Frame", Position = new Vector2(220, 40), Size = new Vector2(200, 262) });
        main.Add(new Label { Text = "Paused", ThemeTypeVariation = "Title", Position = new Vector2(220, 47), Size = new Vector2(200, 20), HorizontalAlignment = HorizontalAlignment.Center });
        string[] names = ["Resume", "Wardrobe", "Satchel", "Journal", "Controls", "Display", "Sound", "Music", "Quit game"];
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            Button button = main.Add(new Button { Name = $"{(PauseChoice)i}", Text = names[i], Position = new Vector2(240, 71 + (i * 21)), FocusMode = FocusModeEnum.None });
            button.Size = new Vector2(160, 19);
            button.MouseEntered += () => Select(index);
            button.Pressed += () =>
            {
                Select(index);
                Choose();
            };
            choices.Add(button);
        }

        note = main.Add(new Label { Name = "Note", ThemeTypeVariation = "Small", Position = new Vector2(220, 270), Size = new Vector2(200, 10), HorizontalAlignment = HorizontalAlignment.Center });
        HBoxContainer keys = main.Add(new HBoxContainer { Position = new Vector2(220, 282), Size = new Vector2(200, 12), Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore });
        keys.AddThemeConstantOverride("separation", 9);
        keys.AddChild(new KeyHint { Cap = "W/S", Text = "Choose" });
        keys.AddChild(new KeyHint { Cap = "Enter", Text = "Select" });
        keys.AddChild(new KeyHint { Cap = "Esc", Text = "Resume" });
    }

    private void BuildControls()
    {
        controls = this.Add(new Control { Name = "ControlsPage", MouseFilter = MouseFilterEnum.Ignore, Visible = false });
        controls.Add(new PanelContainer { ThemeTypeVariation = "Frame", Position = new Vector2(40, 34), Size = new Vector2(560, 292) });
        controls.Add(new Label { Text = "Controls", ThemeTypeVariation = "Title", Position = new Vector2(56, 42), Size = new Vector2(300, 20) });
        Column(
            56,
            ("Moving", [("A/D", "Move"), ("Space", "Jump, hold for higher"), ("Shift", "Sprint or gallop"), ("S", "Sneak or crouch")]),
            ("World", [("E", "Talk, enter, gather, use"), ("R", "Ride or dismount"), ("B", "Satchel"), ("Q/Z", "Use item, next item"), ("C", "Wardrobe")]));
        Column(
            238,
            ("Fighting", [("J", "Attack (or left click)"), ("K", "Second move (right click)"), ("L", "Special move"), ("I", "Heal or smoke"), ("F", "Dodge; mount attacks"), ("W/S", "Aim the bow")]),
            ("Styles", [("1 - 4", "Choose a style"), ("Tab", "Next style")]));
        Column(
            420,
            ("Screens", [("W/S", "Choose"), ("A/D", "Change"), ("Enter", "Select"), ("Esc", "Back")]),
            ("Game", [("Esc", "Pause"), ("F11", "Fullscreen or window")]));
        Button back = controls.Add(new Button { Name = "ControlsBack", Text = "Back", ThemeTypeVariation = "Primary", Position = new Vector2(270, 297), FocusMode = FocusModeEnum.None });
        back.Size = new Vector2(100, 18);
        back.Pressed += () => ShowControls(false);
    }

    private void Column(float x, params (string Heading, (string Key, string Action)[] Keys)[] groups)
    {
        VBoxContainer column = controls.Add(new VBoxContainer { Position = new Vector2(x, 74), Size = new Vector2(166, 214), MouseFilter = MouseFilterEnum.Ignore });
        column.AddThemeConstantOverride("separation", 5);
        foreach ((string heading, (string Key, string Action)[] keys) in groups)
        {
            column.AddChild(new Label { Text = heading, ThemeTypeVariation = "Heading" });
            foreach ((string key, string action) in keys)
            {
                column.AddChild(new KeyHint { Cap = key, Text = action, TextStyle = "Label" });
            }

            column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 5), MouseFilter = MouseFilterEnum.Ignore });
        }
    }
}
