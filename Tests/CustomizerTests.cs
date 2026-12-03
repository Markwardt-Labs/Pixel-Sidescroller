namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the customization screen's choices.</summary>
internal sealed class CustomizerTests(Node testScene) : TestClass(testScene)
{
    private Customizer Opened()
    {
        Customizer customizer = new(new Palette());
        customizer.Open(new Appearance());
        return customizer;
    }

    /// <summary>Every field has a line, and the selection wraps at both ends.</summary>
    [Test]
    public void ListsEveryFieldAndWrapsTheSelection()
    {
        Customizer customizer = Opened();

        customizer.Rows.Select(row => row.Field).ShouldBe(Enum.GetValues<CustomizerField>());
        customizer.Move(-1);
        customizer.Selected.ShouldBe(CustomizerField.Done);
        customizer.Move(1);
        customizer.Selected.ShouldBe(CustomizerField.Outfit);
    }

    /// <summary>Changing a line cycles only that choice, wrapping at the ends.</summary>
    [Test]
    public void CyclesTheSelectedChoice()
    {
        Customizer customizer = Opened();
        customizer.Select(CustomizerField.Hat);

        customizer.Change(-1).ShouldBeTrue();

        customizer.Appearance.ShouldBe(new Appearance { Hat = Hat.Bandana });
        customizer.Rows.Single(row => row.Field == CustomizerField.Hat).Value.ShouldBe("Bandana");
        customizer.Change(1);
        customizer.Appearance.ShouldBe(new Appearance());
    }

    /// <summary>Each choice line changes its own part of the appearance.</summary>
    [Test]
    public void ChangesEveryChoice()
    {
        foreach (CustomizerField field in Enum.GetValues<CustomizerField>().Where(f => f < CustomizerField.Randomize))
        {
            Customizer customizer = Opened();
            customizer.Select(field);

            customizer.Accept().ShouldBe(CustomizerResult.Changed);

            customizer.Appearance.ShouldNotBe(new Appearance(), field.ToString());
        }
    }

    /// <summary>The bow belongs to the ranger, so it is never offered as a melee weapon.</summary>
    [Test]
    public void NeverOffersTheBow()
    {
        Customizer customizer = Opened();
        customizer.Select(CustomizerField.Weapon);
        List<Weapon> offered = [];
        for (int i = 0; i < 14; i++)
        {
            customizer.Change(1);
            offered.Add(customizer.Appearance.Weapon);
        }

        offered.Distinct().Count().ShouldBe(7);
        offered.ShouldNotContain(Weapon.Bow);
    }

    /// <summary>The last lines pick at random and close.</summary>
    [Test]
    public void RandomizesAndCloses()
    {
        Customizer customizer = Opened();
        customizer.Select(CustomizerField.Randomize);
        customizer.Change(1).ShouldBeFalse();
        List<Appearance> looks = [];
        for (int i = 0; i < 20; i++)
        {
            customizer.Accept().ShouldBe(CustomizerResult.Changed);
            looks.Add(customizer.Appearance);
        }

        looks.Distinct().Count().ShouldBeGreaterThan(1);
        customizer.Select(CustomizerField.Done);
        customizer.Accept().ShouldBe(CustomizerResult.Closed);
    }
}
