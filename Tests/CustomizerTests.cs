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
        customizer.Selected.ShouldBe(CustomizerField.Body);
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

    /// <summary>The dress is offered to the feminine figure alone, and opening on a masculine one takes it off.</summary>
    [Test]
    public void OffersTheDressToTheFeminineFigureAlone()
    {
        Customizer customizer = Opened();

        Offered(customizer).ShouldBe([Outfit.Armor, Outfit.Robe, Outfit.Tunic], ignoreOrder: true);
        customizer.Rows.Single(row => row.Field == CustomizerField.Outfit).Count.ShouldBe(3);

        customizer.Open(new Appearance { Body = BodyType.Feminine });

        Offered(customizer).ShouldBe(Enum.GetValues<Outfit>(), ignoreOrder: true);
        customizer.Rows.Single(row => row.Field == CustomizerField.Outfit).Count.ShouldBe(4);

        customizer.Open(new Appearance { Outfit = Outfit.Dress });

        customizer.Appearance.ShouldBe(new Appearance());
    }

    /// <summary>Switching to a body that cannot wear the outfit sets it aside until the player switches back.</summary>
    [Test]
    public void SetsAsideAnOutfitTheOtherBodyCannotWear()
    {
        Customizer customizer = Opened();
        Appearance dressed = new() { Body = BodyType.Feminine, Outfit = Outfit.Dress };
        customizer.Open(dressed);

        customizer.Change(1);
        customizer.Appearance.ShouldBe(new Appearance());
        customizer.Select(CustomizerField.Hat);
        customizer.Change(1);
        customizer.Select(CustomizerField.Body);
        customizer.Change(1);

        customizer.Appearance.ShouldBe(dressed with { Hat = Hat.Wizard });
    }

    /// <summary>An outfit chosen since, or opening afresh, forgets the one set aside.</summary>
    [Test]
    public void ForgetsTheOutfitSetAside()
    {
        Customizer customizer = Opened();
        customizer.Open(new Appearance { Body = BodyType.Feminine, Outfit = Outfit.Dress });
        customizer.Change(1);
        customizer.Select(CustomizerField.Outfit);
        customizer.Change(1);
        customizer.Select(CustomizerField.Body);
        customizer.Change(1);

        customizer.Appearance.ShouldBe(new Appearance { Body = BodyType.Feminine, Outfit = Outfit.Armor });

        customizer.Open(new Appearance { Body = BodyType.Feminine, Outfit = Outfit.Dress });
        customizer.Change(1);
        customizer.Open(new Appearance());
        customizer.Change(1);

        customizer.Appearance.Outfit.ShouldBe(Outfit.Tunic);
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
        for (int i = 0; i < 200; i++)
        {
            customizer.Accept();
            looks.Add(customizer.Appearance);
        }

        looks.ShouldAllBe(look => look.Outfit.Fits(look.Body));
        customizer.Select(CustomizerField.Done);
        customizer.Accept().ShouldBe(CustomizerResult.Closed);
    }

    // Every outfit the outfit line steps through.
    private IEnumerable<Outfit> Offered(Customizer customizer)
    {
        customizer.Select(CustomizerField.Outfit);
        List<Outfit> offered = [];
        for (int i = 0; i < Enum.GetValues<Outfit>().Length * 2; i++)
        {
            customizer.Change(1);
            offered.Add(customizer.Appearance.Outfit);
        }

        customizer.Select(CustomizerField.Body);
        return offered.Distinct();
    }
}
