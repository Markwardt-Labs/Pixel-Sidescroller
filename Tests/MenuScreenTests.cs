namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Drives the menu screen with scripted input.</summary>
internal sealed class MenuScreenTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> pressed = [];
    private MenuScreen screen = null!;
    private Satchel satchel = null!;
    private SatchelMenu menu = null!;
    private int closes;

    /// <summary>Opens a satchel with more lines than fit.</summary>
    [Setup]
    public async Task Open()
    {
        pressed.Clear();
        closes = 0;
        satchel = new Satchel();
        Workshop workshop = new(satchel, new Buffs()) { Book = await Books.Load() };
        foreach (string item in workshop.Book.Items.Keys)
        {
            satchel.Add(item);
        }

        menu = new SatchelMenu(workshop, satchel, new Charms(satchel, new Progression(satchel)));
        screen = new MenuScreen { Up = Input("up"), Down = Input("down"), Accept = Input("accept"), Interact = Input("interact"), Back = Input("back") };
        screen.Closed += () => closes++;
        TestScene.AddChild(screen);
        screen.Open(menu);
        Step();
    }

    /// <summary>Removes the screen.</summary>
    [Cleanup]
    public void Remove() => screen.Free();

    /// <summary>The list scrolls to keep the highlighted line on show.</summary>
    [Test]
    public void Scrolls()
    {
        Find<Label>("More").Text.ShouldBe("more below");
        Find<Button>("Line0").Text.ShouldBe("Healing draught");

        Press("up");

        Find<Button>("Line11").Text.ShouldBe(menu.Rows[^1].Label);
        Find<Label>("More").Text.ShouldBe("more above");
        Press("down");
        Find<Button>("Line0").Text.ShouldBe("Healing draught");
    }

    /// <summary>Keys and mouse choose lines, and a closing line or key closes.</summary>
    [Test]
    public void ChoosesAndCloses()
    {
        Press("down");
        Press("accept");
        satchel.Selected.ShouldBe("mana");
        Find<Label>("Status").Text.ShouldContain("Mana draught is at hand");
        Find<Label>("Detail").Text.ShouldContain("Restores 60 mana");

        Find<Button>("Line2").EmitSignal(BaseButton.SignalName.Pressed);
        satchel.Selected.ShouldBe("stamina");
        Find<Button>("Line0").EmitSignal(Control.SignalName.MouseEntered);
        Press("interact");
        satchel.Selected.ShouldBe("healing");

        screen.Open(new ForgeMenu(new Workshop(satchel, new Buffs()), satchel));
        Step();
        Find<Label>("Title").Text.ShouldBe("The anvil");
        Press("up");
        Press("accept");
        screen.Visible.ShouldBeFalse();
        screen.Open(menu);
        Step();
        Press("back");
        closes.ShouldBe(2);
    }

    /// <summary>Moving and choosing are heard, and forging sounds of the anvil.</summary>
    [Test]
    public async Task IsHeard()
    {
        List<Sound> heard = [];
        Sounds sounds = new();
        sounds.Played += heard.Add;
        screen.Sounds = sounds;
        Press("down");
        Press("accept");
        Workshop workshop = new(satchel, new Buffs()) { Book = await Books.Load() };
        satchel.Add("iron", 9);
        satchel.Add("timber", 9);
        screen.Open(new ForgeMenu(workshop, satchel));
        Step();

        Press("accept");

        heard.ShouldBe([Sound.MenuMove, Sound.MenuSelect, Sound.Craft]);
    }

    /// <summary>The card's button does what the line does, and the corner closes.</summary>
    [Test]
    public void ActsFromTheCard()
    {
        Press("down");
        Button act = Find<Button>("Act");
        act.Text.ShouldBe("Keep at hand");

        act.EmitSignal(BaseButton.SignalName.Pressed);
        satchel.Selected.ShouldBe("mana");

        Find<Button>("Dismiss").EmitSignal(BaseButton.SignalName.Pressed);
        closes.ShouldBe(1);
    }

    /// <summary>The anvil's card counts each material it calls for.</summary>
    [Test]
    public async Task ListsWhatAnUpgradeNeeds()
    {
        Workshop workshop = new(satchel, new Buffs()) { Book = await Books.Load() };
        screen.Open(new ForgeMenu(workshop, satchel));

        Find<VBoxContainer>("Needs").GetChildCount().ShouldBe(2);
        Find<Button>("Act").Disabled.ShouldBeTrue();
    }

    /// <summary>The press that opened the screen does nothing in it.</summary>
    [Test]
    public void IgnoresInputInTheStepItOpens()
    {
        screen.Open(menu);
        Press("back");

        screen.Visible.ShouldBeTrue();
    }

    private T Find<T>(string name)
        where T : Node
        => (T)screen.FindChild(name, true, false);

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
