namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Drives the tabbed screen with scripted input.</summary>
internal sealed class TabScreenTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> pressed = [];
    private TabScreen screen = null!;
    private Satchel satchel = null!;
    private Vitals vitals = null!;
    private TabContent content = null!;
    private int closes;
    private int wardrobes;
    private List<Sound> heard = null!;

    /// <summary>Opens a screen with every tab filled.</summary>
    [Setup]
    public async Task Open()
    {
        pressed.Clear();
        closes = wardrobes = 0;
        satchel = new Satchel();
        satchel.Add("healing", 2);
        satchel.Add("mana");
        vitals = new Vitals();
        Buffs buffs = new();
        Workshop workshop = new(satchel, buffs) { Book = await Books.Load() };
        Progression progression = new(satchel);
        Charms charms = new(satchel, progression);
        CharacterSheet sheet = new(vitals, progression, satchel, workshop, charms, buffs, new Mount());
        content = new TabContent
        {
            Character = () => sheet.Describe(PlayStyle.Warrior, new Appearance()),
            CanDress = true,
            Inventory = new SatchelMenu(workshop, satchel, charms),
            Talents = new TalentMenu(progression),
            Journal = new JournalMenu(new QuestLog(satchel, workshop) { List = SampleQuests.All }, workshop),
            Recipes = new RecipesMenu(workshop, satchel),
            Map = new MapState { Here = Location.Village, Places = [Location.Village, Location.Cave], Ways = [(Location.Village, Location.Cave), (Location.Cave, Location.Village)], Stones = [(Location.Village, true), (Location.Cave, false)] },
        };
        screen = new TabScreen
        {
            Up = Input("up"),
            Down = Input("down"),
            Left = Input("left"),
            Right = Input("right"),
            Accept = Input("accept"),
            Interact = Input("interact"),
            Back = Input("back"),
            Toggle = Input("toggle"),
            InventoryKey = Input("inventory"),
            TalentsKey = Input("talents"),
            JournalKey = Input("journal"),
            MapKey = Input("map"),
        };
        screen.Closed += () => closes++;
        screen.WardrobeChosen += () => wardrobes++;
        Sounds sounds = new();
        heard = [];
        sounds.Played += heard.Add;
        screen.Sounds = sounds;
        TestScene.AddChild(screen);
        screen.Open(content);
        Step();
    }

    /// <summary>Removes the screen.</summary>
    [Cleanup]
    public void Remove() => screen.Free();

    /// <summary>Left and right go round the tabs, each showing its own page.</summary>
    [Test]
    public void GoesRoundTheTabs()
    {
        screen.Current.ShouldBe(ScreenTab.Character);
        Page("CharacterPage").Visible.ShouldBeTrue();

        foreach (ScreenTab tab in new[] { ScreenTab.Inventory, ScreenTab.Talents, ScreenTab.Journal, ScreenTab.Recipes })
        {
            Press("right");
            screen.Current.ShouldBe(tab);
            Page("Pane").Visible.ShouldBeTrue();
            Page("CharacterPage").Visible.ShouldBeFalse();
            Find<Button>($"{tab}Tab").ThemeTypeVariation.ToString().ShouldBe("RowSelected");
        }

        Press("right");
        Page("MapPage").Visible.ShouldBeTrue();
        Page("Pane").Visible.ShouldBeFalse();
        Press("right");
        screen.Current.ShouldBe(ScreenTab.Character);
        Press("left");
        screen.Current.ShouldBe(ScreenTab.Map);
        heard.ShouldAllBe(sound => sound == Sound.MenuMove);
        heard.Count.ShouldBe(7);
    }

    /// <summary>Either key that opens it closes it, so does the corner, and it comes back to the tab last shown.</summary>
    [Test]
    public void ClosesAndRemembersTheTab()
    {
        Find<Button>("JournalTab").EmitSignal(BaseButton.SignalName.Pressed);
        Press("toggle");
        screen.Visible.ShouldBeFalse();

        screen.Open(content);
        Step();
        screen.Current.ShouldBe(ScreenTab.Journal);
        Press("back");
        screen.Open(content);
        Step();
        Find<Button>("Dismiss").EmitSignal(BaseButton.SignalName.Pressed);

        (screen.Visible, closes).ShouldBe((false, 3));
    }

    /// <summary>A tab's own key goes to it, and from it closes.</summary>
    [Test]
    public void TurnsToATabByItsKey()
    {
        foreach ((string key, ScreenTab tab) in new[] { ("inventory", ScreenTab.Inventory), ("talents", ScreenTab.Talents), ("journal", ScreenTab.Journal), ("map", ScreenTab.Map) })
        {
            Press(key);
            screen.Current.ShouldBe(tab);
            screen.Visible.ShouldBeTrue();
        }

        Press("map");
        screen.Visible.ShouldBeFalse();
    }

    /// <summary>The press that opened the screen does nothing in it.</summary>
    [Test]
    public void IgnoresInputInTheStepItOpens()
    {
        screen.Open(content);
        Press("toggle");

        screen.Visible.ShouldBeTrue();
    }

    /// <summary>Lines of a list tab are chosen by key and mouse, and the screen stays open.</summary>
    [Test]
    public void ChoosesFromAList()
    {
        screen.Open(content, ScreenTab.Inventory);
        Step();
        Press("down");
        Press("accept");

        satchel.Selected.ShouldBe("mana");
        Find<Label>("Status").Text.ShouldContain("Mana draught is at hand");
        Find<Button>("Line0").EmitSignal(BaseButton.SignalName.Pressed);
        satchel.Selected.ShouldBe("healing");
        screen.Visible.ShouldBeTrue();
    }

    /// <summary>A list with nothing in it says so and takes keys without harm.</summary>
    [Test]
    public void SaysWhenThereIsNothing()
    {
        screen.Open(content, ScreenTab.Journal);
        Step();
        Press("down");
        Press("accept");

        Find<Label>("Empty").Visible.ShouldBeTrue();
        Find<Button>("Act").IsVisibleInTree().ShouldBeFalse();
        screen.Visible.ShouldBeTrue();
    }

    /// <summary>The character tab keeps up with what changes, and leads to the wardrobe.</summary>
    [Test]
    public void ShowsTheCharacter()
    {
        Find<Meter>("Health").Reading.ShouldBe("100 / 100");
        vitals.Damage(30);
        satchel.Earn(12);
        Step();

        Find<Meter>("Health").Reading.ShouldBe("70 / 100");
        string[] said = [.. Find<VBoxContainer>("Self").FindChildren("*", nameof(Label), true, false).Cast<Label>().Select(label => label.Text)];
        said.ShouldContain("Sword");
        said.ShouldContain("12");
        said.ShouldContain("None worn");

        Press("interact");
        (screen.Visible, wardrobes, closes).ShouldBe((false, 1, 1));
    }

    /// <summary>Where the look cannot be changed, the wardrobe is not offered.</summary>
    [Test]
    public void WithholdsTheWardrobe()
    {
        screen.Open(content with { CanDress = false });
        Step();
        Press("accept");

        Find<Button>("Wardrobe").Disabled.ShouldBeTrue();
        Find<Label>("DressNote").Text.ShouldContain("Dismount");
        (screen.Visible, wardrobes).ShouldBe((true, 0));
    }

    /// <summary>A tab with nothing given for it is passed over, and asking for it opens another.</summary>
    [Test]
    public void PassesOverAMissingTab()
    {
        screen.Open(content with { Character = null, Talents = null }, ScreenTab.Talents);
        Step();
        screen.Current.ShouldBe(ScreenTab.Inventory);
        Find<Button>("TalentsTab").Disabled.ShouldBeTrue();

        Press("right");
        screen.Current.ShouldBe(ScreenTab.Journal);
        Press("talents");
        screen.Current.ShouldBe(ScreenTab.Journal);
    }

    /// <summary>The map marks where the player is and draws each way once.</summary>
    [Test]
    public void DrawsTheMap()
    {
        screen.Open(content, ScreenTab.Map);
        Step();

        Find<MapPage>("MapPage").Roads.ShouldBe([(Location.Village, Location.Cave)]);
        Find<Label>("MapHeader").Text.ShouldBe("You are in the village. 1 of 2 waystones attuned.");
        Find<Label>("VillageStone").Text.ShouldBe("Waystone attuned");
        Find<Label>("CaveStone").Text.ShouldBe("Waystone not attuned");
        Find<PanelContainer>("VillageBox").ThemeTypeVariation.ToString().ShouldBe("SlotSelected");
        Find<Label>("Here").Text.ShouldBe("You are here");
    }

    private T Find<T>(string name)
        where T : Node
        => (T)screen.FindChild(name, true, false);

    private Control Page(string name) => Find<Control>(name);

    private void Step() => screen._PhysicsProcess(1.0 / 60);

    private void Press(string name)
    {
        pressed.Add(name);
        Step();
        pressed.Remove(name);
    }

    private IInput Input(string name)
    {
        Mock<IInput> input = new Mock<IInput>();
        input.Setup(i => i.IsJustPressed()).Returns(() => pressed.Contains(name));
        return input.Object;
    }
}
