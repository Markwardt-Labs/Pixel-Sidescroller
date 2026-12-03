namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Drives the wardrobe tab.</summary>
internal sealed class WardrobePageTests(Node testScene) : TestClass(testScene)
{
    private readonly List<Appearance> changes = [];
    private WardrobePage page = null!;
    private int steps;

    /// <summary>Shows a fresh wardrobe.</summary>
    [Setup]
    public void Open()
    {
        changes.Clear();
        page = new WardrobePage
        {
            Customizer = new Customizer(new Palette()),
            Animator = new PlayerAnimator(),
        };
        page.Changed += changes.Add;
        page.Stepped += () => steps++;
        TestScene.AddChild(page);
        page.Present(new Appearance(), true);
        steps = 0;
    }

    /// <summary>Removes the wardrobe.</summary>
    [Cleanup]
    public void Remove() => page.Free();

    /// <summary>Nothing changes until the choices are stepped into, which moving up past the first line steps out of.</summary>
    [Test]
    public void StepsInAndOut()
    {
        page.Change(1);
        page.Move(-1);
        (page.Inside, changes.Count, steps).ShouldBe((false, 0, 0));

        page.Move(1);
        page.Inside.ShouldBeTrue();
        page.Move(-1);

        (page.Inside, steps).ShouldBe((false, 2));
    }

    /// <summary>Moving and changing reports the new appearance.</summary>
    [Test]
    public void ReportsChanges()
    {
        page.Move(1);
        page.Change(1);
        page.Move(1);
        page.Move(1);
        page.Move(-1);
        page.Move(1);
        page.Change(1);

        changes.ShouldBe([new Appearance { Body = BodyType.Feminine }, new Appearance { Body = BodyType.Feminine, OutfitColor = ClothColor.Red }]);
    }

    /// <summary>The first use steps in, and later ones act on the selected line, the last picking at random.</summary>
    [Test]
    public void UsesTheSelectedLine()
    {
        page.Use();
        (page.Inside, changes.Count).ShouldBe((true, 0));
        foreach (CustomizerField _ in Enum.GetValues<CustomizerField>().Where(f => f < CustomizerField.Randomize))
        {
            page.Move(1);
        }

        for (int i = 0; i < 20; i++)
        {
            page.Use();
        }

        changes.Distinct().Count().ShouldBeGreaterThan(1);
    }

    /// <summary>The arrows work with the mouse, stepping in at their line.</summary>
    [Test]
    public void RespondsToItsButtons()
    {
        page.FindChild("HatForward", true, false).EmitSignal(Button.SignalName.Pressed);

        changes.ShouldBe([new Appearance { Hat = Hat.Wizard }]);
        page.Inside.ShouldBeTrue();

        page.FindChild("RandomizeForward", true, false).EmitSignal(Button.SignalName.Pressed);

        changes.Count.ShouldBe(2);
    }

    /// <summary>A color can be picked straight from its swatch.</summary>
    [Test]
    public void PicksASwatch()
    {
        page.FindChild("SkinSwatch4", true, false).EmitSignal(BaseButton.SignalName.Pressed);
        page.FindChild("SkinSwatch4", true, false).EmitSignal(BaseButton.SignalName.Pressed);

        changes.ShouldBe([new Appearance { Skin = SkinTone.Brown }]);
        ((Label)page.FindChild("SkinPlace", true, false)).Text.ShouldBe("Brown");
        ((Label)page.FindChild("HatPlace", true, false)).Text.ShouldBe("1 of 7");
    }

    /// <summary>Each arrow fits on its own line.</summary>
    [Test]
    public void KeepsArrowsToTheirLines()
    {
        foreach (CustomizerField field in Enum.GetValues<CustomizerField>().Where(f => f < CustomizerField.Randomize))
        {
            page.FindChild($"{field}Forward", true, false).ShouldBeOfType<IconButton>().Size.ShouldBe(new Vector2(18, 18), field.ToString());
        }
    }

    /// <summary>Where the look cannot be changed, only the reason is shown.</summary>
    [Test]
    public void CanBeWithheld()
    {
        page.Present(new Appearance(), false);

        page.Enter().ShouldBeFalse();
        page.Use();

        ((Label)page.FindChild("WardrobeHeader", true, false)).Text.ShouldBe("Dismount to change your look.");
        ((Control)page.FindChild("Dressing", true, false)).Visible.ShouldBeFalse();
        changes.ShouldBeEmpty();
    }

    /// <summary>The preview shows the sheet given and moves through it.</summary>
    [Test]
    public void AnimatesThePreview()
    {
        PlaceholderTexture2D sheet = new() { Size = new Vector2(64 * PlayerSheet.Columns, 64 * PlayerSheet.Rows) };
        page.Preview(sheet);
        Sprite2D preview = (Sprite2D)page.FindChild("Preview", true, false);
        List<int> frames = [];
        for (int i = 0; i < 300; i++)
        {
            page.Animate(1.0 / 60);
            frames.Add(preview.Frame);
        }

        preview.Texture.ShouldBe(sheet);
        frames.Distinct().Count().ShouldBeGreaterThan(3);
    }
}
