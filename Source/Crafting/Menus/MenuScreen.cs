namespace Markwardt.PixelSidescroller;

/// <summary>A window onto one menu, as a station in the world opens it.</summary>
internal sealed partial class MenuScreen : Control
{
    private MenuPane pane = null!;
    private Label title = null!;
    private bool opening;

    /// <summary>Raised when the menu closes, however it closes.</summary>
    public event Action? Closed;

    /// <summary>Gets or sets where sound effects are asked for.</summary>
    [Inject]
    public ISounds? Sounds { get; set; }

    /// <summary>Gets or sets the item icons.</summary>
    [Inject(ItemKeys.Icons)]
    public IAsset<Texture2D>? IconArt { get; set; }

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

    /// <summary>Gets or sets the input that closes the menu.</summary>
    [Inject(ActionKeys.MenuClose)]
    public IInput? Back { get; set; }

    /// <inheritdoc />
    public override async void _Ready()
    {
        BuildWindow();
        Visible = false;
        if (IconArt is not null)
        {
            pane.Icons = await IconArt.Load();
        }
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (!Visible)
        {
            return;
        }

        // The press that opened the menu is still "just pressed" during the step it opened in.
        if (opening)
        {
            opening = false;
            return;
        }

        if (Back?.IsJustPressed() == true)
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
        else if (Accept?.IsJustPressed() == true || Interact?.IsJustPressed() == true)
        {
            pane.Choose();
        }
    }

    /// <summary>Shows a menu.</summary>
    /// <param name="shown">The menu.</param>
    public void Open(IMenu shown)
    {
        Visible = true;
        opening = true;
        title.Text = shown.Title;
        pane.Present(shown);
    }

    private void Move(int step)
    {
        if (pane.Move(step))
        {
            Sounds?.Play(Sound.MenuMove);
        }
    }

    private void Close()
    {
        Visible = false;
        Closed?.Invoke();
    }

    private void OnChose(Sound sound, bool open)
    {
        Sounds?.Play(sound);
        if (!open)
        {
            Close();
        }
    }

    private void BuildWindow()
    {
        this.Add(new ColorRect { Color = new Color(0.03f, 0.02f, 0.05f, 0.66f), Size = new Vector2(640, 360) });
        this.Add(new PanelContainer { ThemeTypeVariation = "Frame", Position = new Vector2(40, 20), Size = new Vector2(560, 320) });
        title = this.Add(new Label { Name = "Title", ThemeTypeVariation = "Title", Position = new Vector2(56, 27), MouseFilter = MouseFilterEnum.Ignore });
        title.Size = new Vector2(480, 20);
        pane = this.Add(new MenuPane { Name = "Pane" });
        pane.Chose += OnChose;
        IconButton close = this.Add(new IconButton { Name = "Dismiss", Mark = ButtonIcon.Close, Position = new Vector2(573, 29) });
        close.Size = new Vector2(16, 16);
        close.Pressed += Close;
        HBoxContainer keys = this.Add(new HBoxContainer { Name = "Keys", Position = new Vector2(52, 321), Size = new Vector2(536, 12), Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore });
        keys.AddThemeConstantOverride("separation", 12);
        keys.AddChild(new KeyHint { Cap = "W/S", Text = "Choose" });
        keys.AddChild(new KeyHint { Cap = "E", Text = "Select" });
        keys.AddChild(new KeyHint { Cap = "Esc", Text = "Close" });
    }
}
