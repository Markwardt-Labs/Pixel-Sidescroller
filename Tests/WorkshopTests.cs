namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks forging, brewing, loot, the item at hand and what it adds up to.</summary>
internal sealed class WorkshopTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Buffs buffs = null!;
    private Workshop workshop = null!;

    /// <summary>Starts with a new satchel and the real book.</summary>
    [Setup]
    public async Task Prepare()
    {
        satchel = new Satchel();
        buffs = new Buffs();
        workshop = new Workshop(satchel, buffs) { Book = await Books.Load() };
    }

    private ForgeUpgrade Upgrade(string id) => workshop.Book.Upgrades.Single(upgrade => upgrade.Id == id);

    /// <summary>Spending takes everything or nothing.</summary>
    [Test]
    public void SpendsAllOrNothing()
    {
        satchel.Add("iron", 2);

        satchel.Spend(new Dictionary<string, int> { ["iron"] = 1, ["timber"] = 1 }).ShouldBeFalse();
        satchel.Count("iron").ShouldBe(2);
        satchel.Spend(new Dictionary<string, int> { ["iron"] = 2 }).ShouldBeTrue();
        satchel.Count("iron").ShouldBe(0);
    }

    /// <summary>Forging costs materials and raises the level, up to the top.</summary>
    [Test]
    public void ForgesLevelByLevel()
    {
        ForgeUpgrade blade = Upgrade("blade");
        workshop.Forge(blade).ShouldBeFalse();
        for (int level = 1; level <= 3; level++)
        {
            foreach ((string item, int amount) in workshop.NextCost(blade)!)
            {
                satchel.Add(item, amount);
            }

            workshop.Forge(blade).ShouldBeTrue();
            satchel.Level("blade").ShouldBe(level);
        }

        workshop.NextCost(blade).ShouldBeNull();
        workshop.Forge(blade).ShouldBeFalse();
        workshop.Boons.Melee.ShouldBe(1.36f, 0.001f);
    }

    /// <summary>Gear and potions stack into one set of boons.</summary>
    [Test]
    public void AddsUpBoons()
    {
        workshop.Boons.ShouldBe(Boons.None);
        satchel.Raise("armor");
        satchel.Raise("barding");
        satchel.Raise("bow");
        satchel.Raise("focus");
        buffs.Apply(Buff.Strength, 10);
        buffs.Apply(Buff.Stoneskin, 10);
        buffs.Apply(Buff.Veil, 5);

        Boons boons = workshop.Boons;

        boons.Melee.ShouldBe(1.35f, 0.001f);
        boons.Arrows.ShouldBe(1.12f * 1.35f, 0.001f);
        boons.Spells.ShouldBe(1.12f * 1.35f, 0.001f);
        boons.Taken.ShouldBe(0.9f * 0.6f, 0.001f);
        boons.MountTaken.ShouldBe(0.85f, 0.001f);
        boons.Veiled.ShouldBeTrue();
        buffs.Tick(6);
        workshop.Boons.Veiled.ShouldBeFalse();
        buffs.Remaining(Buff.Strength).ShouldBe(4);
        buffs.Apply(Buff.Strength, 2);
        buffs.Remaining(Buff.Strength).ShouldBe(4);
        buffs.Clear();
        workshop.Boons.Melee.ShouldBe(1);
    }

    /// <summary>A true mixture makes its potion and is remembered; a false one is lost; too little does nothing.</summary>
    [Test]
    public void BrewsAndDiscovers()
    {
        BrewRecipe veil = workshop.Book.Brews.Single(brew => brew.Result == "veil");
        workshop.Knows(veil).ShouldBeFalse();
        satchel.Add("glowcap", 3);
        satchel.Add("moonflower", 1);

        workshop.Brew(veil.Ingredients).ShouldBe("veil");

        workshop.Knows(veil).ShouldBeTrue();
        satchel.Count("veil").ShouldBe(1);
        satchel.Count("glowcap").ShouldBe(1);
        workshop.Brew(new Dictionary<string, int> { ["glowcap"] = 1 }).ShouldBeNull();
        satchel.Count("glowcap").ShouldBe(0);
        workshop.Brew(veil.Ingredients).ShouldBeNull();
        workshop.Brew(new Dictionary<string, int>()).ShouldBeNull();
    }

    /// <summary>The hand holds a usable item, moves on to the next, and empties as things are used.</summary>
    [Test]
    public void KeepsSomethingAtHand()
    {
        workshop.Hand.ShouldBe("healing");
        workshop.HandKind.ShouldBe(QuickKind.Drink);
        satchel.Add("firepot");
        satchel.Add("redleaf", 5);

        workshop.NextHand();
        workshop.Hand.ShouldBe("firepot");
        workshop.HandKind.ShouldBe(QuickKind.Throw);
        workshop.NextHand();
        workshop.Hand.ShouldBe("healing");

        workshop.Consume()!.Effect.ShouldBe(PotionEffect.Heal);
        workshop.Consume();
        workshop.Hand.ShouldBe("firepot");
        workshop.Consume();
        workshop.Hand.ShouldBeNull();
        workshop.HandKind.ShouldBe(QuickKind.None);
        workshop.Consume().ShouldBeNull();
        workshop.NextHand();
    }

    /// <summary>Fallen enemies leave their materials; a dummy leaves none.</summary>
    [Test]
    public void LootsTheFallen()
    {
        workshop.Loot(EnemyKind.Brute)["tusk"].ShouldBe(1);
        satchel.Count("tusk").ShouldBe(1);
        workshop.Loot(EnemyKind.Skeleton);
        satchel.Count("bone").ShouldBe(2);
        workshop.Loot(EnemyKind.Dummy).ShouldBeEmpty();
    }

    /// <summary>A copy of the satchel restores it, and missing parts are tolerated.</summary>
    [Test]
    public void SnapshotsAndRestores()
    {
        satchel.Add("iron", 4);
        satchel.Raise("blade");
        satchel.Discover("veil");
        satchel.Discover("veil");
        SatchelState copy = satchel.Snapshot();
        satchel.Add("iron", 1);

        copy.Items["iron"].ShouldBe(4);
        Satchel other = new();
        int before = other.Revision;
        other.Restore(copy);
        other.Count("iron").ShouldBe(4);
        other.Level("blade").ShouldBe(1);
        other.Discovered("veil").ShouldBeTrue();
        other.Revision.ShouldBeGreaterThan(before);
        other.Restore(new SatchelState { Items = null!, Upgrades = null!, Discovered = null!, Selected = null! });
        other.Count("iron").ShouldBe(0);
    }

    /// <summary>The stall's prices follow standing with the League, a twentieth for each point, within bounds.</summary>
    [Test]
    public void PricesByStandingWithTheLeague()
    {
        Story story = new(satchel);
        Workshop priced = new(satchel, buffs, story) { Book = workshop.Book };
        int full = workshop.Cost("healing");

        priced.Cost("healing").ShouldBe(full);
        story.Shift(Faction.League, 2);
        priced.Cost("healing").ShouldBe((int)MathF.Round(full * 0.9f));
        story.Shift(Faction.League, 5);
        priced.Cost("healing").ShouldBe((int)MathF.Round(full * 0.85f));
        story.Shift(Faction.League, -12);
        priced.Cost("healing").ShouldBe((int)MathF.Round(full * 1.1f));
        priced.Cost("nothing").ShouldBe(0);

        satchel.Earn(100);
        priced.Buy("healing").ShouldBeTrue();
        satchel.Coins.ShouldBe(100 - priced.Cost("healing"));
    }
}
