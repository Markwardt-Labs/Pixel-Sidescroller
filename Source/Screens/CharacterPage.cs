namespace Markwardt.PixelSidescroller;

/// <summary>The character tab: a picture of the character beside their level, vitals and what they carry.</summary>
internal sealed partial class CharacterPage : Control
{
    private Label header = null!;
    private Sprite2D picture = null!;
    private Button wardrobe = null!;
    private Label note = null!;
    private Meter experience = null!;
    private Label points = null!;
    private Meter health = null!;
    private Meter stamina = null!;
    private Meter mana = null!;
    private VBoxContainer self = null!;
    private VBoxContainer arms = null!;
    private string shownSelf = string.Empty;
    private string shownArms = string.Empty;

    /// <summary>Raised when the wardrobe button is clicked.</summary>
    public event Action? WardrobeAsked;

    /// <summary>Gets or sets the item icons.</summary>
    public Texture2D? Icons { get; set; }

    /// <summary>Gets the frame of the character's sheet to show.</summary>
    public Sprite2D Picture => picture;

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        header = this.Add(new Label { Name = "CharacterHeader", ThemeTypeVariation = "Muted", Position = new Vector2(56, 49), MouseFilter = MouseFilterEnum.Ignore });
        header.Size = new Vector2(528, 12);
        this.Add(new ColorRect { Color = new Color(GetThemeColor("brass", "Palette"), 0.7f), Position = new Vector2(52, 63), Size = new Vector2(536, 0.67f), MouseFilter = MouseFilterEnum.Ignore });
        BuildPicture();
        experience = Bar("Experience", "XP", "experience", 74);
        experience.Trailing = false;
        points = this.Add(new Label { Name = "Points", ThemeTypeVariation = "Small", Position = new Vector2(198, 85), MouseFilter = MouseFilterEnum.Ignore });
        points.Size = new Vector2(180, 10);
        health = Bar("Health", "HP", "health", 98);
        stamina = Bar("Stamina", "SP", "stamina", 109);
        mana = Bar("Mana", "MP", "mana", 120);
        self = Column("Self", new Vector2(198, 136), 184);
        arms = Column("Arms", new Vector2(400, 72), 184);
    }

    /// <summary>Shows the character as described.</summary>
    /// <param name="summary">The description.</param>
    /// <param name="canDress">Whether the wardrobe can be opened from here and now.</param>
    public void Present(CharacterSummary summary, bool canDress)
    {
        header.Text = summary.Title;
        experience.Visible = summary.Needed > 0;
        if (summary.Needed > 0)
        {
            experience.Measure(summary.Into, summary.Needed);
        }

        points.Text = summary.Needed == 0 ? "The highest level" : summary.Points == 0 ? "No talent points to spend"
            : summary.Points == 1 ? "1 talent point to spend" : $"{summary.Points} talent points to spend";
        health.Measure(summary.Health, summary.Max);
        stamina.Measure(summary.Stamina, summary.Max);
        mana.Measure(summary.Mana, summary.Max);
        wardrobe.Disabled = !canDress;
        note.Text = canDress ? string.Empty : "Dismount to change your look";
        Fill(self, summary.Self, ref shownSelf);
        Fill(arms, summary.Arms, ref shownArms);
    }

    // Asked again every step, so the lines are only built afresh when something in them has changed.
    private void Fill(VBoxContainer column, IReadOnlyList<StatGroup> groups, ref string shown)
    {
        string wanted = string.Join('|', groups.Select(group => $"{group.Heading}:{string.Join(',', group.Lines)}")) + (Icons is null ? string.Empty : "+");
        if (wanted == shown)
        {
            return;
        }

        shown = wanted;
        foreach (Node old in column.GetChildren())
        {
            column.RemoveChild(old);
            old.QueueFree();
        }

        foreach (StatGroup group in groups)
        {
            if (column.GetChildCount() > 0)
            {
                column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 5), MouseFilter = MouseFilterEnum.Ignore });
            }

            column.AddChild(new Label { Text = group.Heading, ThemeTypeVariation = "Heading" });
            foreach (StatLine line in group.Lines)
            {
                column.AddChild(Row(line));
            }
        }
    }

    private HBoxContainer Row(StatLine line)
    {
        HBoxContainer row = new() { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 4);
        if (line.Icon is int icon && Icons is not null)
        {
            AtlasTexture art = new() { Atlas = Icons, Region = new Rect2(icon * 18, 0, 18, 18) };
            row.AddChild(new TextureRect { Texture = art, TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        }

        row.AddChild(new Label { Text = line.Label, SizeFlagsHorizontal = SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Center });
        if (line.Value.Length > 0)
        {
            row.AddChild(new Label { Text = line.Value, ThemeTypeVariation = "Strong", VerticalAlignment = VerticalAlignment.Center });
        }

        return row;
    }

    private Meter Bar(string name, string caption, string tone, float y)
    {
        Meter meter = this.Add(new Meter { Name = name, Caption = caption, Tone = tone, Position = new Vector2(198, y), CustomMinimumSize = new Vector2(180, 9) });
        meter.Size = new Vector2(180, 9);
        return meter;
    }

    private VBoxContainer Column(string name, Vector2 position, float width)
    {
        VBoxContainer column = this.Add(new VBoxContainer { Name = name, Position = position, MouseFilter = MouseFilterEnum.Ignore });
        column.Size = new Vector2(width, 0);
        column.AddThemeConstantOverride("separation", 0);
        return column;
    }

    private void BuildPicture()
    {
        this.Add(new PanelContainer { ThemeTypeVariation = "Card", Position = new Vector2(52, 68), Size = new Vector2(136, 228), MouseFilter = MouseFilterEnum.Ignore });

        // Twice the 64 by 80 view, a whole multiple, so the character's pixels stay square.
        SubViewportContainer frame = this.Add(new SubViewportContainer { Position = new Vector2(56, 74), Size = new Vector2(128, 160), Stretch = true, StretchShrink = 2, TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        SubViewport view = frame.Add(new SubViewport { Size = new Vector2I(64, 80), TransparentBg = true, CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest, Snap2DTransformsToPixel = true });
        view.Add(new ColorRect { Color = new Color(0, 0, 0, 0.35f), Position = new Vector2(18, 71), Size = new Vector2(17, 2) });
        picture = view.Add(new Sprite2D { Name = "Picture", Position = new Vector2(26, 71), Centered = false, Offset = -PlayerSheet.Feet, Hframes = PlayerSheet.Columns, Vframes = PlayerSheet.Rows });
        wardrobe = this.Add(new Button { Name = "Wardrobe", Text = "Change look", ThemeTypeVariation = "Primary", Position = new Vector2(60, 256), FocusMode = FocusModeEnum.None });
        wardrobe.Size = new Vector2(120, 18);
        wardrobe.Pressed += () => WardrobeAsked?.Invoke();
        note = this.Add(new Label { Name = "DressNote", ThemeTypeVariation = "Small", Position = new Vector2(52, 278), HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore });
        note.Size = new Vector2(136, 10);
    }
}
