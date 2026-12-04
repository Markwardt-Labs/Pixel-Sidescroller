namespace Markwardt.PixelSidescroller;

/// <summary>
/// The wardrobe tab: an animated preview of the character beside the choices. The choices are stepped into from the
/// tab bar, so that the keys that turn tabs can change a choice while inside them and still pass by otherwise.
/// </summary>
internal sealed partial class WardrobePage : Control
{
    private readonly List<(PanelContainer? Highlight, Label? Name, Label? Value, Label? Place, List<Button> Swatches, Button? Back, Button Forward)> lines = [];
    private readonly int lineHeight = 24;
    private readonly int firstLine = 68;
    private readonly float middle = 492;
    private Label header = null!;
    private Control dressing = null!;
    private Sprite2D preview = null!;
    private double clock;
    private bool canDress;

    /// <summary>Raised when the appearance being chosen changes.</summary>
    public event Action<Appearance>? Changed;

    /// <summary>Raised when the choices are stepped into or out of.</summary>
    public event Action? Stepped;

    /// <summary>Gets or sets the choices.</summary>
    public ICustomizer? Customizer { get; set; }

    /// <summary>Gets or sets where sound effects are asked for.</summary>
    public ISounds? Sounds { get; set; }

    /// <summary>Gets or sets the preview's frame picker.</summary>
    public IPlayerAnimator? Animator { get; set; }

    /// <summary>Gets whether the choices have been stepped into, with a line selected.</summary>
    public bool Inside { get; private set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        header = this.Add(new Label { Name = "WardrobeHeader", ThemeTypeVariation = "Muted", Position = new Vector2(56, 49), MouseFilter = MouseFilterEnum.Ignore });
        header.Size = new Vector2(528, 12);
        this.Add(new ColorRect { Color = new Color(GetThemeColor("brass", "Palette"), 0.7f), Position = new Vector2(52, 63), Size = new Vector2(536, 0.67f), MouseFilter = MouseFilterEnum.Ignore });
        dressing = this.Add(new Control { Name = "Dressing", MouseFilter = MouseFilterEnum.Ignore });
        BuildPreview();
        BuildChoices();
    }

    /// <summary>Shows the wardrobe, not yet stepped into.</summary>
    /// <param name="appearance">The appearance now worn.</param>
    /// <param name="allowed">Whether it can be changed here and now.</param>
    public void Present(Appearance appearance, bool allowed)
    {
        Customizer?.Open(appearance);
        canDress = allowed;
        dressing.Visible = allowed;
        header.Text = allowed ? "Your looks. Weapons, outfits and hats are equipped under Gear." : "Dismount to change your look.";
        Inside = false;
        clock = 0;
        Refresh();
        Stepped?.Invoke();
    }

    /// <summary>Steps into the choices, at the first line.</summary>
    /// <returns>Whether there were choices to step into from outside them.</returns>
    public bool Enter()
    {
        if (!canDress || Inside)
        {
            return false;
        }

        Customizer?.Select(CustomizerField.Body);
        StepIn();
        Refresh();
        return true;
    }

    /// <summary>Moves the selection, stepping in from above and back out past the first line.</summary>
    /// <param name="step">Lines to move; negative is up.</param>
    public void Move(int step)
    {
        if (!Inside)
        {
            if (step > 0 && Enter())
            {
                Sounds?.Play(Sound.MenuMove);
            }

            return;
        }

        if (step < 0 && Customizer?.Selected == CustomizerField.Body)
        {
            Inside = false;
            Stepped?.Invoke();
        }
        else
        {
            Customizer?.Move(step);
        }

        Sounds?.Play(Sound.MenuMove);
        Refresh();
    }

    /// <summary>Takes another choice on the selected line, once inside the choices.</summary>
    /// <param name="step">Choices to move; negative goes back.</param>
    public void Change(int step)
    {
        if (!Inside)
        {
            return;
        }

        Sounds?.Play(Sound.MenuSelect);
        if (Customizer?.Change(step) == true)
        {
            Changed?.Invoke(Customizer.Appearance);
        }

        Refresh();
    }

    /// <summary>Acts on the selected line, or steps into the choices.</summary>
    public void Use()
    {
        if (!Inside)
        {
            if (Enter())
            {
                Sounds?.Play(Sound.MenuSelect);
            }

            return;
        }

        if (Customizer is null)
        {
            return;
        }

        Sounds?.Play(Sound.MenuSelect);
        Appearance before = Customizer.Appearance;
        Customizer.Accept();
        if (Customizer.Appearance != before)
        {
            Changed?.Invoke(Customizer.Appearance);
        }

        Refresh();
    }

    /// <summary>Shows a character sheet in the preview.</summary>
    /// <param name="sheet">The sheet.</param>
    public void Preview(Texture2D? sheet) => preview.Texture = sheet;

    /// <summary>Moves the preview on: it stands, runs, then swings, so every choice can be judged in motion.</summary>
    /// <param name="delta">Seconds passed.</param>
    public void Animate(double delta)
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

    private void StepIn()
    {
        if (!Inside)
        {
            Inside = true;
            Stepped?.Invoke();
        }
    }

    // A click on any line's controls steps in at that line.
    private void Click(CustomizerField field)
    {
        Customizer?.Select(field);
        StepIn();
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

    private void Refresh()
    {
        if (Customizer is null)
        {
            return;
        }

        IReadOnlyList<CustomizerRow> rows = Customizer.Rows;
        for (int i = 0; i < rows.Count; i++)
        {
            ShowLine(i, rows[i], Inside && rows[i].Field == Customizer.Selected);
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
        dressing.Add(new PanelContainer { ThemeTypeVariation = "Card", Position = new Vector2(52, 68), Size = new Vector2(248, 248), MouseFilter = MouseFilterEnum.Ignore });

        // Twice the 120 pixel view, a whole multiple, so the character's pixels stay square. The view has room for the
        // widest and tallest swing of any weapon, which reaches further ahead of the feet than behind them.
        SubViewportContainer frame = dressing.Add(new SubViewportContainer { Position = new Vector2(56, 72), Size = new Vector2(240, 240), Stretch = true, StretchShrink = 2, TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        SubViewport view = frame.Add(new SubViewport { Size = new Vector2I(120, 120), CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest, Snap2DTransformsToPixel = true });
        GradientTexture2D dusk = new()
        {
            Width = 1,
            Height = 100,
            FillTo = new Vector2(0, 1),
            Gradient = new Gradient { Offsets = [0, 0.55f, 1], Colors = [Color.Color8(40, 38, 72), Color.Color8(104, 92, 134), Color.Color8(222, 150, 124)] },
        };
        view.Add(new TextureRect { Texture = dusk, Size = new Vector2(120, 100), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize });
        view.Add(new ColorRect { Color = Color.Color8(70, 50, 44), Position = new Vector2(0, 100), Size = new Vector2(120, 20) });
        view.Add(new ColorRect { Color = Color.Color8(96, 148, 62), Position = new Vector2(0, 100), Size = new Vector2(120, 2) });
        view.Add(new ColorRect { Color = new Color(0, 0, 0, 0.35f), Position = new Vector2(46, 101), Size = new Vector2(17, 2) });
        preview = view.Add(new Sprite2D { Name = "Preview", Position = new Vector2(54, 101), Centered = false, Offset = -PlayerSheet.Feet, Hframes = PlayerSheet.Columns, Vframes = PlayerSheet.Rows });
    }

    private void BuildChoices()
    {
        foreach (CustomizerField field in Enum.GetValues<CustomizerField>())
        {
            lines.Add(field == CustomizerField.Randomize ? ActionLine(field) : ChoiceLine(field));
        }
    }

    private (PanelContainer?, Label?, Label?, Label?, List<Button>, Button?, Button) ChoiceLine(CustomizerField field)
    {
        int y = firstLine + ((int)field * lineHeight);
        PanelContainer highlight = dressing.Add(new PanelContainer { ThemeTypeVariation = "SlotSelected", Position = new Vector2(306, y - 1), Size = new Vector2(282, lineHeight - 1), Visible = false, MouseFilter = MouseFilterEnum.Ignore });
        Label name = dressing.Add(new Label { ThemeTypeVariation = "Strong", Position = new Vector2(312, y), Size = new Vector2(80, 11) });
        Label place = dressing.Add(new Label { Name = $"{field}Place", ThemeTypeVariation = "Small", Position = new Vector2(312, y + 11), Size = new Vector2(80, 10) });
        Label value = dressing.Add(new Label { Name = $"{field}Value", Position = new Vector2(418, y), Size = new Vector2(148, lineHeight - 3), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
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
            swatches.Add(Swatch(field, i, y + 5));
        }

        Button back = Arrow($"{field}Back", ButtonIcon.Previous, new Vector2(396, y + 2), field, () => Change(-1));
        Button forward = Arrow($"{field}Forward", ButtonIcon.Next, new Vector2(568, y + 2), field, () => Change(1));
        return (highlight, name, value, place, swatches, back, forward);
    }

    private (PanelContainer?, Label?, Label?, Label?, List<Button>, Button?, Button) ActionLine(CustomizerField field)
    {
        // Under the last of the choice lines, whose number is that of this button's field.
        Button button = dressing.Add(new Button { Name = $"{field}Forward", Position = new Vector2(378, firstLine + ((int)field * lineHeight) + 6), FocusMode = FocusModeEnum.None });
        button.Size = new Vector2(138, 18);
        button.Pressed += () =>
        {
            Click(field);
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
            Click(field);
            Pick(index);
        };
        dressing.Add(button);
        button.Size = new Vector2(10, 11);
        return button;
    }

    private Button Arrow(string name, ButtonIcon mark, Vector2 position, CustomizerField field, Action pressed)
    {
        IconButton button = dressing.Add(new IconButton { Name = name, Mark = mark, Position = position });
        button.Size = new Vector2(18, 18);
        button.Pressed += () =>
        {
            Click(field);
            pressed();
        };
        return button;
    }
}
