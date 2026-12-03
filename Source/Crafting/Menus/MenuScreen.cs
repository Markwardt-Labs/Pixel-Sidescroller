namespace Markwardt.PixelSidescroller;

/// <summary>Shows a menu: its lines on the left and what the highlighted one means on a card to the right.</summary>
internal sealed partial class MenuScreen : Control
{
    private readonly List<(Button Button, TextureRect Icon, Label Value)> lines = [];
    private readonly int visibleLines = 12;
    private readonly int lineHeight = 19;
    private readonly int firstLine = 68;
    private IMenu? menu;
    private Texture2D? icons;
    private ColorRect thumb = null!;
    private Label title = null!;
    private Label header = null!;
    private Label subject = null!;
    private Label detail = null!;
    private Label status = null!;
    private Label more = null!;
    private Control portrait = null!;
    private TextureRect portraitIcon = null!;
    private VBoxContainer needs = null!;
    private Button action = null!;
    private int top;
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
        for (int i = 0; i < visibleLines; i++)
        {
            lines.Add(Line(i));
        }

        BuildCard();
        Visible = false;
        if (IconArt is not null)
        {
            icons = await IconArt.Load();
        }
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (!Visible || menu is null)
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
            Choose();
        }
    }

    /// <summary>Shows a menu.</summary>
    /// <param name="shown">The menu.</param>
    public void Open(IMenu shown)
    {
        menu = shown;
        menu.Open();
        top = 0;
        Visible = true;
        opening = true;
        Refresh();
    }

    private void Move(int step)
    {
        menu!.Move(step);
        Sounds?.Play(Sound.MenuMove);
        Refresh();
    }

    private void Close()
    {
        Visible = false;
        Closed?.Invoke();
    }

    private void Choose()
    {
        if (menu is null)
        {
            return;
        }

        // Read before choosing, which can change what the line is.
        MenuRow row = menu.Rows[Math.Min(menu.Selected, menu.Rows.Count - 1)];
        bool open = menu.Accept();
        Sounds?.Play(row.Enabled ? row.Sound : Sound.MenuMove);
        if (!open)
        {
            Close();
            return;
        }

        Refresh();
    }

    private void Refresh()
    {
        if (menu is null)
        {
            return;
        }

        IReadOnlyList<MenuRow> rows = menu.Rows;

        // Scroll just far enough to keep the highlighted line on show.
        top = Math.Clamp(top, Math.Max(menu.Selected - visibleLines + 1, 0), menu.Selected);
        top = Math.Min(top, Math.Max(rows.Count - visibleLines, 0));
        title.Text = menu.Title;
        header.Text = menu.Header;
        status.Text = menu.Status;
        more.Text = rows.Count > top + visibleLines ? "more below" : top > 0 ? "more above" : string.Empty;
        for (int i = 0; i < visibleLines; i++)
        {
            ShowLine(i, top + i < rows.Count ? rows[top + i] : null);
        }

        ShowScroll(rows.Count);
        ShowCard(rows[menu.Selected]);
    }

    private void ShowLine(int index, MenuRow? row)
    {
        (Button button, TextureRect icon, Label value) = lines[index];
        button.Visible = row is not null;
        icon.Visible = row?.Icon is not null && icons is not null;
        value.Visible = row is not null;
        if (row is null)
        {
            return;
        }

        bool selected = top + index == menu!.Selected;
        Color faded = new(1, 1, 1, row.Enabled ? 1 : 0.6f);
        button.Text = row.Label;
        button.ThemeTypeVariation = selected ? "ListRowSelected" : "ListRow";
        button.Modulate = faded;
        value.Text = row.Value;
        value.Modulate = faded;
        if (icon.Visible)
        {
            icon.Texture = Icon(row.Icon!.Value);
            icon.Modulate = faded;
        }
    }

    private void ShowScroll(int count)
    {
        thumb.Visible = count > visibleLines;
        if (thumb.Visible)
        {
            float track = (visibleLines * lineHeight) - 1;
            thumb.Position = new Vector2(349, firstLine + (track * top / count));
            thumb.Size = new Vector2(2, track * visibleLines / count);
        }
    }

    private void ShowCard(MenuRow row)
    {
        subject.Text = row.Label;
        detail.Text = row.Detail;
        bool pictured = row.Icon is not null && icons is not null;
        portrait.Visible = pictured;
        if (pictured)
        {
            portraitIcon.Texture = Icon(row.Icon!.Value);
        }

        subject.Position = new Vector2(pictured ? 414 : 372, 78);
        subject.Size = new Vector2(pictured ? 164 : 206, 32);
        foreach (Node old in needs.GetChildren())
        {
            needs.RemoveChild(old);
            old.QueueFree();
        }

        foreach (MenuNeed need in row.Needs)
        {
            needs.AddChild(Requirement(need));
        }

        action.Visible = row.Action.Length > 0;
        action.Text = row.Action;
        action.Disabled = !row.Enabled;
    }

    private HBoxContainer Requirement(MenuNeed need)
    {
        HBoxContainer line = new() { MouseFilter = MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 4);
        if (icons is not null)
        {
            line.AddChild(new TextureRect { Texture = Icon(need.Icon), TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        }

        line.AddChild(new Label { Text = need.Name, SizeFlagsHorizontal = SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Center });
        Label count = line.Add(new Label { Text = $"{need.Have} / {need.Need}", ThemeTypeVariation = "Strong", VerticalAlignment = VerticalAlignment.Center });
        count.AddThemeColorOverride("font_color", GetThemeColor(need.Have >= need.Need ? "good" : "bad", "Palette"));
        return line;
    }

    private AtlasTexture Icon(int index) => new() { Atlas = icons, Region = new Rect2(index * 18, 0, 18, 18) };

    private void BuildWindow()
    {
        this.Add(new ColorRect { Color = new Color(0.03f, 0.02f, 0.05f, 0.66f), Size = new Vector2(640, 360) });
        this.Add(new PanelContainer { ThemeTypeVariation = "Frame", Position = new Vector2(40, 20), Size = new Vector2(560, 320) });
        title = Text("Title", "Title", new Vector2(56, 27), new Vector2(480, 20));
        header = Text("Header", "Muted", new Vector2(56, 49), new Vector2(528, 12));
        this.Add(new ColorRect { Color = new Color(GetThemeColor("brass", "Palette"), 0.7f), Position = new Vector2(52, 63), Size = new Vector2(536, 0.67f), MouseFilter = MouseFilterEnum.Ignore });
        Button close = this.Add(new Button { Name = "Dismiss", Text = "×", ThemeTypeVariation = "Arrow", Position = new Vector2(573, 29), FocusMode = FocusModeEnum.None });
        close.Size = new Vector2(16, 16);
        close.Pressed += Close;
        thumb = this.Add(new ColorRect { Color = GetThemeColor("brass", "Palette"), MouseFilter = MouseFilterEnum.Ignore });
        more = Text("More", "Small", new Vector2(268, 296), new Vector2(80, 10));
        more.HorizontalAlignment = HorizontalAlignment.Right;
        status = Text("Status", "Strong", new Vector2(56, 305), new Vector2(528, 12));
        status.HorizontalAlignment = HorizontalAlignment.Center;
        status.AddThemeColorOverride("font_color", status.GetThemeColor("gold", "Palette"));
        HBoxContainer keys = this.Add(new HBoxContainer { Name = "Keys", Position = new Vector2(52, 321), Size = new Vector2(536, 12), Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore });
        keys.AddThemeConstantOverride("separation", 12);
        keys.AddChild(new KeyHint { Cap = "W/S", Text = "Choose" });
        keys.AddChild(new KeyHint { Cap = "E", Text = "Select" });
        keys.AddChild(new KeyHint { Cap = "Esc", Text = "Close" });
    }

    private void BuildCard()
    {
        this.Add(new PanelContainer { ThemeTypeVariation = "Card", Position = new Vector2(362, 68), Size = new Vector2(226, 228), MouseFilter = MouseFilterEnum.Ignore });
        portrait = this.Add(new Control { MouseFilter = MouseFilterEnum.Ignore });
        portrait.Add(new PanelContainer { ThemeTypeVariation = "Slot", Position = new Vector2(370, 76), Size = new Vector2(38, 38), MouseFilter = MouseFilterEnum.Ignore });

        // Twice the size of the art, which is a whole multiple, so its pixels stay square.
        portraitIcon = portrait.Add(new TextureRect { Position = new Vector2(371, 77), Size = new Vector2(36, 36), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        subject = Text("Subject", "Heading", new Vector2(414, 78), new Vector2(164, 32));
        subject.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        subject.VerticalAlignment = VerticalAlignment.Center;
        VBoxContainer body = this.Add(new VBoxContainer { Position = new Vector2(372, 120), Size = new Vector2(206, 148), MouseFilter = MouseFilterEnum.Ignore });
        body.AddThemeConstantOverride("separation", 6);
        detail = body.Add(new Label { Name = "Detail", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        needs = body.Add(new VBoxContainer { Name = "Needs", MouseFilter = MouseFilterEnum.Ignore });
        needs.AddThemeConstantOverride("separation", 1);
        action = this.Add(new Button { Name = "Act", ThemeTypeVariation = "Primary", Position = new Vector2(372, 272), FocusMode = FocusModeEnum.None });
        action.Size = new Vector2(206, 18);
        action.Pressed += Choose;
    }

    private (Button, TextureRect, Label) Line(int index)
    {
        int y = firstLine + (index * lineHeight);
        Button button = this.Add(new Button { Name = $"Line{index}", Position = new Vector2(52, y), Alignment = HorizontalAlignment.Left, FocusMode = FocusModeEnum.None, ThemeTypeVariation = "ListRow", ClipText = true });
        button.Size = new Vector2(294, lineHeight - 1);
        button.MouseEntered += () =>
        {
            menu?.Select(top + index);
            Refresh();
        };
        button.Pressed += () =>
        {
            menu?.Select(top + index);
            Choose();
        };
        TextureRect icon = this.Add(new TextureRect { Position = new Vector2(55, y), TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        Label value = Text($"Value{index}", "Muted", new Vector2(250, y), new Vector2(90, lineHeight - 1));
        value.HorizontalAlignment = HorizontalAlignment.Right;
        value.VerticalAlignment = VerticalAlignment.Center;
        return (button, icon, value);
    }

    private Label Text(string name, string variation, Vector2 position, Vector2 size)
    {
        Label label = this.Add(new Label { Name = name, ThemeTypeVariation = variation, Position = position, MouseFilter = MouseFilterEnum.Ignore });
        label.Size = size;
        return label;
    }
}
