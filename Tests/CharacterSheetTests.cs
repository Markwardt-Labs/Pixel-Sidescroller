namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks what the character tab is told, and the recipes list.</summary>
internal sealed class CharacterSheetTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Buffs buffs = null!;
    private Workshop workshop = null!;
    private Progression progression = null!;
    private Traits traits = null!;
    private Charms charms = null!;
    private Mount mount = null!;
    private Equipment equipment = null!;
    private CharacterSheet sheet = null!;

    /// <summary>Builds the sheet over an empty satchel.</summary>
    [Setup]
    public async Task Build()
    {
        satchel = new Satchel();
        buffs = new Buffs();
        workshop = new Workshop(satchel, buffs) { Book = await Books.Load() };
        progression = new Progression(satchel);
        traits = new Traits(satchel, progression);
        charms = new Charms(satchel, progression);
        mount = new Mount();
        equipment = new Equipment(satchel);
        sheet = new CharacterSheet(new Vitals(), progression, traits, satchel, workshop, charms, buffs, mount, equipment);
    }

    /// <summary>A new character has nothing to show for themselves.</summary>
    [Test]
    public void DescribesABeginner()
    {
        CharacterSummary summary = sheet.Describe(new Appearance { Weapon = Weapon.Staff });

        summary.Title.ShouldBe("Level 1 mage");
        (summary.Points, summary.Health, summary.Max).ShouldBe((0, 100f, 100f));
        Said(summary, "Carried").ShouldBe(["Weapon=Crystal staff", "Shield=None", "Outfit=Tunic", "Hat=None", "Coins=0", "Mount=Horse"]);
        Said(summary, "Charms").ShouldBe(["None worn="]);
        Said(summary, "Effects").ShouldBe(["None="]);
        Said(summary, "In a fight").ShouldBe(["Melee damage=normal", "Arrow damage=normal", "Spell damage=normal", "Damage taken=normal"]);
        Said(summary, "Forged gear").ShouldBe(["None="]);
    }

    /// <summary>Traits, gear, charms and potions all show, and add up as they do in a fight.</summary>
    [Test]
    public void AddsUpWhatTheCharacterHasGained()
    {
        satchel.Train(1000);
        foreach (Trait trait in new[] { Trait.HeavyHands, Trait.Vigor, Trait.Warding })
        {
            traits.Learn(trait);
        }

        traits.Train(Trait.HeavyHands).ShouldBeTrue();
        traits.Train(Trait.Vigor).ShouldBeTrue();
        traits.Train(Trait.Warding).ShouldBeTrue();
        satchel.Raise("blade");
        charms.Grant(Charm.Toadstone);
        buffs.Apply(Buff.Strength, 12);

        CharacterSummary summary = sheet.Describe(new Appearance { Weapon = Weapon.Axe });

        Boons boons = charms.Enhance(traits.Enhance(workshop.Boons, PlayStyle.Warrior), 1);
        Said(summary, "Carried")[0].ShouldBe("Weapon=Battle axe");
        Said(summary, "Charms").ShouldBe(["Toadstone="]);
        Said(summary, "Effects").ShouldBe(["Strength=12s"]);
        Said(summary, "In a fight")[0].ShouldBe($"Melee damage=+{Mathf.RoundToInt((boons.Melee - 1) * 100)}%");
        Said(summary, "In a fight")[3].ShouldBe("Damage taken=-10%");
        Said(summary, "Forged gear").ShouldBe(["Weapon edge=level 1"]);
    }

    /// <summary>What the equipped gear does shows with everything else, and only what it changes is listed besides.</summary>
    [Test]
    public void AddsWhatTheGearDoes()
    {
        equipment.Grant(GearPiece.Of(Outfit.Robe));
        equipment.Grant(GearPiece.Of(Hat.Wizard));
        equipment.Toggle(GearPiece.Of(Weapon.Staff));
        equipment.Toggle(GearPiece.Of(Outfit.Robe));
        equipment.Toggle(GearPiece.Of(Hat.Wizard));

        CharacterSummary summary = sheet.Describe(equipment.Dress(new Appearance()));

        summary.Title.ShouldBe("Level 1 mage");
        Said(summary, "Carried").Take(4).ShouldBe(["Weapon=Crystal staff", "Shield=None", "Outfit=Mage's robe", "Hat=Wizard hat"]);
        Said(summary, "In a fight")[2].ShouldBe($"Spell damage=+{Mathf.RoundToInt((equipment.Enhance(Boons.None).Spells - 1) * 100)}%");
        Said(summary, "In a fight").Skip(4).ShouldBe(["Spell cost=-20%", "Mana return=+35%"]);
    }

    /// <summary>A bolted mount says when it is due back.</summary>
    [Test]
    public void SaysWhenTheMountIsDue()
    {
        mount.Choose(MountKind.Wolf);
        mount.Ride();
        mount.Take(10000);

        Said(sheet.Describe(new Appearance()), "Carried")[5].ShouldBe("Mount=Dire wolf, back in 20s");
    }

    /// <summary>The recipes list only the potions and upgrades whose makings have been come by.</summary>
    [Test]
    public void ListsTheRecipes()
    {
        RecipesMenu menu = new(workshop, satchel);
        menu.Open();
        menu.Header.ShouldBeEmpty();
        menu.Rows.ShouldBeEmpty();

        foreach (string item in workshop.Book.Brews[0].Ingredients.Keys.Concat(workshop.Book.Upgrades[0].Costs[0].Keys))
        {
            satchel.Add(item);
        }

        menu.Rows.ShouldNotContain(row => row.Label.StartsWith("???"));
        MenuRow healing = menu.Rows[0];
        (healing.Label, healing.Value, healing.Action).ShouldBe(("Healing draught", "have 2", string.Empty));
        healing.Needs.ShouldHaveSingleItem().Need.ShouldBe(2);
        MenuRow edge = menu.Rows.Single(row => row.Label == "Forge: Weapon edge");
        edge.Value.ShouldBe("level 0");
        edge.Needs.ShouldNotBeEmpty();
        menu.Accept().ShouldBeTrue();

        for (int i = 0; i < 10; i++)
        {
            satchel.Raise("blade");
        }

        edge = menu.Rows.Single(row => row.Label == "Forge: Weapon edge");
        edge.Detail.ShouldContain("As good as it gets.");
        edge.Needs.ShouldBeEmpty();
    }

    private List<string> Said(CharacterSummary summary, string heading)
        => [.. summary.Self.Concat(summary.Arms).Single(group => group.Heading == heading).Lines.Select(line => $"{line.Label}={line.Value}")];
}
