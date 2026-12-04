namespace Markwardt.PixelSidescroller;

/// <summary>
/// The screens about the player, one tab each: character, wardrobe, inventory, gear, traits, journal, recipes, map and
/// bestiary.
/// Apart from the pause menu, which is about the game.
/// </summary>
internal sealed partial class TabScreen : Control
{
    private readonly List<Button> tabs = [];
    private TabContent content = new();
    private MenuPane pane = null!;
    private CharacterPage character = null!;
    private WardrobePage wardrobe = null!;
    private MapPage map = null!;
    private Control window = null!;
    private readonly List<Control> strips = [];
    private TraitsPage traits = null!;
    private KeyHint turn = null!;
    private KeyHint choose = null!;
    private KeyHint change = null!;
    private KeyHint enter = null!;
    private KeyHint select = null!;
    private bool opening;

    /// <summary>Raised when the screen closes, however it closes.</summary>
    public event Action? Closed;

    /// <summary>Raised when the wardrobe changes how the player looks.</summary>
    public event Action<Appearance>? LookChanged;

    /// <summary>Raised, once the screen has closed, when somewhere to travel to is chosen on the map.</summary>
    public event Action<Location>? TravelAsked;

    /// <summary>Gets or sets where sound effects are asked for.</summary>
    [Inject]
    public ISounds? Sounds { get; set; }

    /// <summary>Gets or sets the item icons.</summary>
    [Inject(ItemKeys.Icons)]
    public IAsset<Texture2D>? IconArt { get; set; }

    /// <summary>Gets or sets the frame picker of the character's picture and the wardrobe's preview.</summary>
    [Inject]
    public IPlayerAnimator? Animator { get; set; }

    /// <summary>Gets or sets the wardrobe's choices.</summary>
    [Inject]
    public ICustomizer? Customizer { get; set; }

    /// <summary>Gets or sets the input that highlights the line above.</summary>
    [Inject(ActionKeys.MenuUp)]
    public IInput? Up { get; set; }

    /// <summary>Gets or sets the input that highlights the line below.</summary>
    [Inject(ActionKeys.MenuDown)]
    public IInput? Down { get; set; }

    /// <summary>Gets or sets the input that goes to the tab before.</summary>
    [Inject(ActionKeys.MenuLeft)]
    public IInput? Left { get; set; }

    /// <summary>Gets or sets the input that goes to the tab after.</summary>
    [Inject(ActionKeys.MenuRight)]
    public IInput? Right { get; set; }

    /// <summary>Gets or sets the input that chooses the highlighted line.</summary>
    [Inject(ActionKeys.MenuAccept)]
    public IInput? Accept { get; set; }

    /// <summary>Gets or sets the using input, which also chooses.</summary>
    [Inject(ActionKeys.Interact)]
    public IInput? Interact { get; set; }

    /// <summary>Gets or sets the input that closes the screen.</summary>
    [Inject(ActionKeys.MenuClose)]
    public IInput? Back { get; set; }

    /// <summary>Gets or sets the input that opened the screen, which also closes it.</summary>
    [Inject(ActionKeys.Screens)]
    public IInput? Toggle { get; set; }

    /// <summary>Gets or sets the wardrobe's own key.</summary>
    [Inject(ActionKeys.Customize)]
    public IInput? WardrobeKey { get; set; }

    /// <summary>Gets or sets the inventory's own key.</summary>
    [Inject(ActionKeys.Satchel)]
    public IInput? InventoryKey { get; set; }

    /// <summary>Gets or sets the traits' own key.</summary>
    [Inject(ActionKeys.Traits)]
    public IInput? TraitsKey { get; set; }

    /// <summary>Gets or sets the journal's own key.</summary>
    [Inject(ActionKeys.Journal)]
    public IInput? JournalKey { get; set; }

    /// <summary>Gets or sets the map's own key.</summary>
    [Inject(ActionKeys.Map)]
    public IInput? MapKey { get; set; }

    /// <summary>Gets the tab shown, or last shown.</summary>
    public ScreenTab Current { get; private set; }

    /// <inheritdoc />
    public override async void _Ready()
    {
        BuildWindow();
        Visible = false;
        if (IconArt is not null)
        {
            Texture2D icons = await IconArt.Load();
            pane.Icons = icons;
            character.Icons = icons;
        }
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (!Visible)
        {
            return;
        }

        if (Current == ScreenTab.Character)
        {
            ShowCharacter(delta);
        }
        else if (Current == ScreenTab.Wardrobe)
        {
            wardrobe.Animate(delta);
        }
        else if (Current == ScreenTab.Traits)
        {
            traits.Watch();
        }

        // The press that opened the screen is still "just pressed" during the step it opened in.
        if (opening)
        {
            opening = false;
            return;
        }

        ScreenTab? own = WardrobeKey?.IsJustPressed() == true ? ScreenTab.Wardrobe
            : InventoryKey?.IsJustPressed() == true ? ScreenTab.Inventory
            : TraitsKey?.IsJustPressed() == true ? ScreenTab.Traits
            : JournalKey?.IsJustPressed() == true ? ScreenTab.Journal
            : MapKey?.IsJustPressed() == true ? ScreenTab.Map
            : null;
        // A tab's own key comes first: the wardrobe's is also one of the keys that close.
        if (own is ScreenTab tab && tab != Current && Has(tab))
        {
            Turn(tab);
            StepIn();
        }
        else if (Back?.IsJustPressed() == true || Toggle?.IsJustPressed() == true || own == Current)
        {
            Close();
        }
        else if (Left?.IsJustPressed() == true)
        {
            Sideways(-1);
        }
        else if (Right?.IsJustPressed() == true)
        {
            Sideways(1);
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

    /// <summary>Shows the screen.</summary>
    /// <param name="shown">What there is to show.</param>
    /// <param name="tab">The tab asked for, or null for the one last shown.</param>
    /// <param name="inside">Whether to open the wardrobe or the traits with the keys already stepped into them.</param>
    public void Open(TabContent shown, ScreenTab? tab = null, bool inside = false)
    {
        content = shown;
        character.Picture.Texture = shown.Portrait;
        wardrobe.Customizer = Customizer;
        wardrobe.Sounds = Sounds;
        wardrobe.Animator = Animator;
        wardrobe.Preview(shown.Portrait);
        traits.Traits = shown.Traits;
        traits.Sounds = Sounds;
        for (int i = 0; i < tabs.Count; i++)
        {
            tabs[i].Disabled = !Has((ScreenTab)i);
        }

        ScreenTab wanted = tab ?? Current;
        Visible = true;
        opening = true;
        Show(Has(wanted) ? wanted : Enum.GetValues<ScreenTab>().FirstOrDefault(Has));
        if (inside)
        {
            StepIn();
        }
    }

    /// <summary>Readies the world map ahead of its first showing.</summary>
    /// <param name="chart">What it will show.</param>
    public void Prepare(MapState chart)
        => map.Prepare(chart);

    /// <summary>Shows how the player now looks.</summary>
    /// <param name="sheet">The sheet for the character's picture and the wardrobe's preview.</param>
    public void Wear(Texture2D? sheet)
    {
        character.Picture.Texture = sheet;
        wardrobe.Preview(sheet);
    }

    private bool Has(ScreenTab tab)
        => tab switch
        {
            ScreenTab.Character => content.Character is not null,
            ScreenTab.Wardrobe => content.Look is not null,
            ScreenTab.Traits => content.Traits is not null,
            ScreenTab.Map => content.Map is not null,
            _ => Menu(tab) is not null,
        };

    private IMenu? Menu(ScreenTab tab)
        => tab switch
        {
            ScreenTab.Inventory => content.Inventory,
            ScreenTab.Gear => content.Gear,
            ScreenTab.Journal => content.Journal,
            ScreenTab.Recipes => content.Recipes,
            ScreenTab.Bestiary => content.Bestiary,
            _ => null,
        };

    private void Show(ScreenTab tab)
    {
        Current = tab;
        for (int i = 0; i < tabs.Count; i++)
        {
            tabs[i].ThemeTypeVariation = i == (int)tab ? "RowSelected" : "Button";
        }

        IMenu? menu = Menu(tab);
        pane.Visible = menu is not null;
        character.Visible = tab == ScreenTab.Character && content.Character is not null;
        wardrobe.Visible = tab == ScreenTab.Wardrobe && content.Look is not null;
        map.Visible = tab == ScreenTab.Map && content.Map is not null;

        // The map takes the whole view, leaving only strips for the tabs and the keys.
        window.Visible = !map.Visible;
        foreach (Control strip in strips)
        {
            strip.Visible = map.Visible;
        }

        traits.Visible = tab == ScreenTab.Traits && content.Traits is not null;
        ShowKeys();
        if (menu is not null)
        {
            pane.Present(menu);
        }
        else if (character.Visible)
        {
            ShowCharacter(0);
        }
        else if (wardrobe.Visible)
        {
            wardrobe.Present(content.Look!(), content.CanDress);
            wardrobe.Animate(0);
        }
        else if (map.Visible)
        {
            map.Present(content.Map!);

            // What the keys offer depends on what the map has just picked out.
            ShowKeys();
        }
        else if (traits.Visible)
        {
            // The path shown first is the one for the weapon in hand, which may have been changed since opening.
            traits.Present(content.Look?.Invoke().Weapon.Style ?? PlayStyle.Warrior);
        }
    }

    // The hints say what the keys do now, which in the wardrobe and the traits depends on how far they are stepped into.
    private void ShowKeys()
    {
        bool dressing = wardrobe.Visible && wardrobe.Inside;
        bool training = traits.Visible && traits.Focus != TraitFocus.None;
        bool inside = dressing || training;
        turn.Visible = !inside;
        choose.Visible = pane.Visible || map.Visible || inside;
        change.Visible = inside;
        change.Text = dressing ? "Change" : traits.Focus == TraitFocus.Tree ? "Branch" : "Path";
        enter.Visible = !inside && ((wardrobe.Visible && content.CanDress) || traits.Visible);
        select.Visible = (pane.Visible && pane.Offers) || (map.Visible && map.Offers) || inside;
        select.Text = traits.Visible && traits.Selected is Trait trait ? content.Traits!.Trained(trait) ? "Untrain" : "Train" : map.Visible ? "Travel" : "Select";
    }

    // A tab's own key, and opening on one by its key, leave the keys ready on what it offers.
    private void StepIn()
    {
        if (wardrobe.Visible)
        {
            wardrobe.Enter();
        }
        else if (traits.Visible)
        {
            traits.Enter();
        }
    }

    private void ShowCharacter(double delta)
    {
        if (content.Character is null)
        {
            return;
        }

        character.Present(content.Character());
        if (Animator is not null)
        {
            character.Picture.Frame = Animator.Update(Vector2.Zero, true, default, delta);
        }
    }

    // A tab turned to by hand is heard, which opening on one is not.
    private void Turn(ScreenTab tab)
    {
        if (tab != Current && Has(tab))
        {
            Sounds?.Play(Sound.MenuMove);
            Show(tab);
        }
    }

    private void Sideways(int step)
    {
        if (wardrobe.Visible && wardrobe.Inside)
        {
            wardrobe.Change(step);
        }
        else if (traits.Visible && traits.Focus != TraitFocus.None)
        {
            traits.Change(step);
        }
        else
        {
            Step(step);
        }
    }

    private void Step(int step)
    {
        int count = tabs.Count;
        for (int i = 1; i < count; i++)
        {
            ScreenTab next = (ScreenTab)Mathf.PosMod((int)Current + (step * i), count);
            if (Has(next))
            {
                Turn(next);
                return;
            }
        }
    }

    private void Move(int step)
    {
        if (wardrobe.Visible)
        {
            wardrobe.Move(step);
        }
        else if (traits.Visible)
        {
            traits.Move(step);
        }
        else if (map.Visible)
        {
            if (map.Move(step))
            {
                Sounds?.Play(Sound.MenuMove);
            }
        }
        else if (pane.Visible && pane.Move(step))
        {
            Sounds?.Play(Sound.MenuMove);
        }
    }

    private void Choose()
    {
        if (pane.Visible)
        {
            pane.Choose();
        }
        else if (wardrobe.Visible)
        {
            wardrobe.Use();
        }
        else if (traits.Visible)
        {
            traits.Use();
        }
        else if (map.Visible)
        {
            map.Choose();
        }
    }

    private void Close()
    {
        Visible = false;
        Closed?.Invoke();
    }

    private void OnTravelAsked(Location place)
    {
        Sounds?.Play(Sound.MenuSelect);
        Close();
        TravelAsked?.Invoke(place);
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
        window = this.Add(new PanelContainer { Name = "Window", ThemeTypeVariation = "Frame", Position = new Vector2(40, 20), Size = new Vector2(560, 320) });

        // The map goes under the tabs and the keys, which stand on strips over it.
        map = this.Add(new MapPage { Name = "MapPage" });
        map.TravelAsked += OnTravelAsked;
        map.Stepped += ShowKeys;
        strips.Add(this.Add(new PanelContainer { ThemeTypeVariation = "Frame", Position = new Vector2(40, 20), Size = new Vector2(560, 42), Visible = false }));
        strips.Add(this.Add(new PanelContainer { ThemeTypeVariation = "Frame", Position = new Vector2(40, 318), Size = new Vector2(560, 22), Visible = false }));
        foreach (ScreenTab tab in Enum.GetValues<ScreenTab>())
        {
            Button button = this.Add(new Button { Name = $"{tab}Tab", Text = tab.ToString(), Position = new Vector2(49 + ((int)tab * 58), 27), FocusMode = FocusModeEnum.None });
            button.Size = new Vector2(56, 18);
            button.Pressed += () => Turn(tab);
            tabs.Add(button);
        }

        pane = this.Add(new MenuPane { Name = "Pane" });
        pane.Chose += OnChose;
        pane.Shown += ShowKeys;
        character = this.Add(new CharacterPage { Name = "CharacterPage" });
        wardrobe = this.Add(new WardrobePage { Name = "WardrobePage" });
        wardrobe.Changed += appearance => LookChanged?.Invoke(appearance);
        wardrobe.Stepped += ShowKeys;
        traits = this.Add(new TraitsPage { Name = "TraitsPage" });
        traits.Stepped += ShowKeys;
        IconButton close = this.Add(new IconButton { Name = "Dismiss", Mark = ButtonIcon.Close, Position = new Vector2(573, 28) });
        close.Size = new Vector2(16, 16);
        close.Pressed += Close;
        HBoxContainer keys = this.Add(new HBoxContainer { Name = "Keys", Position = new Vector2(52, 321), Size = new Vector2(536, 12), Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore });
        keys.AddThemeConstantOverride("separation", 12);
        turn = keys.Add(new KeyHint { Name = "TurnKey", Cap = "A/D", Text = "Tab" });
        choose = keys.Add(new KeyHint { Name = "ChooseKey", Cap = "W/S", Text = "Choose" });
        change = keys.Add(new KeyHint { Name = "ChangeKey", Cap = "A/D", Text = "Change" });
        enter = keys.Add(new KeyHint { Name = "EnterKey", Cap = "S", Text = "Choose" });
        select = keys.Add(new KeyHint { Name = "SelectKey", Cap = "E", Text = "Select" });
        keys.AddChild(new KeyHint { Cap = "Tab", Text = "Close" });
    }
}
