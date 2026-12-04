namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks coins, what has been looted and dealings at the market stall.</summary>
internal sealed class TradeTests(Node testScene) : TestClass(testScene)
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

    /// <summary>Coins and emptied chests are counted, spent only when there are enough, and saved.</summary>
    [Test]
    public void KeepsCoinsAndLoot()
    {
        satchel.Earn(10);
        satchel.Pay(11).ShouldBeFalse();
        satchel.Pay(4).ShouldBeTrue();
        satchel.Coins.ShouldBe(6);
        satchel.Looted("one").ShouldBeFalse();
        satchel.Loot("one");
        satchel.Loot("one");

        Satchel restored = new();
        restored.Restore(satchel.Snapshot());

        restored.Coins.ShouldBe(6);
        restored.Looted("one").ShouldBeTrue();
        restored.Snapshot().Looted.ShouldBe(["one"]);
    }

    /// <summary>The stall sells what it stocks to those who can pay, and pays for what it wants.</summary>
    [Test]
    public void BuysAndSells()
    {
        int price = workshop.Book.Market.Stock["firepot"];
        int held = satchel.Count("firepot");
        workshop.Buy("firepot").ShouldBeFalse();
        satchel.Earn(price);
        workshop.Buy("crystal").ShouldBeFalse();
        workshop.Buy("firepot").ShouldBeTrue();
        satchel.Coins.ShouldBe(0);
        satchel.Count("firepot").ShouldBe(held + 1);

        workshop.Sell("tusk").ShouldBeFalse();
        satchel.Add("tusk");
        workshop.Sell("tusk").ShouldBeTrue();
        satchel.Coins.ShouldBe(workshop.Book.Market.Wanted["tusk"]);
        workshop.Sell("firepot").ShouldBeFalse();
    }

    /// <summary>Everything traded is a real item, nothing can be resold at a profit, and every fighting enemy pays.</summary>
    [Test]
    public void PricesSensibly()
    {
        Market market = workshop.Book.Market;
        foreach ((string item, int price) in market.Stock.Concat(market.Wanted))
        {
            workshop.Book.Items.ContainsKey(item).ShouldBeTrue(item);
            price.ShouldBeGreaterThan(0, item);
        }

        foreach ((string item, int price) in market.Stock)
        {
            market.Wanted.GetValueOrDefault(item).ShouldBeLessThan(price, item);
        }

        foreach (EnemyKind kind in Enum.GetValues<EnemyKind>().Where(kind => kind != EnemyKind.Dummy))
        {
            workshop.Bounty(kind).ShouldBeGreaterThan(0, kind.ToString());
        }

        workshop.Bounty(EnemyKind.Dummy).ShouldBe(0);
    }

    /// <summary>The stall lists wares to buy and only what is carried to sell, and says when a purse falls short.</summary>
    [Test]
    public void ListsWaresAtTheStall()
    {
        Equipment equipment = new(satchel);
        ShopMenu menu = new(workshop, satchel, new Charms(satchel, new Progression(satchel)), equipment);
        satchel.Add("bone", 2);
        menu.Open();
        menu.Header.ShouldBe("You have 0 coins.");
        menu.Rows.Count(row => row.Label.StartsWith("Buy ", StringComparison.Ordinal)).ShouldBe(workshop.Book.Market.Stock.Count + 2 + equipment.Pieces.Count(piece => equipment.Info(piece).Price > 0));
        string bone = $"Sell {workshop.Book.Items["bone"].Name}";
        menu.Rows.ShouldContain(row => row.Label == bone);
        menu.Rows.ShouldNotContain(row => row.Label == $"Sell {workshop.Book.Items["tusk"].Name}");

        menu.Select(0);
        menu.Accept().ShouldBeTrue();
        menu.Status.ShouldBe("You haven't the coins.");

        menu.Select(menu.Rows.ToList().FindIndex(row => row.Label == bone));
        menu.Accept();
        menu.Header.ShouldBe($"You have {workshop.Book.Market.Wanted["bone"]} coins.");
        satchel.Earn(100);
        menu.Select(0);
        menu.Accept();
        menu.Status.ShouldStartWith("Bought ");

        menu.Select(menu.Rows.Count - 1);
        menu.Accept().ShouldBeFalse();
    }
}
