namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the wardrobe's choices.</summary>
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
        customizer.Selected.ShouldBe(CustomizerField.Randomize);
        customizer.Move(1);
        customizer.Selected.ShouldBe(CustomizerField.Body);
    }

    /// <summary>Changing a line cycles only that choice, wrapping at the ends.</summary>
    [Test]
    public void CyclesTheSelectedChoice()
    {
        Customizer customizer = Opened();
        customizer.Select(CustomizerField.Hair);

        customizer.Change(-1).ShouldBeTrue();

        customizer.Appearance.ShouldBe(new Appearance { Hair = HairStyle.Bald });
        customizer.Rows.Single(row => row.Field == CustomizerField.Hair).Value.ShouldBe("Bald");
        customizer.Change(1);
        customizer.Appearance.ShouldBe(new Appearance());
    }

    /// <summary>The body switches between the two figures and leaves everything else as chosen.</summary>
    [Test]
    public void SwitchesTheBodyAlone()
    {
        Customizer customizer = Opened();
        Appearance chosen = new() { Outfit = Outfit.Robe, Hair = HairStyle.Mohawk, Hat = Hat.Helmet, Weapon = Weapon.Axe };
        customizer.Open(chosen);

        customizer.Change(1).ShouldBeTrue();

        customizer.Appearance.ShouldBe(chosen with { Body = BodyType.Feminine });
        customizer.Rows.Single(row => row.Field == CustomizerField.Body).Value.ShouldBe("Feminine");
        customizer.Change(1);
        customizer.Appearance.ShouldBe(chosen);
    }

    /// <summary>Each choice line changes its own part of the appearance.</summary>
    [Test]
    public void ChangesEveryChoice()
    {
        foreach (CustomizerField field in Enum.GetValues<CustomizerField>().Where(f => f < CustomizerField.Randomize))
        {
            Customizer customizer = Opened();
            customizer.Select(field);

            customizer.Accept();

            customizer.Appearance.ShouldNotBe(new Appearance(), field.ToString());
        }
    }

    /// <summary>Gear is equipped elsewhere, so no choice here, random or not, changes what is worn or held.</summary>
    [Test]
    public void LeavesTheGearAlone()
    {
        Customizer customizer = Opened();
        Appearance worn = new() { Body = BodyType.Feminine, Outfit = Outfit.Dress, Hat = Hat.Crown, Weapon = Weapon.Bow };
        customizer.Open(worn);
        customizer.Select(CustomizerField.Randomize);
        customizer.Change(1).ShouldBeFalse();
        List<Appearance> looks = [];
        for (int i = 0; i < 20; i++)
        {
            customizer.Accept();
            looks.Add(customizer.Appearance);
        }

        looks.Distinct().Count().ShouldBeGreaterThan(1);
        looks.ShouldAllBe(look => look.Outfit == Outfit.Dress && look.Hat == Hat.Crown && look.Weapon == Weapon.Bow);
    }
}
