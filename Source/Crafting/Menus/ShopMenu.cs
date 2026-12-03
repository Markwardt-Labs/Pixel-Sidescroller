namespace Markwardt.PixelSidescroller;

/// <summary>The market stall: what can be bought there, then what is carried that it will pay for.</summary>
internal interface IShopMenu : IMenu;

/// <inheritdoc cref="IShopMenu" />
internal sealed class ShopMenu(IWorkshop workshop, ISatchel satchel, ICharms charms) : MenuBase, IShopMenu
{
    /// <inheritdoc />
    public override string Title => "Market stall";

    /// <inheritdoc />
    public override string Header => $"You have {Coins(satchel.Coins)}.";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows
        =>
        [
            .. workshop.Book.Market.Stock.Select(pair => Purchase(pair.Key, pair.Value)),
            .. Enum.GetValues<Charm>().Where(charm => charms.Info(charm).Price > 0 && !charms.Owned(charm)).Select(Relic),
            .. workshop.Book.Market.Wanted.Where(pair => satchel.Count(pair.Key) > 0).Select(pair => Sale(pair.Key, pair.Value)),
            new MenuRow { Label = "Close", Action = "Close" },
        ];

    private MenuRow Purchase(string id, int price)
    {
        ItemInfo info = workshop.Book.Items[id];
        return new MenuRow
        {
            Label = $"Buy {info.Name}",
            Value = $"{price} c",
            Icon = info.Icon,
            Detail = $"{info.Description}\n\nCosts {Coins(price)}. You carry {satchel.Count(id)}.",
            Action = "Buy",
            Sound = satchel.Coins >= price ? Sound.Coin : Sound.MenuMove,
            Choose = () => workshop.Buy(id) ? $"Bought {info.Name}." : "You haven't the coins.",
        };
    }

    private MenuRow Relic(Charm charm)
    {
        CharmInfo info = charms.Info(charm);
        return new MenuRow
        {
            Label = $"Buy {info.Name}",
            Value = $"{info.Price} c",
            Icon = info.Icon,
            Detail = $"A charm, worn from the satchel. {info.Description}\n\nCosts {Coins(info.Price)}.",
            Action = "Buy",
            Sound = satchel.Coins >= info.Price ? Sound.Coin : Sound.MenuMove,
            Choose = () => charms.Buy(charm) ? $"Bought the {info.Name}." : "You haven't the coins.",
        };
    }

    private MenuRow Sale(string id, int price)
    {
        ItemInfo info = workshop.Book.Items[id];
        return new MenuRow
        {
            Label = $"Sell {info.Name}",
            Value = $"+{price} c (x{satchel.Count(id)})",
            Icon = info.Icon,
            Detail = $"{info.Description}\n\nThe stall pays {Coins(price)} for each. You carry {satchel.Count(id)}.",
            Action = "Sell one",
            Sound = Sound.Coin,
            Choose = () => workshop.Sell(id) ? $"Sold {info.Name}." : string.Empty,
        };
    }

    private string Coins(int count) => count == 1 ? "1 coin" : $"{count} coins";
}
