namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Drives the customization screen with scripted input.</summary>
internal sealed class CustomizeScreenTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> pressed = [];
    private readonly List<Appearance> changes = [];
    private CustomizeScreen screen = null!;
    private int closes;

    /// <summary>Opens a fresh screen.</summary>
    [Setup]
    public void Open()
    {
        pressed.Clear();
        changes.Clear();
        closes = 0;
        screen = new CustomizeScreen
        {
            Customizer = new Customizer(new Palette()),
            Animator = new PlayerAnimator(),
            Up = Input("up"),
            Down = Input("down"),
            Left = Input("left"),
            Right = Input("right"),
            Accept = Input("accept"),
            Back = Input("back"),
        };
        screen.Changed += changes.Add;
        screen.Closed += () => closes++;
        TestScene.AddChild(screen);
        screen.Open(new Appearance());
        Step();
    }

    /// <summary>Removes the screen.</summary>
    [Cleanup]
    public void Remove() => screen.Free();

    /// <summary>Moving and changing reports the new appearance.</summary>
    [Test]
    public void ReportsChanges()
    {
        Press("right");
        Press("down");
        Press("down");
        Press("up");
        Press("down");
        Press("right");

        changes.ShouldBe([new Appearance { Body = BodyType.Feminine }, new Appearance { Body = BodyType.Feminine, OutfitColor = ClothColor.Red }]);
    }

    /// <summary>The arrows work with the mouse.</summary>
    [Test]
    public void RespondsToItsButtons()
    {
        screen.FindChild("HatForward", true, false).EmitSignal(Button.SignalName.Pressed);

        changes.ShouldBe([new Appearance { Hat = Hat.Wizard }]);

        screen.FindChild("DoneForward", true, false).EmitSignal(Button.SignalName.Pressed);

        closes.ShouldBe(1);
        screen.Visible.ShouldBeFalse();
    }

    /// <summary>A color can be picked straight from its swatch, and the screen closed from its corner.</summary>
    [Test]
    public void PicksASwatch()
    {
        screen.FindChild("SkinSwatch4", true, false).EmitSignal(BaseButton.SignalName.Pressed);
        screen.FindChild("SkinSwatch4", true, false).EmitSignal(BaseButton.SignalName.Pressed);

        changes.ShouldBe([new Appearance { Skin = SkinTone.Brown }]);
        ((Label)screen.FindChild("SkinPlace", true, false)).Text.ShouldBe("Brown");
        ((Label)screen.FindChild("HatPlace", true, false)).Text.ShouldBe("1 of 7");

        screen.FindChild("Dismiss", true, false).EmitSignal(BaseButton.SignalName.Pressed);

        closes.ShouldBe(1);
    }

    /// <summary>Each arrow fits on its own line.</summary>
    [Test]
    public void KeepsArrowsToTheirLines()
    {
        foreach (CustomizerField field in Enum.GetValues<CustomizerField>().Where(f => f < CustomizerField.Randomize))
        {
            screen.FindChild($"{field}Forward", true, false).ShouldBeOfType<IconButton>().Size.ShouldBe(new Vector2(18, 18), field.ToString());
        }
    }

    /// <summary>The close input and the Done line both close the screen.</summary>
    [Test]
    public void Closes()
    {
        Press("back");
        screen.Visible.ShouldBeFalse();

        screen.Open(new Appearance());
        Step();
        Press("up");
        Press("accept");

        closes.ShouldBe(2);
        changes.ShouldBeEmpty();
    }

    /// <summary>The press that opened the screen does not also close it.</summary>
    [Test]
    public void IgnoresInputInTheStepItOpens()
    {
        screen.Open(new Appearance());
        Press("back");

        screen.Visible.ShouldBeTrue();
    }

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
