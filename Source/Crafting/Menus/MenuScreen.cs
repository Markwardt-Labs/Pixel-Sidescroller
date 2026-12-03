namespace Markwardt.PixelSidescroller;

/// <summary>Shows a menu: its lines on the left and what the highlighted one means on the right.</summary>
internal sealed partial class MenuScreen : Control
{
    private readonly List<(Button Button, TextureRect Icon, Label Value)> lines = [];
    private readonly Color ink = Color.Color8(232, 224, 208);
    private readonly Color gold = Color.Color8(255, 214, 110);
    private readonly int visibleLines = 12;
    private readonly int lineHeight = 20;
    private readonly int firstLine = 66;
    private IMenu? menu;
    private Texture2D? icons;
    private ColorRect highlight = null!;
    private Label title = null!;
    private Label header = null!;
    private Label detail = null!;
    private Label status = null!;
    private Label more = null!;
    private int top;
    private bool opening;

    /// <summary>Raised when the menu closes, however it closes.</summary>
    public event Action? Closed;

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
        Add(new ColorRect { Color = new Color(0.04f, 0.03f, 0.06f, 0.62f), Size = new Vector2(640, 360) });
        Add(new ColorRect { Color = Color.Color8(44, 36, 52), Position = new Vector2(20, 16), Size = new Vector2(600, 328) });
        title = Text("Title", new Vector2(20, 24), 600, HorizontalAlignment.Center, 12);
        title.Modulate = gold;
        header = Text("Header", new Vector2(32, 44), 576, HorizontalAlignment.Center, 10);
        highlight = Add(new ColorRect { Color = Color.Color8(80, 64, 92), Size = new Vector2(344, 19), MouseFilter = MouseFilterEnum.Ignore });
        for (int i = 0; i < visibleLines; i++)
        {
            lines.Add(Line(i));
        }

        Add(new ColorRect { Color = Color.Color8(34, 28, 42), Position = new Vector2(388, 66), Size = new Vector2(220, 240), MouseFilter = MouseFilterEnum.Ignore });
        detail = Text("Detail", new Vector2(396, 72), 204, HorizontalAlignment.Left, 10);
        detail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        detail.Size = new Vector2(204, 228);
        status = Text("Status", new Vector2(32, 310), 576, HorizontalAlignment.Center, 10);
        status.Modulate = gold;
        more = Text("More", new Vector2(300, 297), 80, HorizontalAlignment.Right, 9);
        Label hint = Text("Hint", new Vector2(32, 326), 576, HorizontalAlignment.Center, 9);
        hint.Text = "W / S: choose    E / Enter: select    C / Esc: close";
        hint.Modulate = new Color(ink, 0.6f);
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
            menu.Move(-1);
            Refresh();
        }
        else if (Down?.IsJustPressed() == true)
        {
            menu.Move(1);
            Refresh();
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

        if (!menu.Accept())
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
        detail.Text = rows[menu.Selected].Detail;
        more.Text = rows.Count > top + visibleLines ? "more below" : top > 0 ? "more above" : string.Empty;
        for (int i = 0; i < visibleLines; i++)
        {
            bool used = top + i < rows.Count;
            (Button button, TextureRect icon, Label value) = lines[i];
            button.Visible = used;
            icon.Visible = used && rows[top + i].Icon is not null && icons is not null;
            value.Visible = used;
            if (!used)
            {
                continue;
            }

            MenuRow row = rows[top + i];
            Color color = top + i == menu.Selected ? gold : ink;
            color.A = row.Enabled ? 1 : 0.45f;
            button.Text = row.Label;
            button.Modulate = color;
            value.Text = row.Value;
            value.Modulate = color;
            if (icon.Visible)
            {
                icon.Texture = new AtlasTexture { Atlas = icons, Region = new Rect2(row.Icon!.Value * 18, 0, 18, 18) };
                icon.Modulate = new Color(1, 1, 1, color.A);
            }
        }

        highlight.Position = new Vector2(32, firstLine + ((menu.Selected - top) * lineHeight));
    }

    private (Button, TextureRect, Label) Line(int index)
    {
        int y = firstLine + (index * lineHeight);
        Button button = new() { Name = $"Line{index}", Position = new Vector2(54, y), Alignment = HorizontalAlignment.Left, FocusMode = FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", 10);
        foreach (string state in new[] { "normal", "hover", "pressed" })
        {
            button.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }

        // Row colors come from Modulate, so the theme's own text colors are neutral.
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color" })
        {
            button.AddThemeColorOverride(state, Colors.White);
        }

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
        Add(button);
        button.Size = new Vector2(320, 19);
        TextureRect icon = Add(new TextureRect { Position = new Vector2(34, y + 1), MouseFilter = MouseFilterEnum.Ignore });
        Label value = Text($"Value{index}", new Vector2(260, y + 3), 112, HorizontalAlignment.Right, 10);
        return (button, icon, value);
    }

    private Label Text(string name, Vector2 position, float width, HorizontalAlignment alignment, int size)
    {
        Label label = new() { Name = name, Position = position, Size = new Vector2(width, 14), HorizontalAlignment = alignment, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeConstantOverride("line_spacing", 0);
        return Add(label);
    }

    private T Add<T>(T child)
        where T : Node
    {
        AddChild(child);
        return child;
    }
}
