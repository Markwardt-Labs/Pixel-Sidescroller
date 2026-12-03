namespace Markwardt.PixelSidescroller;

/// <summary>
/// The heads-up display: health, stamina, mana and the mount at the top left, the styles at the top right, the item
/// at hand at the bottom left and the moves of the style in use along the bottom. A boss's health takes the top middle while it fights.
/// </summary>
internal sealed partial class CombatHud : Control
{
    private readonly List<PanelContainer> styles = [];
    private readonly List<AbilitySlot> slots = [];
    private readonly int slotCount = 7;
    private readonly double tipSeconds = 7;
    private readonly float dangerBelow = 0.25f;
    private readonly int trackedCount = 3;
    private readonly List<(Label Name, Label Progress)> tracked = [];
    private readonly Meter health = new() { Name = "Health", Caption = "HP", Tone = "health" };
    private readonly Meter stamina = new() { Name = "Stamina", Caption = "SP", Tone = "stamina" };
    private readonly Meter mana = new() { Name = "Mana", Caption = "MP", Tone = "mana" };
    private readonly Meter mountHealth = new() { Name = "MountHealth", Caption = "HP", Tone = "mount" };
    private readonly Meter mountWind = new() { Name = "MountWind", Caption = "Run", Tone = "wind" };
    private readonly Meter experience = new() { Name = "Experience", Caption = "XP", Tone = "experience", Trailing = false };
    private readonly Meter bossHealth = new() { Name = "BossHealth", Tone = "health", CustomMinimumSize = new Vector2(164, 9) };
    private VBoxContainer progress = null!;
    private Label rank = null!;
    private KeyHint points = null!;
    private PanelContainer bossPanel = null!;
    private Label bossName = null!;
    private PanelContainer pursePanel = null!;
    private TextureRect purseIcon = null!;
    private Label purse = null!;
    private PanelContainer mountPanel = null!;
    private PanelContainer effectsPanel = null!;
    private PanelContainer tipPanel = null!;
    private PanelContainer questPanel = null!;
    private Label untracked = null!;
    private Label mountName = null!;
    private Label belt = null!;
    private Label beltCount = null!;
    private Label effects = null!;
    private Label tip = null!;
    private KeyHint beltUse = null!;
    private KeyHint beltNext = null!;
    private TextureRect beltIcon = null!;
    private Texture2D? icons;
    private (PlayStyle Style, bool Mounted)? tipFor;
    private double tipLeft;
    private double pulse;
    private TextureRect warning = null!;

    /// <summary>Gets or sets what the bars show.</summary>
    [Inject]
    public IVitals? Vitals { get; set; }

    /// <summary>Gets or sets the item icons.</summary>
    [Inject(ItemKeys.Icons)]
    public IAsset<Texture2D>? IconArt { get; set; }

    /// <summary>Gets or sets the coin's art.</summary>
    [Inject(EffectKeys.Coin)]
    public IAsset<Texture2D>? CoinArt { get; set; }

    /// <summary>Gets the moves now on the ability bar.</summary>
    public IReadOnlyList<AbilitySlot> Abilities => [.. slots.Where(slot => slot.Visible)];

    /// <inheritdoc />
    public override async void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        BuildWarning();
        BuildVitals();
        BuildStyles();
        BuildBelt();
        BuildAbilities();
        BuildBoss();
        if (IconArt is not null)
        {
            icons = await IconArt.Load();
        }

        if (CoinArt is not null)
        {
            purseIcon.Texture = new AtlasTexture { Atlas = await CoinArt.Load(), Region = new Rect2(0, 0, 7, 7) };
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        tipLeft = Math.Max(tipLeft - delta, 0);
        tipPanel.Visible = tipLeft > 0;
        tipPanel.Modulate = new Color(1, 1, 1, (float)Math.Min(tipLeft, 1));
        pulse += delta;
        warning.Modulate = new Color(1, 1, 1, 0.7f + (0.3f * (float)Math.Sin(pulse * 5)));
    }

    /// <summary>Shows the health of the boss being fought, or hides it.</summary>
    /// <param name="name">What the boss is called, or null when none is fighting.</param>
    /// <param name="health">Its health.</param>
    /// <param name="max">The most it can have.</param>
    public void ShowBoss(string? name, float health = 0, float max = 0)
    {
        bossPanel.Visible = name is not null;
        if (name is not null)
        {
            bossName.Text = name;
            bossHealth.Measure(health, max);
        }
    }

    /// <summary>Shows the level reached, how far the next is and whether talent points are waiting.</summary>
    /// <param name="level">The level.</param>
    /// <param name="into">Experience earned towards the next level.</param>
    /// <param name="needed">Experience the next level takes, or 0 at the top level.</param>
    /// <param name="unspent">Talent points not yet spent.</param>
    public void ShowLevel(int level, int into, int needed, int unspent)
    {
        progress.Visible = true;
        rank.Text = needed > 0 ? $"Level {level}" : $"Level {level}, the highest";
        experience.Visible = needed > 0;
        if (needed > 0)
        {
            experience.Measure(into, needed);
        }

        points.Visible = unspent > 0;
        points.Text = unspent == 1 ? "1 talent point" : $"{unspent} talent points";
    }

    /// <summary>Shows the coins carried, once there are any.</summary>
    /// <param name="coins">How many.</param>
    public void ShowPurse(int coins)
    {
        pursePanel.Visible = coins > 0;
        if (purse.Text != $"{coins}")
        {
            purse.Text = $"{coins}";
            pursePanel.ResetSize();
        }
    }

    /// <summary>Lists the quests under way beneath the styles.</summary>
    /// <param name="quests">The quests, in the order to show; only the first few fit.</param>
    public void ShowQuests(IReadOnlyList<QuestLine> quests)
    {
        questPanel.Visible = quests.Count > 0;
        for (int i = 0; i < tracked.Count; i++)
        {
            (Label name, Label progress) = tracked[i];
            name.Visible = i < quests.Count;
            progress.Visible = i < quests.Count;
            if (i < quests.Count)
            {
                name.Text = quests[i].Name;
                progress.Text = quests[i].Progress;
                progress.ThemeTypeVariation = quests[i].Ready ? "Strong" : "Muted";
            }
        }

        untracked.Visible = quests.Count > tracked.Count;
        untracked.Text = $"and {quests.Count - tracked.Count} more in the journal";
        questPanel.ResetSize();
    }

    /// <summary>Shows the item at hand and the potion effects running.</summary>
    /// <param name="item">The item at hand, or null when there is none.</param>
    /// <param name="count">How many of it are carried.</param>
    /// <param name="buffs">The effects now running.</param>
    public void ShowBelt(ItemInfo? item, int count, IBuffs? buffs)
    {
        belt.Text = item?.Name ?? "Nothing to use";
        belt.ThemeTypeVariation = item is null ? "Muted" : "Strong";
        beltCount.Text = item is null ? string.Empty : $"x{count}";
        beltUse.Visible = item is not null;
        beltNext.Visible = item is not null;
        beltIcon.Visible = item is not null && icons is not null;
        if (beltIcon.Visible && beltIcon.GetMeta("icon", -1).AsInt32() != item!.Icon)
        {
            beltIcon.SetMeta("icon", item.Icon);
            beltIcon.Texture = new AtlasTexture { Atlas = icons, Region = new Rect2(item.Icon * 18, 0, 18, 18) };
        }

        effects.Text = buffs is null ? string.Empty : string.Join("    ", Enum.GetValues<Buff>()
            .Where(buff => buffs.Remaining(buff) > 0)
            .Select(buff => $"{buff} {Math.Ceiling(buffs.Remaining(buff))}s"));
        effectsPanel.Visible = effects.Text.Length > 0;
    }

    /// <summary>Updates what is shown.</summary>
    /// <param name="style">The style in use.</param>
    /// <param name="combat">The move set, for its cooldowns.</param>
    /// <param name="mount">The mount, shown while ridden or while it is away.</param>
    public void Refresh(PlayStyle style, IPlayerCombat? combat, IMount? mount = null)
    {
        if (Vitals is not null)
        {
            health.Measure(Vitals.Health, Vitals.Max);
            stamina.Measure(Vitals.Stamina, Vitals.Max);
            mana.Measure(Vitals.Mana, Vitals.Max);
        }

        warning.Visible = Vitals is { Health: > 0 } && Vitals.Health < Vitals.Max * dangerBelow;

        ShowMount(mount);
        for (int i = 0; i < styles.Count; i++)
        {
            styles[i].ThemeTypeVariation = i == (int)style ? "SlotSelected" : "Slot";
            styles[i].Modulate = new Color(1, 1, 1, i == (int)style ? 1 : 0.75f);
        }

        bool mounted = mount?.Mounted == true;
        ShowMoves(mounted ? SaddleMoves(style) : Moves(style), combat);
        if (tipFor != (style, mounted))
        {
            tipFor = (style, mounted);
            tip.Text = Tip(style, mounted);
            tipLeft = tipSeconds;
            tipPanel.ResetSize();
        }
    }

    private void ShowMount(IMount? mount)
    {
        mountName.Text = mount switch
        {
            { Mounted: true } => Called(mount.Kind),
            { Away: > 0 } => $"Your {Called(mount.Kind).ToLowerInvariant()} returns in {Math.Ceiling(mount.Away)}s",
            _ => string.Empty,
        };
        mountPanel.Visible = mountName.Text.Length > 0;
        bool mounted = mount?.Mounted == true;
        if (mountHealth.Visible != mounted)
        {
            mountHealth.Visible = mounted;
            mountWind.Visible = mounted;
            mountPanel.ResetSize();
        }

        if (mounted)
        {
            mountHealth.Measure(mount!.Health, mount.Stats.Health);
            mountWind.Measure(mount.Wind, 100);
        }
    }

    private void ShowMoves(IReadOnlyList<(string Key, string Name, Cooldown? Wait)> moves, IPlayerCombat? combat)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            slots[i].Visible = i < moves.Count;
            if (i >= moves.Count)
            {
                continue;
            }

            slots[i].Assign(moves[i].Key, moves[i].Name);
            slots[i].Cool(moves[i].Wait is Cooldown wait ? combat?.Remaining(wait) ?? 0 : 0);
        }
    }

    private string Called(MountKind kind)
        => kind switch
        {
            MountKind.Horse => "Horse",
            MountKind.Wolf => "Dire wolf",
            _ => "War boar",
        };

    private IReadOnlyList<(string Key, string Name, Cooldown? Wait)> Moves(PlayStyle style)
        => style switch
        {
            PlayStyle.Warrior => [("LMB", "Combo", null), ("RMB", "Block", null), ("Q", "Heavy", null), ("F", "Dodge", Cooldown.Dodge), ("Shift", "Sprint", null)],
            PlayStyle.Mage => [("LMB", "Firebolt", null), ("RMB", "Frost", Cooldown.FrostNova), ("Q", "Lightning", Cooldown.Lightning), ("V", "Heal", Cooldown.Heal), ("F", "Dodge", Cooldown.Dodge), ("Shift", "Sprint", null)],
            PlayStyle.Ranger => [("LMB", "Shoot", null), ("RMB", "Fan shot", null), ("Q", "Volley", Cooldown.Volley), ("F", "Dodge", Cooldown.Dodge), ("Shift", "Sprint", null)],
            _ => [("LMB", "Stab", null), ("RMB", "Stone", null), ("Q", "Execute", null), ("V", "Smoke", Cooldown.Smoke), ("S", "Sneak", null), ("F", "Dodge", Cooldown.Dodge), ("Shift", "Sprint", null)],
        };

    private IReadOnlyList<(string Key, string Name, Cooldown? Wait)> SaddleMoves(PlayStyle style)
    {
        IReadOnlyList<(string Key, string Name, Cooldown? Wait)> own = style switch
        {
            PlayStyle.Warrior => [("LMB", "Combo", null), ("RMB", "Block", null), ("Q", "Heavy", null)],
            PlayStyle.Mage => [("LMB", "Firebolt", null), ("RMB", "Frost", Cooldown.FrostNova), ("Q", "Lightning", Cooldown.Lightning), ("V", "Heal", Cooldown.Heal)],
            PlayStyle.Ranger => [("LMB", "Shoot", null), ("RMB", "Fan shot", null), ("Q", "Volley", Cooldown.Volley)],
            _ => [("LMB", "Slash", null), ("RMB", "Stone", null), ("V", "Smoke", Cooldown.Smoke)],
        };
        return [.. own, ("F", "Mount", null), ("Shift", "Gallop", null), ("R", "Dismount", null)];
    }

    private string Tip(PlayStyle style, bool mounted)
        => (style, mounted) switch
        {
            (PlayStyle.Warrior, true) => "Gallop into a foe to charge it",
            (_, true) => "F uses your mount's own attack",
            (PlayStyle.Warrior, _) => "Block late to parry. Attack while sprinting to lunge",
            (PlayStyle.Mage, _) => "Spells spend mana, which returns slowly",
            (PlayStyle.Ranger, _) => "Hold left click to draw, aim with W / S, then release",
            _ => "Sneak and hide in bushes, then execute from behind",
        };

    // Red closing in from the edges, behind everything else on the display.
    private void BuildWarning()
    {
        Color blood = GetThemeColor("health", "Palette");
        Gradient fade = new() { Offsets = [0.55f, 1], Colors = [new Color(blood, 0), new Color(blood, 0.6f)] };
        warning = this.Add(new TextureRect
        {
            Name = "Warning",
            Texture = new GradientTexture2D { Gradient = fade, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1.1f, 0.5f), Width = 160, Height = 90 },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            TextureFilter = TextureFilterEnum.Linear,
            Size = new Vector2(640, 360),
            MouseFilter = MouseFilterEnum.Ignore,
            Visible = false,
        });
    }

    private void BuildVitals()
    {
        VBoxContainer column = this.Add(new VBoxContainer { Name = "Column", Position = new Vector2(8, 8), MouseFilter = MouseFilterEnum.Ignore });
        column.AddThemeConstantOverride("separation", 3);
        VBoxContainer bars = Stack(column.Add(Glass()));
        bars.AddChild(health);
        bars.AddChild(stamina);
        bars.AddChild(mana);

        progress = bars.Add(new VBoxContainer { Name = "Progress", MouseFilter = MouseFilterEnum.Ignore, Visible = false });
        progress.AddThemeConstantOverride("separation", 2);
        HBoxContainer standing = progress.Add(new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        standing.AddThemeConstantOverride("separation", 6);
        rank = standing.Add(new Label { Name = "Level", ThemeTypeVariation = "Strong" });
        rank.AddThemeColorOverride("font_color", rank.GetThemeColor("gold", "Palette"));
        points = standing.Add(new KeyHint { Name = "Points", Cap = "T", Visible = false });
        progress.AddChild(experience);

        mountPanel = column.Add(Glass());
        mountPanel.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        VBoxContainer saddle = Stack(mountPanel);
        mountName = saddle.Add(new Label { Name = "Mount", ThemeTypeVariation = "Strong" });
        saddle.AddChild(mountHealth);
        saddle.AddChild(mountWind);
        mountPanel.Visible = false;

        pursePanel = column.Add(new PanelContainer { Name = "Purse", ThemeTypeVariation = "Pill", SizeFlagsHorizontal = SizeFlags.ShrinkBegin, MouseFilter = MouseFilterEnum.Ignore, Visible = false });
        HBoxContainer money = pursePanel.Add(new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        money.AddThemeConstantOverride("separation", 3);
        purseIcon = money.Add(new TextureRect { StretchMode = TextureRect.StretchModeEnum.KeepCentered, TextureFilter = TextureFilterEnum.Nearest, CustomMinimumSize = new Vector2(7, 7), MouseFilter = MouseFilterEnum.Ignore });
        purse = money.Add(new Label { Name = "Coins", ThemeTypeVariation = "Strong" });
        purse.AddThemeColorOverride("font_color", purse.GetThemeColor("gold", "Palette"));

        effectsPanel = column.Add(new PanelContainer { ThemeTypeVariation = "Pill", SizeFlagsHorizontal = SizeFlags.ShrinkBegin, MouseFilter = MouseFilterEnum.Ignore, Visible = false });
        effects = effectsPanel.Add(new Label { Name = "Effects", ThemeTypeVariation = "Strong" });
        effects.AddThemeColorOverride("font_color", effects.GetThemeColor("gold", "Palette"));
    }

    private void BuildStyles()
    {
        VBoxContainer column = this.Add(new VBoxContainer { AnchorLeft = 1, AnchorRight = 1, OffsetLeft = -8, OffsetRight = -8, OffsetTop = 8, GrowHorizontal = GrowDirection.Begin, MouseFilter = MouseFilterEnum.Ignore });
        column.AddThemeConstantOverride("separation", 3);
        HBoxContainer row = column.Add(new HBoxContainer { Name = "Styles", SizeFlagsHorizontal = SizeFlags.ShrinkEnd, MouseFilter = MouseFilterEnum.Ignore });
        row.AddThemeConstantOverride("separation", 2);
        foreach (PlayStyle style in Enum.GetValues<PlayStyle>())
        {
            PanelContainer tab = row.Add(new PanelContainer { ThemeTypeVariation = "Slot", CustomMinimumSize = new Vector2(52, 16), MouseFilter = MouseFilterEnum.Ignore });
            tab.AddChild(new KeyHint { Cap = $"{(int)style + 1}", Text = style.ToString(), TextStyle = "Strong", Alignment = BoxContainer.AlignmentMode.Center });
            styles.Add(tab);
        }

        tipPanel = column.Add(new PanelContainer { ThemeTypeVariation = "Pill", SizeFlagsHorizontal = SizeFlags.ShrinkEnd, MouseFilter = MouseFilterEnum.Ignore, Visible = false });
        tip = tipPanel.Add(new Label { Name = "Tip", ThemeTypeVariation = "Muted" });

        questPanel = column.Add(new PanelContainer { Name = "Quests", ThemeTypeVariation = "Glass", SizeFlagsHorizontal = SizeFlags.ShrinkEnd, MouseFilter = MouseFilterEnum.Ignore, Visible = false });
        VBoxContainer list = Stack(questPanel);
        for (int i = 0; i < trackedCount; i++)
        {
            Label name = list.Add(new Label { Name = $"Quest{i}", ThemeTypeVariation = "Strong", HorizontalAlignment = HorizontalAlignment.Right });
            name.AddThemeColorOverride("font_color", name.GetThemeColor("gold", "Palette"));
            tracked.Add((name, list.Add(new Label { Name = $"Progress{i}", HorizontalAlignment = HorizontalAlignment.Right })));
        }

        untracked = list.Add(new Label { Name = "Untracked", ThemeTypeVariation = "Small", HorizontalAlignment = HorizontalAlignment.Right });
    }

    private void BuildBelt()
    {
        PanelContainer slot = this.Add(new PanelContainer { ThemeTypeVariation = "Slot", Position = new Vector2(8, 326), Size = new Vector2(28, 28), MouseFilter = MouseFilterEnum.Ignore });
        beltIcon = this.Add(new TextureRect { Position = new Vector2(13, 331), TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore, Visible = false });
        beltCount = this.Add(new Label { Name = "BeltCount", ThemeTypeVariation = "Figure", HorizontalAlignment = HorizontalAlignment.Right, Position = new Vector2(slot.Position.X, 345), Size = new Vector2(27, 10) });
        belt = this.Add(new Label { Name = "Belt", ThemeTypeVariation = "Strong", Position = new Vector2(40, 328), Size = new Vector2(100, 12) });
        belt.AddThemeColorOverride("font_outline_color", belt.GetThemeColor("outline", "Palette"));
        belt.AddThemeConstantOverride("outline_size", 2);
        HBoxContainer keys = this.Add(new HBoxContainer { Position = new Vector2(40, 342), MouseFilter = MouseFilterEnum.Ignore });
        keys.AddThemeConstantOverride("separation", 6);
        beltUse = keys.Add(new KeyHint { Cap = "X", Text = "Use" });
        beltNext = keys.Add(new KeyHint { Cap = "Z", Text = "Next" });
    }

    private void BuildAbilities()
    {
        HBoxContainer bar = this.Add(new HBoxContainer { Name = "Abilities", Position = new Vector2(0, 326), Size = new Vector2(640, 28), Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore });
        bar.AddThemeConstantOverride("separation", 2);
        for (int i = 0; i < slotCount; i++)
        {
            slots.Add(bar.Add(new AbilitySlot { Name = $"Slot{i}", Visible = false }));
        }
    }

    private void BuildBoss()
    {
        bossPanel = this.Add(new PanelContainer { Name = "Boss", ThemeTypeVariation = "Glass", Position = new Vector2(232, 8), Size = new Vector2(176, 28), MouseFilter = MouseFilterEnum.Ignore, Visible = false });
        VBoxContainer stack = Stack(bossPanel);
        bossName = stack.Add(new Label { Name = "BossName", ThemeTypeVariation = "Strong", HorizontalAlignment = HorizontalAlignment.Center });
        bossName.AddThemeColorOverride("font_color", bossName.GetThemeColor("gold", "Palette"));
        stack.AddChild(bossHealth);
    }

    private PanelContainer Glass() => new() { ThemeTypeVariation = "Glass", MouseFilter = MouseFilterEnum.Ignore };

    private VBoxContainer Stack(PanelContainer panel)
    {
        VBoxContainer stack = panel.Add(new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        stack.AddThemeConstantOverride("separation", 2);
        return stack;
    }
}
