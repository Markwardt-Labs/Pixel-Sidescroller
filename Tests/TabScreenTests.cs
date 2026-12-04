namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Drives the tabbed screen with scripted input.</summary>
internal sealed class TabScreenTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> pressed = [];
    private TabScreen screen = null!;
    private Satchel satchel = null!;
    private Vitals vitals = null!;
    private Traits trained = null!;
    private TabContent content = null!;
    private int closes;
    private readonly List<Appearance> looks = [];
    private List<Sound> heard = null!;

    /// <summary>Opens a screen with every tab filled.</summary>
    [Setup]
    public async Task Open()
    {
        pressed.Clear();
        closes = 0;
        looks.Clear();
        satchel = new Satchel();
        satchel.Add("healing", 2);
        satchel.Add("mana");
        vitals = new Vitals();
        Buffs buffs = new();
        Workshop workshop = new(satchel, buffs) { Book = await Books.Load() };
        Progression progression = new(satchel);
        Charms charms = new(satchel, progression);
        trained = new Traits(satchel, progression);
        Equipment equipment = new(satchel);
        CharacterSheet sheet = new(vitals, progression, trained, satchel, workshop, charms, buffs, new Mount(), equipment);
        content = new TabContent
        {
            Character = () => sheet.Describe(new Appearance()),
            Look = () => new Appearance(),
            CanDress = true,
            Inventory = new SatchelMenu(workshop, satchel, charms),
            Gear = new GearMenu(equipment),
            Traits = trained,
            Journal = new JournalMenu(new QuestLog(satchel, workshop) { List = SampleQuests.All }, workshop),
            Recipes = new RecipesMenu(workshop, satchel),
            Map = new MapState { Here = Location.Village, Places = [Location.Village, Location.Cave, Location.Wilds], Ways = [(Location.Village, Location.Cave), (Location.Cave, Location.Village), (Location.Village, Location.Wilds)], Stones = [(Location.Village, true), (Location.Cave, false), (Location.Wilds, false)] },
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
            WardrobeKey = Input("wardrobe"),
            Customizer = new Customizer(new Palette()),
            Animator = new PlayerAnimator(),
            InventoryKey = Input("inventory"),
            TraitsKey = Input("traits"),
            JournalKey = Input("journal"),
            MapKey = Input("map"),
        };
        screen.Closed += () => closes++;
        screen.LookChanged += looks.Add;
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

        Press("right");
        screen.Current.ShouldBe(ScreenTab.Wardrobe);
        Page("WardrobePage").Visible.ShouldBeTrue();
        Page("CharacterPage").Visible.ShouldBeFalse();
        Press("right");
        screen.Current.ShouldBe(ScreenTab.Inventory);
        Press("right");
        screen.Current.ShouldBe(ScreenTab.Gear);
        Page("Pane").Visible.ShouldBeTrue();
        Press("right");
        screen.Current.ShouldBe(ScreenTab.Traits);
        Page("TraitsPage").Visible.ShouldBeTrue();
        Page("Pane").Visible.ShouldBeFalse();
        foreach (ScreenTab tab in new[] { ScreenTab.Journal, ScreenTab.Recipes })
        {
            Press("right");
            screen.Current.ShouldBe(tab);
            Page("Pane").Visible.ShouldBeTrue();
            Page("WardrobePage").Visible.ShouldBeFalse();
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
        heard.Count.ShouldBe(9);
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
        foreach ((string key, ScreenTab tab) in new[] { ("inventory", ScreenTab.Inventory), ("traits", ScreenTab.Traits), ("journal", ScreenTab.Journal), ("map", ScreenTab.Map) })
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

    /// <summary>The character tab keeps up with what changes.</summary>
    [Test]
    public void ShowsTheCharacter()
    {
        Find<Meter>("Health").Reading.ShouldBe("100 / 100");
        vitals.Damage(30);
        satchel.Earn(12);
        Step();

        Find<Meter>("Health").Reading.ShouldBe("70 / 100");
        string[] said = [.. Find<VBoxContainer>("Self").FindChildren("*", nameof(Label), true, false).Cast<Label>().Select(label => label.Text)];
        said.ShouldContain("Longsword");
        said.ShouldContain("12");
        said.ShouldContain("None worn");

        Press("interact");
        screen.Visible.ShouldBeTrue();
    }

    /// <summary>The wardrobe lets the tab keys pass until stepped into, where they change the look instead.</summary>
    [Test]
    public void StepsIntoTheWardrobe()
    {
        Press("right");
        Shown("TurnKey", "EnterKey").ShouldBe([true, true]);
        Shown("ChooseKey", "ChangeKey", "SelectKey").ShouldBe([false, false, false]);

        Press("down");
        Shown("TurnKey", "EnterKey").ShouldBe([false, false]);
        Shown("ChooseKey", "ChangeKey", "SelectKey").ShouldBe([true, true, true]);
        Press("right");
        screen.Current.ShouldBe(ScreenTab.Wardrobe);
        looks.ShouldBe([new Appearance { Body = BodyType.Feminine }]);

        Press("up");
        Press("right");
        screen.Current.ShouldBe(ScreenTab.Inventory);
        looks.Count.ShouldBe(1);
        Shown("TurnKey", "ChooseKey", "SelectKey").ShouldBe([true, true, true]);
        Shown("ChangeKey", "EnterKey").ShouldBe([false, false]);
    }

    /// <summary>The using key steps into the wardrobe and then acts on the line, as accept does.</summary>
    [Test]
    public void ChoosesInTheWardrobe()
    {
        screen.Open(content, ScreenTab.Wardrobe);
        Step();
        Press("interact");
        looks.ShouldBeEmpty();

        Press("accept");

        looks.ShouldBe([new Appearance { Body = BodyType.Feminine }]);
        screen.Visible.ShouldBeTrue();
    }

    /// <summary>The wardrobe's key goes straight into its choices, though it is also a key that closes, and then closes.</summary>
    [Test]
    public void TurnsToTheWardrobeByItsKey()
    {
        pressed.Add("back");
        Press("wardrobe");
        screen.Current.ShouldBe(ScreenTab.Wardrobe);
        Find<WardrobePage>("WardrobePage").Inside.ShouldBeTrue();

        Press("wardrobe");

        (screen.Visible, closes).ShouldBe((false, 1));
    }

    /// <summary>Opened by the wardrobe's key the choices are stepped into, and reopened on the tab they are not.</summary>
    [Test]
    public void OpensInsideTheWardrobeOnlyWhenAskedTo()
    {
        screen.Open(content, ScreenTab.Wardrobe, true);
        Find<WardrobePage>("WardrobePage").Inside.ShouldBeTrue();

        screen.Open(content);

        screen.Current.ShouldBe(ScreenTab.Wardrobe);
        Find<WardrobePage>("WardrobePage").Inside.ShouldBeFalse();
    }

    /// <summary>Where the look cannot be changed, the wardrobe says why and offers nothing.</summary>
    [Test]
    public void WithholdsTheWardrobe()
    {
        screen.Open(content with { CanDress = false }, ScreenTab.Wardrobe, true);
        Step();
        Press("down");
        Press("accept");

        Find<Label>("WardrobeHeader").Text.ShouldContain("Dismount");
        Find<Control>("Dressing").Visible.ShouldBeFalse();
        Shown("TurnKey").ShouldBe([true]);
        Shown("EnterKey", "ChooseKey", "SelectKey").ShouldBe([false, false, false]);
        looks.ShouldBeEmpty();
        Press("right");
        screen.Current.ShouldBe(ScreenTab.Inventory);
    }

    /// <summary>A tab with nothing given for it is passed over, and asking for it opens another.</summary>
    [Test]
    public void PassesOverAMissingTab()
    {
        screen.Open(content with { Character = null, Look = null, Traits = null }, ScreenTab.Traits);
        Step();
        screen.Current.ShouldBe(ScreenTab.Inventory);
        Find<Button>("TraitsTab").Disabled.ShouldBeTrue();

        Press("right");
        screen.Current.ShouldBe(ScreenTab.Gear);
        Press("right");
        screen.Current.ShouldBe(ScreenTab.Journal);
        Press("traits");
        screen.Current.ShouldBe(ScreenTab.Journal);
    }

    /// <summary>The traits let the tab keys pass until stepped into, then take them for paths and branches.</summary>
    [Test]
    public void StepsIntoTheTraits()
    {
        satchel.Train(1000);
        screen.Open(content, ScreenTab.Traits);
        Step();
        Shown("TurnKey", "EnterKey").ShouldBe([true, true]);
        Shown("ChooseKey", "ChangeKey", "SelectKey").ShouldBe([false, false, false]);

        Press("down");
        Shown("TurnKey", "EnterKey").ShouldBe([false, false]);
        Shown("ChooseKey", "ChangeKey", "SelectKey").ShouldBe([true, true, true]);
        Find<KeyHint>("ChangeKey").Text.ShouldBe("Path");
        Press("right");
        screen.Current.ShouldBe(ScreenTab.Traits);
        Find<TraitsPage>("TraitsPage").Path.ShouldBe(TraitPath.Mage);

        Press("down");
        Find<KeyHint>("ChangeKey").Text.ShouldBe("Branch");
        Find<KeyHint>("SelectKey").Text.ShouldBe("Train");
        Press("interact");
        trained.Trained(Trait.ArcaneStudy).ShouldBeTrue();
        Find<KeyHint>("SelectKey").Text.ShouldBe("Untrain");
        Press("accept");
        trained.Trained(Trait.ArcaneStudy).ShouldBeFalse();

        Press("down");
        Press("up");
        Press("right");
        screen.Current.ShouldBe(ScreenTab.Journal);
    }

    /// <summary>The traits' key goes straight to the paths, and then closes.</summary>
    [Test]
    public void TurnsToTheTraitsByItsKey()
    {
        Press("traits");
        Find<TraitsPage>("TraitsPage").Focus.ShouldBe(TraitFocus.Paths);

        Press("traits");

        (screen.Visible, closes).ShouldBe((false, 1));
    }

    /// <summary>
    /// The map takes the whole view, marks where the player is, draws each road between areas once and lists a cave
    /// as a zone of the village rather than a place of its own.
    /// </summary>
    [Test]
    public void DrawsTheMap()
    {
        screen.Open(content, ScreenTab.Map);
        Step();

        Find<MapPage>("MapPage").Roads.ShouldBe([(Location.Village, Location.Wilds)]);
        Find<Label>("MapHeader").Text.ShouldBe("You are in the village. 1 of 3 waystones attuned.");
        Find<Label>("MapHint").Text.ShouldBe("Choose a place to travel to");
        Find<Label>("VillageZones").Text.ShouldBe("Cave");
        Find<Label>("VillageStone").Text.ShouldBe("1 of 2 waystones attuned");
        Find<Label>("WildsStone").Text.ShouldBe("Waystone not attuned");
        screen.FindChild("CavePlate", true, false).ShouldBeNull();
        Find<PanelContainer>("VillagePlate").ThemeTypeVariation.ToString().ShouldBe("SlotSelected");
        Find<Label>("Here").Text.ShouldBe("You are here");
        screen.FindChild("FrostfellPlate", true, false).ShouldBeNull();
        Page("Window").Visible.ShouldBeFalse();
        Shown("ChooseKey", "SelectKey").ShouldBe([true, false]);

        Press("left");

        Page("Window").Visible.ShouldBeTrue();
    }

    /// <summary>Up and down pick an area on the map, and choosing it closes the screen and asks to go.</summary>
    [Test]
    public void TravelsFromTheMap()
    {
        List<Location> asked = [];
        screen.TravelAsked += asked.Add;
        screen.Open(content, ScreenTab.Map);
        Step();

        Press("accept");
        (asked.Count, screen.Visible).ShouldBe((0, true));

        Press("down");
        Find<MapPage>("MapPage").Selected.ShouldBe(Location.Wilds);
        Find<PanelContainer>("WildsPlate").ThemeTypeVariation.ToString().ShouldBe("SlotSelected");
        Find<PanelContainer>("VillagePlate").ThemeTypeVariation.ToString().ShouldBe("Slot");
        Shown("SelectKey").ShouldBe([true]);
        Press("up");
        Find<MapPage>("MapPage").Selected.ShouldBe(Location.Village);
        Press("up");
        Press("interact");

        asked.ShouldBe([Location.Wilds]);
        (screen.Visible, closes).ShouldBe((false, 1));

        // Reopened where there is no leaving, nothing is left over from before.
        screen.Open(content with { Map = content.Map! with { Refusal = "Step outside to travel" } }, ScreenTab.Map);
        Shown("SelectKey").ShouldBe([false]);
    }

    /// <summary>
    /// A click on a landmark goes to its area, unless there is no leaving from where the player is or they are there
    /// already.
    /// </summary>
    [Test]
    public void TravelsByAClickWhereItCan()
    {
        List<Location> asked = [];
        screen.TravelAsked += asked.Add;
        screen.Open(content with { Map = content.Map! with { Here = Location.Cottage, Refusal = "Step outside to travel" } }, ScreenTab.Map);
        Step();
        Find<Label>("MapHint").Text.ShouldBe("Step outside to travel");

        Find<Button>("WildsSpot").EmitSignal(BaseButton.SignalName.Pressed);

        Find<MapPage>("MapPage").Selected.ShouldBe(Location.Wilds);
        Shown("SelectKey").ShouldBe([false]);
        (asked.Count, screen.Visible).ShouldBe((0, true));

        screen.Open(content, ScreenTab.Map);
        Step();

        // The village's cave is part of where the player is.
        Find<Button>("CaveSpot").EmitSignal(BaseButton.SignalName.Pressed);
        (Find<MapPage>("MapPage").Selected, asked.Count).ShouldBe((Location.Village, 0));
        Find<Button>("WildsSpot").EmitSignal(BaseButton.SignalName.Pressed);

        asked.ShouldBe([Location.Wilds]);
    }

    private T Find<T>(string name)
        where T : Node
        => (T)screen.FindChild(name, true, false);

    private Control Page(string name) => Find<Control>(name);

    private bool[] Shown(params string[] hints) => [.. hints.Select(hint => Find<KeyHint>(hint).Visible)];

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
