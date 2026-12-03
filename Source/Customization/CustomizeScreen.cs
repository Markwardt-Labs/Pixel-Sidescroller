namespace Markwardt.PixelSidescroller;

/// <summary>The customization screen: an animated preview of the character beside the choices.</summary>
internal sealed partial class CustomizeScreen : Control
{
    private readonly List<(PanelContainer? Highlight, Label? Name, Label? Value, Label? Place, List<Button> Swatches, Button? Back, Button Forward)> lines = [];
    private readonly int lineHeight = 26;
    private readonly int firstLine = 52;
    private readonly float middle = 518;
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

    /// <summary>Gets or sets where sound effects are asked for.</summary>
    [Inject]
    public ISounds? Sounds { get; set; }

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
        this.Add(new ColorRect { Color = new Color(0.03f, 0.02f, 0.05f, 0.66f), Size = new Vector2(640, 360) });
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
            Sounds?.Play(Sound.MenuMove);
            Refresh();
        }
        else if (Down?.IsJustPressed() == true)
        {
            Customizer.Move(1);
            Sounds?.Play(Sound.MenuMove);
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
        Sounds?.Play(Sound.MenuSelect);
        if (Customizer?.Change(step) == true)
        {
            Changed?.Invoke(Customizer.Appearance);
        }

        Refresh();
    }

    private void Pick(int index)
    {
        Sounds?.Play(Sound.MenuSelect);
        if (Customizer?.Pick(index) == true)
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

        Sounds?.Play(Sound.MenuSelect);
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
        double swing = (clock - 4) / SwingBeats.Combo[0].Length;
        PlayerPose pose = swing is >= 0 and < 1 ? new PlayerPose(PoseKind.Strike, (float)swing) : default;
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
            ShowLine(i, rows[i], rows[i].Field == Customizer.Selected);
        }
    }

    private void ShowLine(int index, CustomizerRow row, bool selected)
    {
        (PanelContainer? highlight, Label? name, Label? value, Label? place, List<Button> swatches, _, Button forward) = lines[index];
        if (name is null)
        {
            forward.Text = row.Label;
            forward.ThemeTypeVariation = selected ? "RowSelected" : "Button";
            return;
        }

        highlight!.Visible = selected;
        name.Text = row.Label;
        name.AddThemeColorOverride("font_color", name.GetThemeColor(selected ? "gold" : "ink", "Palette"));
        bool colored = row.Swatches.Count > 0;
        value!.Text = row.Value ?? string.Empty;
        value.Visible = !colored;
        place!.Text = colored ? row.Value ?? string.Empty : $"{row.Index + 1} of {row.Count}";
        float left = middle - (((row.Swatches.Count * 13) - 3) / 2f);
        for (int i = 0; i < swatches.Count; i++)
        {
            swatches[i].Visible = i < row.Swatches.Count;
            if (i < row.Swatches.Count)
            {
                swatches[i].Position = new Vector2(Mathf.Round(left + (i * 13)), swatches[i].Position.Y);
                Paint(swatches[i], row.Swatches[i], i == row.Index);
            }
        }
    }

    private void Paint(Button swatch, Color color, bool chosen)
    {
        StyleBoxFlat face = (StyleBoxFlat)swatch.GetThemeStylebox("normal");
        face.BgColor = color;
        face.BorderColor = chosen ? swatch.GetThemeColor("ink", "Palette") : new Color(0, 0, 0, 0.55f);
        face.SetExpandMarginAll(chosen ? 1 : 0);
        swatch.QueueRedraw();
    }

    private void BuildPreview()
    {
        this.Add(new PanelContainer { ThemeTypeVariation = "Frame", Position = new Vector2(12, 20), Size = new Vector2(300, 320) });
        Label caption = this.Add(new Label { Text = "Your adventurer", ThemeTypeVariation = "Heading", Position = new Vector2(12, 27), Size = new Vector2(300, 14), HorizontalAlignment = HorizontalAlignment.Center });
        caption.MouseFilter = MouseFilterEnum.Ignore;

        // 288 is a whole multiple of the 96 pixel view, so the character's pixels stay square.
        SubViewportContainer frame = this.Add(new SubViewportContainer { Position = new Vector2(18, 45), Size = new Vector2(288, 288), Stretch = true, StretchShrink = 3, TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        SubViewport view = frame.Add(new SubViewport { Size = new Vector2I(96, 96), CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest, Snap2DTransformsToPixel = true });
        GradientTexture2D dusk = new()
        {
            Width = 1,
            Height = 80,
            FillTo = new Vector2(0, 1),
            Gradient = new Gradient { Offsets = [0, 0.55f, 1], Colors = [Color.Color8(40, 38, 72), Color.Color8(104, 92, 134), Color.Color8(222, 150, 124)] },
        };
        view.Add(new TextureRect { Texture = dusk, Size = new Vector2(96, 80), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize });
        view.Add(new ColorRect { Color = Color.Color8(70, 50, 44), Position = new Vector2(0, 80), Size = new Vector2(96, 16) });
        view.Add(new ColorRect { Color = Color.Color8(96, 148, 62), Position = new Vector2(0, 80), Size = new Vector2(96, 2) });
        view.Add(new ColorRect { Color = new Color(0, 0, 0, 0.35f), Position = new Vector2(34, 81), Size = new Vector2(17, 2) });
        preview = view.Add(new Sprite2D { Name = "Preview", Position = new Vector2(42, 81), Centered = false, Offset = -PlayerSheet.Feet, Hframes = PlayerSheet.Columns, Vframes = PlayerSheet.Rows });
    }

    private void BuildChoices()
    {
        this.Add(new PanelContainer { ThemeTypeVariation = "Frame", Position = new Vector2(320, 20), Size = new Vector2(308, 320) });
        this.Add(new Label { Text = "Wardrobe", ThemeTypeVariation = "Title", Position = new Vector2(334, 26), Size = new Vector2(250, 20) });
        IconButton dismiss = this.Add(new IconButton { Name = "Dismiss", Mark = ButtonIcon.Close, Position = new Vector2(602, 28) });
        dismiss.Size = new Vector2(16, 16);
        dismiss.Pressed += Close;

        foreach (CustomizerField field in Enum.GetValues<CustomizerField>())
        {
            lines.Add(field is CustomizerField.Randomize or CustomizerField.Done ? ActionLine(field) : ChoiceLine(field));
        }

        HBoxContainer keys = this.Add(new HBoxContainer { Position = new Vector2(320, 322), Size = new Vector2(308, 12), Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore });
        keys.AddThemeConstantOverride("separation", 9);
        keys.AddChild(new KeyHint { Cap = "W/S", Text = "Line" });
        keys.AddChild(new KeyHint { Cap = "A/D", Text = "Change" });
        keys.AddChild(new KeyHint { Cap = "Enter", Text = "Select" });
        keys.AddChild(new KeyHint { Cap = "Esc", Text = "Close" });
    }

    private (PanelContainer?, Label?, Label?, Label?, List<Button>, Button?, Button) ChoiceLine(CustomizerField field)
    {
        int y = firstLine + ((int)field * lineHeight);
        PanelContainer highlight = this.Add(new PanelContainer { ThemeTypeVariation = "SlotSelected", Position = new Vector2(328, y - 1), Size = new Vector2(292, lineHeight - 1), Visible = false, MouseFilter = MouseFilterEnum.Ignore });
        Label name = this.Add(new Label { ThemeTypeVariation = "Strong", Position = new Vector2(335, y + 1), Size = new Vector2(80, 11) });
        Label place = this.Add(new Label { Name = $"{field}Place", ThemeTypeVariation = "Small", Position = new Vector2(335, y + 12), Size = new Vector2(80, 10) });
        Label value = this.Add(new Label { Name = $"{field}Value", Position = new Vector2(444, y), Size = new Vector2(148, lineHeight - 3), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        List<Button> swatches = [];
        int choices = field switch
        {
            CustomizerField.OutfitColor or CustomizerField.TrimColor => Enum.GetValues<ClothColor>().Length,
            CustomizerField.Skin => Enum.GetValues<SkinTone>().Length,
            CustomizerField.HairColor => Enum.GetValues<HairColor>().Length,
            _ => 0,
        };
        for (int i = 0; i < choices; i++)
        {
            swatches.Add(Swatch(field, i, y + 6));
        }

        Button back = Arrow($"{field}Back", ButtonIcon.Previous, new Vector2(422, y + 3), field, () => Change(-1));
        Button forward = Arrow($"{field}Forward", ButtonIcon.Next, new Vector2(596, y + 3), field, () => Change(1));
        return (highlight, name, value, place, swatches, back, forward);
    }

    private (PanelContainer?, Label?, Label?, Label?, List<Button>, Button?, Button) ActionLine(CustomizerField field)
    {
        float x = field == CustomizerField.Randomize ? 332 : 478;
        // Both buttons sit under the last of the choice lines, whose number is that of the first button's field.
        int top = firstLine + ((int)CustomizerField.Randomize * lineHeight) + 8;
        Button button = this.Add(new Button { Name = $"{field}Forward", Position = new Vector2(x, top), FocusMode = FocusModeEnum.None });
        button.Size = new Vector2(138, 20);
        button.Pressed += () =>
        {
            Customizer?.Select(field);
            Use();
        };
        return (null, null, null, null, [], null, button);
    }

    private Button Swatch(CustomizerField field, int index, int y)
    {
        Button button = new() { Name = $"{field}Swatch{index}", Position = new Vector2(0, y), FocusMode = FocusModeEnum.None };

        // One box of its own for every state, repainted with the color it offers.
        StyleBoxFlat face = new() { AntiAliasingSize = 0.35f };
        face.SetCornerRadiusAll(2);
        face.SetBorderWidthAll(1);
        foreach (string state in new[] { "normal", "hover", "pressed" })
        {
            button.AddThemeStyleboxOverride(state, face);
        }

        button.Pressed += () =>
        {
            Customizer?.Select(field);
            Pick(index);
        };
        this.Add(button);
        button.Size = new Vector2(10, 11);
        return button;
    }

    private Button Arrow(string name, ButtonIcon mark, Vector2 position, CustomizerField field, Action pressed)
    {
        IconButton button = this.Add(new IconButton { Name = name, Mark = mark, Position = position });
        button.Size = new Vector2(18, 18);
        button.Pressed += () =>
        {
            Customizer?.Select(field);
            pressed();
        };
        return button;
    }
}
