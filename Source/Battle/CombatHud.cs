namespace Markwardt.PixelSidescroller;

/// <summary>The health, stamina and mana bars, the style in use and its controls.</summary>
internal sealed partial class CombatHud : Control
{
    private readonly List<Label> styles = [];
    private readonly Color ink = Color.Color8(232, 224, 208);
    private readonly Color gold = Color.Color8(255, 214, 110);
    private Label hint = null!;
    private Label waiting = null!;
    private Label mountName = null!;
    private Label belt = null!;
    private Label effects = null!;
    private TextureRect beltIcon = null!;
    private Texture2D? icons;
    private IMount? shown;

    /// <summary>Gets or sets what the bars show.</summary>
    [Inject]
    public IVitals? Vitals { get; set; }

    /// <summary>Gets or sets the item icons.</summary>
    [Inject(ItemKeys.Icons)]
    public IAsset<Texture2D>? IconArt { get; set; }

    /// <inheritdoc />
    public override async void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        float x = 344;
        foreach (PlayStyle style in Enum.GetValues<PlayStyle>())
        {
            Label label = Text($"{(int)style + 1} {style}", new Vector2(x, 6), 70);
            styles.Add(label);
            x += 72;
        }

        mountName = Text(string.Empty, new Vector2(115, 31), 260);
        mountName.Name = "Mount";
        waiting = Text(string.Empty, new Vector2(8, 50), 400);
        belt = Text(string.Empty, new Vector2(362, 22), 274);
        belt.Name = "Belt";
        beltIcon = new TextureRect { Position = new Vector2(342, 19), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(beltIcon);
        effects = Text(string.Empty, new Vector2(344, 40), 292);
        effects.Name = "Effects";
        hint = Text(string.Empty, new Vector2(0, 334), 640);
        hint.Name = "Hint";
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        if (IconArt is not null)
        {
            icons = await IconArt.Load();
        }
    }

    /// <summary>Shows the item at hand and the potion effects running.</summary>
    /// <param name="item">The item at hand, or null when there is none.</param>
    /// <param name="count">How many of it are carried.</param>
    /// <param name="buffs">The effects now running.</param>
    public void ShowBelt(ItemInfo? item, int count, IBuffs? buffs)
    {
        belt.Text = item is null ? "Q: nothing to use" : $"Q: {item.Name} x{count}    Z: next";
        belt.Modulate = item is null ? new Color(ink, 0.55f) : ink;
        beltIcon.Visible = item is not null && icons is not null;
        if (beltIcon.Visible && beltIcon.GetMeta("icon", -1).AsInt32() != item!.Icon)
        {
            beltIcon.SetMeta("icon", item.Icon);
            beltIcon.Texture = new AtlasTexture { Atlas = icons, Region = new Rect2(item.Icon * 18, 0, 18, 18) };
        }

        effects.Text = buffs is null ? string.Empty : string.Join("    ", Enum.GetValues<Buff>()
            .Where(buff => buffs.Remaining(buff) > 0)
            .Select(buff => $"{buff} {Math.Ceiling(buffs.Remaining(buff))}s"));
        effects.Modulate = gold;
    }

    /// <summary>Updates what is shown.</summary>
    /// <param name="style">The style in use.</param>
    /// <param name="combat">The move set, for its cooldowns.</param>
    /// <param name="mount">The mount, shown while ridden or while it is away.</param>
    public void Refresh(PlayStyle style, IPlayerCombat? combat, IMount? mount = null)
    {
        shown = mount;
        mountName.Text = mount switch
        {
            { Mounted: true } => Called(mount.Kind),
            { Away: > 0 } => $"Your {Called(mount.Kind).ToLowerInvariant()} returns in {Math.Ceiling(mount.Away)}s",
            _ => string.Empty,
        };
        for (int i = 0; i < styles.Count; i++)
        {
            styles[i].Modulate = i == (int)style ? gold : new Color(ink, 0.6f);
        }

        hint.Text = mount?.Mounted == true ? SaddleHint(style) : Hint(style);
        waiting.Text = combat is null ? string.Empty : string.Join("   ", Skills(style)
            .Where(skill => combat.Remaining(skill.Skill) > 0)
            .Select(skill => $"{skill.Name} {Math.Ceiling(combat.Remaining(skill.Skill))}s"));
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (Vitals is null)
        {
            return;
        }

        Bar(8, Vitals.Health / Vitals.Max, new Color(0.84f, 0.24f, 0.24f));
        Bar(16, Vitals.Stamina / Vitals.Max, new Color(0.9f, 0.74f, 0.26f));
        Bar(24, Vitals.Mana / Vitals.Max, new Color(0.3f, 0.52f, 0.92f));
        if (shown is { Mounted: true } mount)
        {
            Bar(34, mount.Health / mount.Stats.Health, new Color(0.62f, 0.4f, 0.24f));
            Bar(42, mount.Wind / 100, new Color(0.55f, 0.85f, 0.8f));
        }
    }

    private string Called(MountKind kind)
        => kind switch
        {
            MountKind.Horse => "Horse",
            MountKind.Wolf => "Dire wolf",
            _ => "War boar",
        };

    private string SaddleHint(PlayStyle style)
    {
        string moves = style switch
        {
            PlayStyle.Warrior => "J: saddle combo (gallop to charge)   K: block   L: heavy strike",
            PlayStyle.Mage => "J: firebolt   K: frost nova   L: lightning   I: heal",
            PlayStyle.Ranger => "Hold J: draw, release   K: fan shot   L: volley",
            _ => "J: slash   K: throw stone   I: smoke",
        };
        return $"{moves}   F: mount attack   Shift: gallop   R: dismount";
    }

    private string Hint(PlayStyle style)
        => style switch
        {
            PlayStyle.Warrior => "J: combo   K: block / parry   L: heavy strike   Shift: sprint (J while sprinting: lunge)",
            PlayStyle.Mage => "J: firebolt   K: frost nova   L: lightning   I: heal   Shift: sprint",
            PlayStyle.Ranger => "Hold J: draw, W / S aim, release   K: fan shot   L: volley   Shift: sprint",
            _ => "S: sneak, hide in bushes   J: stab   K: throw stone   L: execute   I: smoke   Shift: sprint",
        };

    private IEnumerable<(Cooldown Skill, string Name)> Skills(PlayStyle style)
        => style switch
        {
            PlayStyle.Mage => [(Cooldown.FrostNova, "Frost nova"), (Cooldown.Lightning, "Lightning"), (Cooldown.Heal, "Heal")],
            PlayStyle.Ranger => [(Cooldown.Volley, "Volley")],
            PlayStyle.Rogue => [(Cooldown.Smoke, "Smoke")],
            _ => [],
        };

    private void Bar(float y, float share, Color color)
    {
        DrawRect(new Rect2(7, y - 1, 104, 7), new Color(0.09f, 0.07f, 0.09f, 0.9f));
        DrawRect(new Rect2(8, y, 102, 5), new Color(0.25f, 0.22f, 0.28f, 0.9f));
        DrawRect(new Rect2(8, y, Mathf.Ceil(102 * Math.Clamp(share, 0, 1)), 5), color);
        DrawRect(new Rect2(8, y, Mathf.Ceil(102 * Math.Clamp(share, 0, 1)), 1), color.Lightened(0.4f));
    }

    private Label Text(string text, Vector2 position, float width)
    {
        Label label = new() { Text = text, Position = position, Size = new Vector2(width, 14), MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 10);
        label.AddThemeColorOverride("font_outline_color", new Color(0.09f, 0.07f, 0.09f));
        label.AddThemeConstantOverride("outline_size", 4);
        AddChild(label);
        return label;
    }
}
