namespace Markwardt.PixelSidescroller;

/// <summary>
/// The body of a menu: its header, its lines on the left, what the highlighted one means on a card to the right and
/// what the last choice led to. Whatever frames it acts on what is chosen.
/// </summary>
internal sealed partial class MenuPane : Control
{
    private readonly List<(Button Button, TextureRect Icon, Label Value)> lines = [];
    private readonly int visibleLines = 12;
    private readonly int lineHeight = 19;
    private readonly int firstLine = 68;
    private IMenu? menu;
    private ColorRect thumb = null!;
    private Label header = null!;
    private Label empty = null!;
    private Control card = null!;
    private Label subject = null!;
    private Label detail = null!;
    private Label status = null!;
    private Label more = null!;
    private Control portrait = null!;
    private TextureRect portraitIcon = null!;
    private VBoxContainer needs = null!;
    private Button action = null!;
    private int top;

    /// <summary>Raised after a line is chosen, with what it sounds like and whether the menu stays open.</summary>
    public event Action<Sound, bool>? Chose;

    /// <summary>Raised when the highlighted line, or what it offers, may have changed.</summary>
    public event Action? Shown;

    /// <summary>Gets whether the highlighted line has something to be done with it.</summary>
    public bool Offers => menu is { Rows.Count: > 0 } && menu.Rows[Math.Min(menu.Selected, menu.Rows.Count - 1)].Action.Length > 0;

    /// <summary>Gets or sets the item icons.</summary>
    public Texture2D? Icons { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        header = Text("Header", "Muted", new Vector2(56, 49), new Vector2(528, 12));
        this.Add(new ColorRect { Color = new Color(GetThemeColor("brass", "Palette"), 0.7f), Position = new Vector2(52, 63), Size = new Vector2(536, 0.67f), MouseFilter = MouseFilterEnum.Ignore });
        thumb = this.Add(new ColorRect { Color = GetThemeColor("brass", "Palette"), MouseFilter = MouseFilterEnum.Ignore });
        more = Text("More", "Small", new Vector2(208, 296), new Vector2(140, 10));
        more.HorizontalAlignment = HorizontalAlignment.Right;
        status = Text("Status", "Strong", new Vector2(56, 305), new Vector2(528, 12));
        status.HorizontalAlignment = HorizontalAlignment.Center;
        status.AddThemeColorOverride("font_color", status.GetThemeColor("gold", "Palette"));
        empty = Text("Empty", "Muted", new Vector2(56, 76), new Vector2(288, 12));
        empty.Text = "Nothing here yet.";
        empty.Visible = false;
        for (int i = 0; i < visibleLines; i++)
        {
            lines.Add(Line(i));
        }

        BuildCard();
    }

    /// <summary>Shows a menu from its first line.</summary>
    /// <param name="shown">The menu.</param>
    public void Present(IMenu shown)
    {
        menu = shown;
        menu.Open();
        top = 0;
        Refresh();
    }

    /// <summary>Moves the highlight.</summary>
    /// <param name="step">Lines to move; negative is up.</param>
    /// <returns>Whether there was anywhere to move.</returns>
    public bool Move(int step)
    {
        if (menu is null || menu.Rows.Count == 0)
        {
            return false;
        }

        menu.Move(step);
        Refresh();
        return true;
    }

    /// <summary>Chooses the highlighted line.</summary>
    public void Choose()
    {
        if (menu is null || menu.Rows.Count == 0)
        {
            return;
        }

        // Read before choosing, which can change what the line is.
        MenuRow row = menu.Rows[Math.Min(menu.Selected, menu.Rows.Count - 1)];
        bool open = menu.Accept();
        if (open)
        {
            Refresh();
        }

        Chose?.Invoke(row.Enabled ? row.Sound : Sound.MenuMove, open);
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
        header.Text = menu.Header;
        status.Text = menu.Status;
        bool below = rows.Count > top + visibleLines;
        more.Text = below && top > 0 ? "more above and below" : below ? "more below" : top > 0 ? "more above" : string.Empty;
        for (int i = 0; i < visibleLines; i++)
        {
            ShowLine(i, top + i < rows.Count ? rows[top + i] : null);
        }

        ShowScroll(rows.Count);
        empty.Visible = rows.Count == 0;
        card.Visible = rows.Count > 0;
        if (rows.Count > 0)
        {
            ShowCard(rows[Math.Min(menu.Selected, rows.Count - 1)]);
        }

        Shown?.Invoke();
    }

    private void ShowLine(int index, MenuRow? row)
    {
        (Button button, TextureRect icon, Label value) = lines[index];
        button.Visible = row is not null;
        icon.Visible = row?.Icon is not null && Icons is not null;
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
        bool pictured = row.Icon is not null && Icons is not null;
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
        if (Icons is not null)
        {
            line.AddChild(new TextureRect { Texture = Icon(need.Icon), TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        }

        line.AddChild(new Label { Text = need.Name, SizeFlagsHorizontal = SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Center });
        Label count = line.Add(new Label { Text = $"{need.Have} / {need.Need}", ThemeTypeVariation = "Strong", VerticalAlignment = VerticalAlignment.Center });
        count.AddThemeColorOverride("font_color", GetThemeColor(need.Have >= need.Need ? "good" : "bad", "Palette"));
        return line;
    }

    private AtlasTexture Icon(int index) => new() { Atlas = Icons, Region = new Rect2(index * 18, 0, 18, 18) };

    private void BuildCard()
    {
        card = this.Add(new Control { MouseFilter = MouseFilterEnum.Ignore });
        card.Add(new PanelContainer { ThemeTypeVariation = "Card", Position = new Vector2(362, 68), Size = new Vector2(226, 228), MouseFilter = MouseFilterEnum.Ignore });
        portrait = card.Add(new Control { MouseFilter = MouseFilterEnum.Ignore });
        portrait.Add(new PanelContainer { ThemeTypeVariation = "Slot", Position = new Vector2(370, 76), Size = new Vector2(38, 38), MouseFilter = MouseFilterEnum.Ignore });

        // Twice the size of the art, which is a whole multiple, so its pixels stay square.
        portraitIcon = portrait.Add(new TextureRect { Position = new Vector2(371, 77), Size = new Vector2(36, 36), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        subject = card.Add(new Label { Name = "Subject", ThemeTypeVariation = "Heading", Position = new Vector2(414, 78), MouseFilter = MouseFilterEnum.Ignore });
        subject.Size = new Vector2(164, 32);
        subject.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        subject.VerticalAlignment = VerticalAlignment.Center;
        VBoxContainer body = card.Add(new VBoxContainer { Position = new Vector2(372, 120), Size = new Vector2(206, 148), MouseFilter = MouseFilterEnum.Ignore });
        body.AddThemeConstantOverride("separation", 6);
        detail = body.Add(new Label { Name = "Detail", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        needs = body.Add(new VBoxContainer { Name = "Needs", MouseFilter = MouseFilterEnum.Ignore });
        needs.AddThemeConstantOverride("separation", 1);
        action = card.Add(new Button { Name = "Act", ThemeTypeVariation = "Primary", Position = new Vector2(372, 272), FocusMode = FocusModeEnum.None });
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
