namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the owning and equipping of weapons, shields, outfits and hats.</summary>
internal sealed class EquipmentTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Equipment equipment = null!;

    /// <summary>Starts with nothing but what every character has.</summary>
    [Setup]
    public void Start()
    {
        satchel = new Satchel();
        equipment = new Equipment(satchel);
    }

    /// <summary>A new character holds a sword, wears the tunic and owns a weapon for each way of fighting and a buckler.</summary>
    [Test]
    public void StartsWithTheBasics()
    {
        (equipment.Weapon, equipment.Shield, equipment.Outfit, equipment.Hat).ShouldBe((Weapon.Sword, Shield.None, Outfit.Tunic, Hat.None));
        equipment.Owned(GearPiece.Of(Shield.Buckler)).ShouldBeTrue();
        equipment.Owned(GearPiece.Of(Shield.Kite)).ShouldBeFalse();
        equipment.Pieces.Where(equipment.Owned).Where(piece => piece.Kind == GearKind.Weapon).Select(piece => ((Weapon)piece.Number).Style).ShouldBe(Enum.GetValues<PlayStyle>(), ignoreOrder: true);
        equipment.Enhance(Boons.None).ShouldBe(Boons.None);
    }

    /// <summary>Each weapon is for one way of fighting, and bare hands are the warrior's.</summary>
    [Test]
    public void GivesEachWeaponItsStyle()
        => Enum.GetValues<Weapon>().Select(weapon => weapon.Style).ShouldBe(
            [PlayStyle.Warrior, PlayStyle.Warrior, PlayStyle.Warrior, PlayStyle.Warrior, PlayStyle.Warrior, PlayStyle.Mage, PlayStyle.Rogue, PlayStyle.Ranger, PlayStyle.Warrior, PlayStyle.Warrior, PlayStyle.Warrior]);

    /// <summary>The bow and the great weapons take both hands, and only the great ones are gripped by both.</summary>
    [Test]
    public void KnowsWhichWeaponsTakeBothHands()
    {
        Enum.GetValues<Weapon>().Where(weapon => weapon.TwoHanded).ShouldBe([Weapon.Bow, Weapon.Greatsword, Weapon.Greataxe, Weapon.Halberd]);
        Enum.GetValues<Weapon>().Where(weapon => weapon.Gripped).ShouldBe([Weapon.Greatsword, Weapon.Greataxe, Weapon.Halberd]);
    }

    /// <summary>
    /// A shield goes beside a one-handed weapon or an empty hand. A two-handed weapon sets it aside, and it comes back
    /// with the next weapon that leaves a hand for it.
    /// </summary>
    [Test]
    public void SetsAShieldAsideForATwoHandedWeapon()
    {
        GearPiece buckler = GearPiece.Of(Shield.Buckler);
        equipment.Toggle(buckler).ShouldBeTrue();
        equipment.Dress(new Appearance()).Shield.ShouldBe(Shield.Buckler);

        equipment.Grant(GearPiece.Of(Weapon.Greatsword));
        equipment.Toggle(GearPiece.Of(Weapon.Greatsword));

        (equipment.Shield, equipment.SetAside, equipment.Fits(buckler), equipment.Toggle(buckler)).ShouldBe((Shield.None, Shield.Buckler, false, false));
        equipment.Dress(new Appearance()).Shield.ShouldBe(Shield.None);

        equipment.Toggle(GearPiece.Of(Weapon.Greatsword));

        (equipment.Weapon, equipment.Shield, equipment.SetAside).ShouldBe((Weapon.None, Shield.Buckler, Shield.None));
        equipment.Toggle(buckler).ShouldBeFalse();
        equipment.Shield.ShouldBe(Shield.None);
    }

    /// <summary>The shield chosen is saved, and one that is not owned is not carried.</summary>
    [Test]
    public void SavesTheShield()
    {
        equipment.Grant(GearPiece.Of(Shield.Tower));
        equipment.Toggle(GearPiece.Of(Shield.Tower));

        Satchel loaded = new();
        loaded.Restore(satchel.Snapshot());
        new Equipment(loaded).Shield.ShouldBe(Shield.Tower);

        loaded.Restore(satchel.Snapshot() with { Equipped = new Loadout { Shield = Shield.Kite } });
        new Equipment(loaded).Shield.ShouldBe(Shield.None);
    }

    /// <summary>The gear tab says why a shield cannot be taken up, and that one has been set aside.</summary>
    [Test]
    public void ExplainsAShieldSetAside()
    {
        GearMenu menu = new(equipment);
        equipment.Grant(GearPiece.Of(Weapon.Greataxe));
        equipment.Toggle(GearPiece.Of(Shield.Buckler));
        menu.Open();
        menu.Select(menu.Rows.Select(row => row.Label).ToList().IndexOf("Great axe"));

        menu.Accept().ShouldBeTrue();

        menu.Status.ShouldBe("You equip the great axe, and set your shield aside.");
        MenuRow shield = menu.Rows.Single(row => row.Label == "Buckler");
        (shield.Value, shield.Action).ShouldBe(("set aside", string.Empty));
        shield.Detail.ShouldContain("Both your hands are on the great axe.");
    }

    /// <summary>Only what is owned can be equipped, and equipping again takes it off.</summary>
    [Test]
    public void EquipsWhatIsOwned()
    {
        GearPiece axe = GearPiece.Of(Weapon.Axe);
        equipment.Toggle(axe).ShouldBeFalse();
        equipment.Weapon.ShouldBe(Weapon.Sword);

        equipment.Grant(axe).ShouldBeTrue();
        equipment.Grant(axe).ShouldBeFalse();
        equipment.Weapon.ShouldBe(Weapon.Sword);
        equipment.Toggle(axe).ShouldBeTrue();
        (equipment.Weapon, equipment.Equipped(axe)).ShouldBe((Weapon.Axe, true));
        equipment.Toggle(axe).ShouldBeFalse();
        equipment.Weapon.ShouldBe(Weapon.None);
    }

    /// <summary>The tunic is what is worn without anything else, so it stays on until another outfit replaces it.</summary>
    [Test]
    public void KeepsSomethingOn()
    {
        equipment.Toggle(GearPiece.Of(Outfit.Tunic));
        equipment.Outfit.ShouldBe(Outfit.Tunic);

        equipment.Grant(GearPiece.Of(Outfit.Armor));
        equipment.Toggle(GearPiece.Of(Outfit.Armor));
        equipment.Toggle(GearPiece.Of(Outfit.Armor));

        equipment.Outfit.ShouldBe(Outfit.Tunic);
    }

    /// <summary>The dress is for the feminine figure, and waits while the other is worn.</summary>
    [Test]
    public void FitsTheDressToItsFigure()
    {
        GearPiece dress = GearPiece.Of(Outfit.Dress);
        equipment.Grant(dress);
        (equipment.Fits(dress), equipment.Toggle(dress)).ShouldBe((false, false));

        equipment.Body = BodyType.Feminine;
        equipment.Toggle(dress).ShouldBeTrue();
        equipment.Body = BodyType.Masculine;

        equipment.Outfit.ShouldBe(Outfit.Tunic);
        equipment.Dress(new Appearance()).Outfit.ShouldBe(Outfit.Tunic);
        equipment.Body = BodyType.Feminine;
        equipment.Dress(new Appearance { Body = BodyType.Feminine }).Outfit.ShouldBe(Outfit.Dress);
    }

    /// <summary>Armor guards, magic wear helps magic, and every other piece with an effect helps in its own way.</summary>
    [Test]
    public void GivesEachPieceItsEffect()
    {
        Wearing(GearPiece.Of(Outfit.Armor)).Taken.ShouldBe(0.8f);
        Wearing(GearPiece.Of(Hat.Helmet)).Taken.ShouldBe(0.9f);
        Boons robe = Wearing(GearPiece.Of(Outfit.Robe));
        (robe.Spells, robe.ManaHaste).ShouldBe((1.15f, 1.35f));
        Boons wizard = Wearing(GearPiece.Of(Hat.Wizard));
        (wizard.Spells, wizard.SpellCost).ShouldBe((1.1f, 0.8f));
        Wearing(GearPiece.Of(Hat.Feather)).Arrows.ShouldBe(1.15f);
        Wearing(GearPiece.Of(Hat.Bandana)).Melee.ShouldBe(1.1f);
        Wearing(GearPiece.Of(Hat.Straw)).StaminaHaste.ShouldBe(1.25f);
        Wearing(GearPiece.Of(Hat.Crown)).Valor.ShouldBe(1.25f);
        Wearing(GearPiece.Of(Weapon.Hammer)).ShouldBe(Boons.None);
        Wearing(GearPiece.Of(Shield.Tower)).ShouldBe(Boons.None);
    }

    /// <summary>The effects add to what is already there, and an outfit's to a hat's.</summary>
    [Test]
    public void StacksEffects()
    {
        Wearing(GearPiece.Of(Outfit.Armor));
        satchel.Raise("gear:Hat:Helmet");
        equipment.Toggle(GearPiece.Of(Hat.Helmet));

        equipment.Enhance(new Boons { Taken = 0.5f }).Taken.ShouldBe(0.5f * 0.8f * 0.9f);
    }

    /// <summary>The market sells what has a price, once, to whoever can pay.</summary>
    [Test]
    public void SellsGear()
    {
        GearPiece robe = GearPiece.Of(Outfit.Robe);
        equipment.Buy(robe).ShouldBeFalse();
        satchel.Earn(500);

        equipment.Buy(robe).ShouldBeTrue();
        satchel.Coins.ShouldBe(500 - equipment.Info(robe).Price);
        equipment.Buy(robe).ShouldBeFalse();
        equipment.Buy(GearPiece.Of(Hat.Crown)).ShouldBeFalse();
        equipment.Buy(GearPiece.Of(Hat.None)).ShouldBeFalse();
    }

    /// <summary>A character from before gear was owned keeps what they wore and held, and the way they fought.</summary>
    [Test]
    public void AdoptsWhatWasAlreadyWorn()
    {
        equipment.Adopt(new Appearance { Outfit = Outfit.Armor, Hat = Hat.Crown, Weapon = Weapon.Hammer }, PlayStyle.Ranger);

        (equipment.Weapon, equipment.Outfit, equipment.Hat).ShouldBe((Weapon.Bow, Outfit.Armor, Hat.Crown));
        equipment.Owned(GearPiece.Of(Weapon.Hammer)).ShouldBeTrue();

        equipment.Adopt(new Appearance { Outfit = Outfit.Robe }, PlayStyle.Warrior);

        (equipment.Weapon, equipment.Outfit, equipment.Owned(GearPiece.Of(Outfit.Robe))).ShouldBe((Weapon.Bow, Outfit.Armor, false));
    }

    /// <summary>A warrior who had chosen no weapon stays bare handed.</summary>
    [Test]
    public void AdoptsBareHands()
    {
        equipment.Adopt(new Appearance { Weapon = Weapon.None }, PlayStyle.Warrior);

        equipment.Weapon.ShouldBe(Weapon.None);
    }

    /// <summary>What is equipped and owned is saved with the satchel, and a saved name that is not owned is not worn.</summary>
    [Test]
    public void IsSavedWithTheSatchel()
    {
        equipment.Grant(GearPiece.Of(Hat.Wizard));
        equipment.Toggle(GearPiece.Of(Weapon.Staff));
        equipment.Toggle(GearPiece.Of(Hat.Wizard));
        int revision = satchel.Revision;
        satchel.Equipped = satchel.Equipped! with { };
        satchel.Revision.ShouldBe(revision);

        Satchel loaded = new();
        loaded.Restore(satchel.Snapshot());
        Equipment restored = new(loaded);
        (restored.Weapon, restored.Hat).ShouldBe((Weapon.Staff, Hat.Wizard));

        loaded.Restore(satchel.Snapshot() with { Equipped = new Loadout { Weapon = Weapon.Axe, Outfit = Outfit.Robe, Hat = Hat.Crown } });
        (restored.Weapon, restored.Outfit, restored.Hat).ShouldBe((Weapon.None, Outfit.Tunic, Hat.None));
    }

    /// <summary>Every piece has a name, a description and a frame of its own in the icons.</summary>
    [Test]
    public void HasArtForEach()
    {
        int icons = GD.Load<Texture2D>("res://Assets/Items/Icons.png").GetWidth() / 18;

        foreach (GearPiece piece in equipment.Pieces)
        {
            GearInfo info = equipment.Info(piece);
            info.Name.ShouldNotBeEmpty();
            info.Description.ShouldNotBeEmpty();
            info.Icon.ShouldBeLessThan(icons);
        }

        equipment.Pieces.Select(piece => equipment.Info(piece).Icon).Distinct().Count().ShouldBe(equipment.Pieces.Count);
    }

    /// <summary>The gear tab lists what is owned, to be equipped and taken off, and says how each weapon fights.</summary>
    [Test]
    public void IsHandledFromTheGearTab()
    {
        GearMenu menu = new(equipment);
        equipment.Grant(GearPiece.Of(Outfit.Dress));
        menu.Open();

        menu.Rows.Select(row => (row.Label, row.Value, row.Action)).ShouldBe(
            [
                ("Longsword", "equipped", "Take off"),
                ("Crystal staff", "mage", "Equip"),
                ("Dagger", "rogue", "Equip"),
                ("Hunting bow", "ranger", "Equip"),
                ("Buckler", "shield", "Equip"),
                ("Tunic", "equipped", string.Empty),
                ("Dress", "outfit", string.Empty),
            ]);
        menu.Header.ShouldBe("You fight as a warrior, for the weapon in your hand.");
        menu.Rows[1].Detail.ShouldContain("Fights as a mage.");
        menu.Rows[6].Detail.ShouldContain("does not fit");

        menu.Select(1);
        menu.Accept().ShouldBeTrue();
        menu.Status.ShouldBe("You equip the crystal staff.");
        menu.Header.ShouldBe("You fight as a mage, for the weapon in your hand.");

        menu.Accept();
        menu.Status.ShouldBe("You take off the crystal staff.");
        menu.Header.ShouldBe("Bare handed, you fight as a warrior.");

        menu.Select(4);
        menu.Accept();
        menu.Status.ShouldBe("You equip the buckler.");

        menu.Select(5);
        menu.Accept();
        menu.Status.ShouldBeEmpty();
    }

    // The boons of wearing that piece alone, over what every character starts with.
    private Boons Wearing(GearPiece piece)
    {
        satchel = new Satchel();
        equipment = new Equipment(satchel);
        equipment.Grant(piece);
        equipment.Toggle(piece);
        return equipment.Enhance(Boons.None);
    }
}
