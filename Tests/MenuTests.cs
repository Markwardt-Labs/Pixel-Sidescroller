namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the anvil's, the cauldron's and the satchel's menus.</summary>
internal sealed class MenuTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Workshop workshop = null!;

    /// <summary>Starts with a new satchel and the real book.</summary>
    [Setup]
    public async Task Prepare()
    {
        satchel = new Satchel();
        workshop = new Workshop(satchel, new Buffs()) { Book = await Books.Load() };
    }

    private void Choose(IMenu menu, string label)
    {
        int index = menu.Rows.ToList().FindIndex(row => row.Label == label);
        index.ShouldBeGreaterThanOrEqualTo(0, label);
        menu.Select(index);
        menu.Accept();
    }

    /// <summary>The anvil shows costs against what is carried and forges when they are met, for what has been come by.</summary>
    [Test]
    public void Forges()
    {
        ForgeMenu menu = new(workshop, satchel);
        menu.Open();
        menu.Rows.Select(row => row.Label).ShouldBe(["Leave"]);

        satchel.Add("iron");
        satchel.Add("timber");
        satchel.Spend(new Dictionary<string, int> { ["iron"] = 1, ["timber"] = 1 });
        menu.Open();
        menu.Rows.Select(row => row.Label).ShouldBe(["Weapon edge", "Leave"]);
        menu.Rows[0].Enabled.ShouldBeFalse();
        menu.Rows[0].Needs[0].ShouldBe(new MenuNeed { Name = "Iron ore", Icon = workshop.Book.Items["iron"].Icon, Have = 0, Need = 2 });
        menu.Rows[0].Action.ShouldBe("Forge");
        menu.Accept().ShouldBeTrue();
        menu.Status.ShouldBe("You cannot do that yet.");

        satchel.Add("iron", 2);
        satchel.Add("timber", 1);
        Choose(menu, "Weapon edge");

        menu.Status.ShouldBe("Forged: Weapon edge, level 1.");
        menu.Rows[0].Value.ShouldBe("level 1");

        // The next level is told of once all it takes has been come by.
        IReadOnlyDictionary<string, int> next = workshop.Book.Upgrades[0].Costs[1];
        bool seen = next.Keys.All(satchel.Found);
        (menu.Rows[0].Needs.Count > 0, menu.Rows[0].Action.Length > 0).ShouldBe((seen, seen));
        menu.Rows[0].Detail.ShouldNotContain("As good as it gets.");
        foreach (string item in next.Keys)
        {
            satchel.Add(item);
        }

        menu.Rows[0].Needs.Count.ShouldBe(next.Count);
        menu.Select(menu.Rows.Count - 1);
        menu.Accept().ShouldBeFalse();
    }

    /// <summary>Ingredients go into the pot until it is full, and boiling the right ones finds a new recipe.</summary>
    [Test]
    public void DiscoversAtTheCauldron()
    {
        AlchemyMenu menu = new(workshop, satchel);
        satchel.Add("glowcap", 5);
        satchel.Add("moonflower", 1);
        menu.Open();
        menu.Header.ShouldStartWith("The pot is empty");
        menu.Rows.Where(row => row.Label.StartsWith("Add ")).Select(row => row.Label).ShouldBe(["Add Moonflower", "Add Glowcap"], true);
        menu.Rows.ShouldNotContain(row => row.Label.StartsWith("???") || row.Label == "Recipe: Veil draught");

        Choose(menu, "Add Glowcap");
        Choose(menu, "Add Glowcap");
        Choose(menu, "Add Moonflower");

        menu.Header.ShouldBe("In the pot: Glowcap x2, Moonflower x1");
        menu.Rows.Single(row => row.Label == "Add Glowcap").Enabled.ShouldBeFalse();
        menu.Rows.Single(row => row.Label == "Add Glowcap").Value.ShouldBe("x3");
        Choose(menu, "Brew the mixture");

        menu.Status.ShouldBe("A new recipe! You brewed: Veil draught.");
        menu.Rows.ShouldContain(row => row.Label == "Recipe: Veil draught");
        satchel.Count("veil").ShouldBe(1);
    }

    /// <summary>A wrong mixture is lost, the pot can be emptied, and a known recipe brews in one choice.</summary>
    [Test]
    public void BrewsKnownRecipesAndLosesWrongOnes()
    {
        AlchemyMenu menu = new(workshop, satchel);
        satchel.Add("redleaf", 5);
        menu.Open();

        Choose(menu, "Add Redleaf");
        Choose(menu, "Empty the pot");
        satchel.Count("redleaf").ShouldBe(5);
        Choose(menu, "Add Redleaf");
        Choose(menu, "Brew the mixture");
        menu.Status.ShouldStartWith("A murky sludge");
        satchel.Count("redleaf").ShouldBe(4);

        Choose(menu, "Recipe: Healing draught");
        menu.Status.ShouldBe("You brewed: Healing draught.");
        satchel.Count("healing").ShouldBe(3);
        Choose(menu, "Add Redleaf");
        menu.Open();
        menu.Header.ShouldStartWith("The pot is empty");
    }

    /// <summary>The satchel puts potions first and keeps the chosen one at hand.</summary>
    [Test]
    public void ListsTheSatchel()
    {
        SatchelMenu menu = new(workshop, satchel, new Charms(satchel, new Progression(satchel)));
        satchel.Add("iron", 3);
        satchel.Add("firepot");
        satchel.Raise("blade");
        menu.Open();
        menu.Rows.Select(row => row.Label).ShouldBe(["Healing draught", "Fire flask", "Iron ore", "Forged: Weapon edge"]);

        Choose(menu, "Fire flask");
        satchel.Selected.ShouldBe("firepot");
        menu.Header.ShouldBe("At hand (X): Fire flask");
        Choose(menu, "Iron ore");
        satchel.Selected.ShouldBe("firepot");
        menu.Move(-4);
        menu.Selected.ShouldBe(menu.Rows.Count - 2);
    }
}
