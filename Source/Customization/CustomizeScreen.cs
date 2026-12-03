namespace Markwardt.PixelSidescroller;

/// <summary>The customization screen: the choices beside an animated preview of the character.</summary>
internal sealed partial class CustomizeScreen : Control
{
    private readonly List<(Label Label, Label Value, ColorRect Swatch, Button? Back, Button Forward)> lines = [];
    private readonly Color ink = Color.Color8(232, 224, 208);
    private readonly Color gold = Color.Color8(255, 214, 110);
    private readonly int lineHeight = 24;
    private readonly int firstLine = 56;
    private ColorRect highlight = null!;
    private Sprite2D preview = null!;
    private double clock;
    private bool opening;

    /// <summary>Raised when the appearance being chosen changes.</summary>
    public event Action<Appearance>? Changed;

    /// <summary>Raised when the player closes the screen.</summary>
    public event Action? Closed;

    /// <summary>Gets or sets the choices.</summary>
    [Inject]
    public ICustomizer? Customizer { get; set; }

    /// <summary>Gets or sets the preview's frame picker.</summary>
    [Inject]
    public IPlayerAnimator? Animator { get; set; }

    /// <summary>Gets or sets the input that selects the line above.</summary>
    [Inject(ActionKeys.MenuUp)]
    public IInput? Up { get; set; }

    /// <summary>Gets or sets the input that selects the line below.</summary>
    [Inject(ActionKeys.MenuDown)]
    public IInput? Down { get; set; }

    /// <summary>Gets or sets the input that goes to the previous choice.</summary>
    [Inject(ActionKeys.MenuLeft)]
    public IInput? Left { get; set; }

    /// <summary>Gets or sets the input that goes to the next choice.</summary>
    [Inject(ActionKeys.MenuRight)]
    public IInput? Right { get; set; }

    /// <summary>Gets or sets the input that acts on the selected line.</summary>
    [Inject(ActionKeys.MenuAccept)]
    public IInput? Accept { get; set; }

    /// <summary>Gets or sets the input that closes the screen.</summary>
    [Inject(ActionKeys.MenuClose)]
    public IInput? Back { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        Add(this, new ColorRect { Color = new Color(0.04f, 0.03f, 0.06f, 0.62f), Size = new Vector2(640, 360) });
        BuildPreview();
        BuildChoices();
        Visible = false;
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (!Visible || Customizer is null)
        {
            return;
        }

        Animate(delta);

        // The press that opened the screen is still "just pressed" during the step it opened in.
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
            Customizer.Move(-1);
            Refresh();
        }
        else if (Down?.IsJustPressed() == true)
        {
            Customizer.Move(1);
            Refresh();
        }
        else if (Left?.IsJustPressed() == true)
        {
            Change(-1);
        }
        else if (Right?.IsJustPressed() == true)
        {
            Change(1);
        }
        else if (Accept?.IsJustPressed() == true)
        {
            Use();
        }
    }

    /// <summary>Shows the screen.</summary>
    /// <param name="appearance">The appearance now worn.</param>
    public void Open(Appearance appearance)
    {
        Customizer?.Open(appearance);
        Visible = true;
        opening = true;
        clock = 0;
        Refresh();
    }

    /// <summary>Shows a character sheet in the preview.</summary>
    /// <param name="sheet">The sheet.</param>
    public void Preview(Texture2D sheet) => preview.Texture = sheet;

    private void Close()
    {
        Visible = false;
        Closed?.Invoke();
    }

    private void Change(int step)
    {
        if (Customizer?.Change(step) == true)
        {
            Changed?.Invoke(Customizer.Appearance);
        }

        Refresh();
    }

    private void Use()
    {
        if (Customizer is null)
        {
            return;
        }

        if (Customizer.Accept() == CustomizerResult.Closed)
        {
            Close();
            return;
        }

        Changed?.Invoke(Customizer.Appearance);
        Refresh();
    }

    // Stand, run, then swing, so every choice can be judged in motion.
    private void Animate(double delta)
    {
        if (Animator is null)
        {
            return;
        }

        clock = (clock + delta) % 5;
        PlayerPose pose = clock is >= 4 and < 4.42 ? new PlayerPose(PoseKind.Strike, (float)((clock - 4) / 0.42)) : default;
        Vector2 velocity = clock is >= 2 and < 4 ? new Vector2(140, 0) : Vector2.Zero;
        preview.Frame = Animator.Update(velocity, true, pose, delta);
    }

    private void Refresh()
    {
        if (Customizer is null)
        {
            return;
        }

        IReadOnlyList<CustomizerRow> rows = Customizer.Rows;
        for (int i = 0; i < rows.Count; i++)
        {
            bool selected = rows[i].Field == Customizer.Selected;
            lines[i].Label.Text = rows[i].Label;
            lines[i].Label.Modulate = selected ? gold : ink;
            lines[i].Value.Text = rows[i].Value ?? string.Empty;
            lines[i].Swatch.Visible = rows[i].Swatch is not null;
            lines[i].Swatch.Color = rows[i].Swatch ?? default;
            if (selected)
            {
                highlight.Position = new Vector2(328, firstLine + (i * lineHeight) - 2);
            }
        }
    }

    private void BuildPreview()
    {
        Add(this, new ColorRect { Color = Color.Color8(44, 36, 52), Position = new Vector2(14, 34), Size = new Vector2(292, 292) });
        SubViewportContainer frame = Add(this, new SubViewportContainer { Position = new Vector2(16, 36), Size = new Vector2(288, 288), Stretch = true, StretchShrink = 3, TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        SubViewport view = Add(frame, new SubViewport { Size = new Vector2I(96, 96), CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest, Snap2DTransformsToPixel = true });
        Add(view, new ColorRect { Color = Color.Color8(96, 120, 148), Size = new Vector2(96, 96) });
        Add(view, new ColorRect { Color = Color.Color8(70, 52, 42), Position = new Vector2(0, 80), Size = new Vector2(96, 16) });
        Add(view, new ColorRect { Color = Color.Color8(104, 160, 62), Position = new Vector2(0, 80), Size = new Vector2(96, 2) });
        preview = Add(view, new Sprite2D { Name = "Preview", Position = new Vector2(42, 81), Centered = false, Offset = -PlayerSheet.Feet, Hframes = PlayerSheet.Columns, Vframes = PlayerSheet.Rows });
    }

    private void BuildChoices()
    {
        Add(this, new ColorRect { Color = Color.Color8(44, 36, 52), Position = new Vector2(320, 20), Size = new Vector2(308, 320) });
        Add(this, Text("Customize your adventurer", new Vector2(320, 30), 308, HorizontalAlignment.Center)).Modulate = gold;
        highlight = Add(this, new ColorRect { Color = Color.Color8(80, 64, 92), Size = new Vector2(292, 20), MouseFilter = MouseFilterEnum.Ignore });

        for (int i = 0; i < Enum.GetValues<CustomizerField>().Length; i++)
        {
            CustomizerField field = (CustomizerField)i;
            int y = firstLine + (i * lineHeight);
            bool choice = field is not (CustomizerField.Randomize or CustomizerField.Done);
            Label label = Add(this, Text(string.Empty, new Vector2(336, y), choice ? 92 : 276, choice ? HorizontalAlignment.Left : HorizontalAlignment.Center));
            Label value = Add(this, Text(string.Empty, new Vector2(452, y), 108, HorizontalAlignment.Center));
            ColorRect swatch = Add(this, new ColorRect { Position = new Vector2(570, y + 2), Size = new Vector2(11, 11) });
            Button? back = null;
            Button forward;
            if (choice)
            {
                back = Add(this, Arrow("<", new Vector2(430, y - 1), field, () => Change(-1)));
                forward = Add(this, Arrow(">", new Vector2(590, y - 1), field, () => Change(1)));

                // Only once in the tree do the overrides count toward the smallest size a button may have.
                back.Size = new Vector2(18, 18);
                forward.Size = new Vector2(18, 18);
            }
            else
            {
                // Over the whole line and unpainted, so the selection shows through.
                forward = Add(this, Arrow(string.Empty, new Vector2(400, y - 1), field, Use));
                forward.Size = new Vector2(148, 18);
                foreach (string state in new[] { "normal", "hover", "pressed" })
                {
                    forward.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
                }
            }

            lines.Add((label, value, swatch, back, forward));
        }

        Label hint = Add(this, Text("W/S: line   A/D: change   Enter: select   C/Esc: close", new Vector2(320, 306), 308, HorizontalAlignment.Center));
        hint.AddThemeFontSizeOverride("font_size", 9);
        hint.Modulate = new Color(ink, 0.7f);
    }

    private Button Arrow(string text, Vector2 position, CustomizerField field, Action pressed)
    {
        Button button = new() { Name = $"{field}{(text == "<" ? "Back" : "Forward")}", Text = text, Position = position, FocusMode = FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", 10);

        // The default theme's padding would push the button below its line.
        button.AddThemeStyleboxOverride("normal", Face(Color.Color8(66, 54, 78)));
        button.AddThemeStyleboxOverride("hover", Face(Color.Color8(96, 78, 110)));
        button.AddThemeStyleboxOverride("pressed", Face(Color.Color8(120, 98, 132)));
        button.Pressed += () =>
        {
            Customizer?.Select(field);
            pressed();
        };
        return button;
    }

    private StyleBoxFlat Face(Color color) => new() { BgColor = color };

    private Label Text(string text, Vector2 position, float width, HorizontalAlignment alignment)
    {
        Label label = new() { Text = text, Position = position, Size = new Vector2(width, 16), HorizontalAlignment = alignment };
        label.AddThemeFontSizeOverride("font_size", 10);
        return label;
    }

    private T Add<T>(Node parent, T child)
        where T : Node
    {
        parent.AddChild(child);
        return child;
    }
}
