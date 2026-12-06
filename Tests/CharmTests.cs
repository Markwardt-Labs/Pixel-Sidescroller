namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the owning, wearing and effects of charms.</summary>
internal sealed class CharmTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Charms charms = null!;

    /// <summary>Starts with nothing.</summary>
    [Setup]
    public void Start()
    {
        satchel = new Satchel();
        charms = new Charms(satchel, new Progression(satchel));
    }

    /// <summary>The first slot takes whatever comes along, and putting on another takes the first off.</summary>
    [Test]
    public void WearsOneUntilLevelFive()
    {
        charms.Toggle(Charm.Fang).ShouldBeFalse();

        charms.Grant(Charm.Fang).ShouldBeTrue();
        charms.Grant(Charm.Fang).ShouldBeFalse();
        charms.Grant(Charm.Ember).ShouldBeTrue();
        (charms.Slots, charms.Worn(Charm.Fang), charms.Worn(Charm.Ember), charms.Leech).ShouldBe((1, true, false, 8));

        charms.Toggle(Charm.Ember).ShouldBeTrue();
        (charms.Worn(Charm.Fang), charms.Worn(Charm.Ember), charms.Leech).ShouldBe((false, true, 0));
        charms.Toggle(Charm.Ember).ShouldBeFalse();
        satchel.Worn.ShouldBeEmpty();
    }

    /// <summary>From level 5 two are worn, and a third takes the place of the longest worn.</summary>
    [Test]
    public void WearsTwoFromLevelFive()
    {
        satchel.Train(600);

        charms.Grant(Charm.Wellspring);
        charms.Grant(Charm.Lodestone);
        charms.Grant(Charm.Toadstone);

        charms.Slots.ShouldBe(2);
        satchel.Worn.ShouldBe(["Wellspring", "Lodestone"]);
        charms.Toggle(Charm.Toadstone).ShouldBeTrue();
        satchel.Worn.ShouldBe(["Lodestone", "Toadstone"]);
        charms.Recovery.ShouldBe(1);
    }

    /// <summary>Royal jelly mends a point a second, and only while it is worn.</summary>
    [Test]
    public void MendsWithRoyalJelly()
    {
        charms.Mending.ShouldBe(0);

        charms.Grant(Charm.Jelly);
        charms.Mending.ShouldBe(1);
        charms.Toggle(Charm.Jelly);

        charms.Mending.ShouldBe(0);
        charms.Info(Charm.Jelly).Price.ShouldBe(0);
    }

    /// <summary>What is worn shapes a fight, the ember only once its wearer is badly hurt.</summary>
    [Test]
    public void ShapesAFight()
    {
        satchel.Train(600);
        charms.Grant(Charm.Ember);
        charms.Grant(Charm.Lodestone);

        Boons healthy = charms.Enhance(new Boons { Melee = 2 }, 0.9f);
        Boons hurt = charms.Enhance(new Boons { Melee = 2 }, 0.4f);

        (healthy.Melee, healthy.CoinPull, healthy.PoisonProof).ShouldBe((2, 3, false));
        (hurt.Melee, hurt.Arrows, hurt.Spells).ShouldBe((2.5f, 1.25f, 1.25f));
    }

    /// <summary>Only the charms on sale can be bought, once each, with coins enough.</summary>
    [Test]
    public void SellsSome()
    {
        charms.Buy(Charm.Lodestone).ShouldBeFalse();
        satchel.Earn(100);

        charms.Buy(Charm.Fang).ShouldBeFalse();
        charms.Buy(Charm.Lodestone).ShouldBeTrue();
        charms.Buy(Charm.Lodestone).ShouldBeFalse();

        satchel.Coins.ShouldBe(40);
    }

    /// <summary>What is worn is saved, and a damaged save cannot wear what is not owned or too much.</summary>
    [Test]
    public void SurvivesSaving()
    {
        charms.Grant(Charm.Fang);
        SatchelState saved = satchel.Snapshot();

        Satchel loaded = new();
        loaded.Restore(saved);
        new Charms(loaded, new Progression(loaded)).Worn(Charm.Fang).ShouldBeTrue();

        loaded.Restore(saved with { Worn = ["Nonsense", "7", "Ember", "Fang", "Fang"] });
        Charms restored = new(loaded, new Progression(loaded));
        (restored.Worn(Charm.Fang), restored.Worn(Charm.Ember)).ShouldBe((true, false));
    }

    /// <summary>The satchel lists what is owned to be put on and off, and the stall lists what is still to be had.</summary>
    [Test]
    public async Task IsHandledFromMenus()
    {
        Workshop workshop = new(satchel, new Buffs()) { Book = await Books.Load() };
        charms.Grant(Charm.Fang);
        SatchelMenu bag = new(workshop, satchel, charms);
        ShopMenu stall = new(workshop, satchel, charms, new Equipment(satchel));

        MenuRow fang = bag.Rows.Single(row => row.Label == "Leech Fang");
        (fang.Value, fang.Action).ShouldBe(("worn", "Take off"));
        fang.Choose!().ShouldBe("You take off the Leech Fang.");
        bag.Rows.Single(row => row.Label == "Leech Fang").Action.ShouldBe("Wear");

        stall.Rows.Select(row => row.Label).ShouldContain("Buy Toadstone");
        satchel.Earn(50);
        stall.Rows.Single(row => row.Label == "Buy Toadstone").Choose!().ShouldBe("Bought the Toadstone.");
        stall.Rows.Select(row => row.Label).ShouldNotContain("Buy Toadstone");
    }

    /// <summary>Every charm has a name and a frame in the icons.</summary>
    [Test]
    public void HasArtForEach()
    {
        int icons = GD.Load<Texture2D>("res://Assets/Items/Icons.png").GetWidth() / 18;

        foreach (Charm charm in Enum.GetValues<Charm>())
        {
            charms.Info(charm).Name.ShouldNotBeEmpty();
            charms.Info(charm).Icon.ShouldBeLessThan(icons);
        }
    }

    /// <summary>Each hall's charm does one thing while worn, and the Lantern also brings in more from the fallen.</summary>
    [Test]
    public void ServesTheHalls()
    {
        satchel.Train(1500);
        foreach (Charm charm in new[] { Charm.Seal, Charm.Coin, Charm.Brand, Charm.Lens })
        {
            charms.Info(charm).Price.ShouldBe(0);
        }

        charms.Fortune.ShouldBe(1);
        charms.Grant(Charm.Seal);
        charms.Grant(Charm.Coin);
        Boons struck = charms.Enhance(new Boons(), 1);
        (struck.Taken, struck.CoinPull, charms.Fortune).ShouldBe((0.9f, 2, 1.2f));
        charms.Toggle(Charm.Seal);
        charms.Toggle(Charm.Coin);

        charms.Grant(Charm.Brand);
        charms.Grant(Charm.Lens);
        Boons lit = charms.Enhance(new Boons(), 1);
        Boons kept = charms.Enhance(new Boons { Coating = Coating.Rime }, 1);
        (lit.Coating, kept.Coating).ShouldBe((Coating.Cinder, Coating.Rime));
        lit.Valor.ShouldBeGreaterThan(1);
        lit.SpellCost.ShouldBeLessThan(1);
    }
}
