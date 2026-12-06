namespace Markwardt.PixelSidescroller;

/// <summary>The rules of making, using and trading things: forging, brewing, loot, the market, the item at hand and what it all adds up to.</summary>
internal interface IWorkshop
{
    /// <summary>Gets or sets the items and recipes in force.</summary>
    CraftingBook Book { get; set; }

    /// <summary>Gets the item at hand, or null when nothing usable is carried.</summary>
    string? Hand { get; }

    /// <summary>Gets how the item at hand is used.</summary>
    QuickKind HandKind { get; }

    /// <summary>Gets what forged gear and potions add up to.</summary>
    Boons Boons { get; }

    /// <summary>Puts the next usable item at hand.</summary>
    void NextHand();

    /// <summary>Gets the cost of the next level of an upgrade.</summary>
    /// <param name="upgrade">The upgrade.</param>
    /// <returns>The cost, or null at the top level.</returns>
    IReadOnlyDictionary<string, int>? NextCost(ForgeUpgrade upgrade);

    /// <summary>Forges the next level of an upgrade, if it can be paid for.</summary>
    /// <param name="upgrade">The upgrade.</param>
    /// <returns>Whether it was forged.</returns>
    bool Forge(ForgeUpgrade upgrade);

    /// <summary>Gets whether a recipe is known: brewed before, or written in the book and all it takes come by.</summary>
    /// <param name="recipe">The recipe.</param>
    /// <returns>Whether it is known.</returns>
    bool Knows(BrewRecipe recipe);

    /// <summary>Gets whether an upgrade is known: forged before, or all its first level takes come by.</summary>
    /// <param name="upgrade">The upgrade.</param>
    /// <returns>Whether it is known.</returns>
    bool Knows(ForgeUpgrade upgrade);

    /// <summary>Gets whether every material of a cost has been held at some time.</summary>
    /// <param name="cost">How many of each material.</param>
    /// <returns>Whether all of them have.</returns>
    bool Seen(IReadOnlyDictionary<string, int> cost);

    /// <summary>Boils a mixture. The ingredients are used up whether or not it makes anything.</summary>
    /// <param name="pot">The ingredients and amounts.</param>
    /// <returns>The item made, or null when the mixture makes nothing or the ingredients are not carried.</returns>
    string? Brew(IReadOnlyDictionary<string, int> pot);

    /// <summary>Takes one of the item at hand to be used.</summary>
    /// <returns>What it is, or null when there was none.</returns>
    ItemInfo? Consume();

    /// <summary>Puts what a fallen enemy leaves behind into the satchel.</summary>
    /// <param name="kind">The sort of enemy.</param>
    /// <returns>What was found.</returns>
    IReadOnlyDictionary<string, int> Loot(EnemyKind kind);

    /// <summary>Gets the coins a fallen enemy scatters.</summary>
    /// <param name="kind">The sort of enemy.</param>
    /// <returns>The coins, 0 for none.</returns>
    int Bounty(EnemyKind kind);

    /// <summary>Gets what the market asks for an item, which the League's regard moves.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The price, or 0 when the market does not sell it.</returns>
    int Cost(string item);

    /// <summary>Buys one of an item from the market, if it is sold there and can be paid for.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether it was bought.</returns>
    bool Buy(string item);

    /// <summary>Sells one of an item to the market, if it is wanted there and carried.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether it was sold.</returns>
    bool Sell(string item);
}

/// <inheritdoc cref="IWorkshop" />
internal sealed class Workshop(ISatchel satchel, IBuffs buffs, IStory? story = null) : IWorkshop
{
    private readonly float strength = 1.35f;
    private readonly float stoneskin = 0.6f;

    /// <inheritdoc />
    public CraftingBook Book { get; set; } = new() { Items = new Dictionary<string, ItemInfo>(), Brews = [], Upgrades = [], Drops = new Dictionary<string, IReadOnlyDictionary<string, int>>() };

    /// <inheritdoc />
    public string? Hand
    {
        get
        {
            List<string> usable = Usable();
            return usable.Contains(satchel.Selected) ? satchel.Selected : usable.FirstOrDefault();
        }
    }

    /// <inheritdoc />
    public QuickKind HandKind
        => Hand is not string item ? QuickKind.None : Book.Items[item].Effect is PotionEffect.Fire or PotionEffect.Snare ? QuickKind.Throw : QuickKind.Drink;

    /// <inheritdoc />
    public Boons Boons
    {
        get
        {
            float might = (buffs.Remaining(Buff.Strength) > 0 ? strength : 1) * (1 + Bonus(UpgradeStat.Might));
            return new Boons
            {
                Melee = (1 + Bonus(UpgradeStat.Melee)) * might,
                Arrows = (1 + Bonus(UpgradeStat.Arrows)) * might,
                Spells = (1 + Bonus(UpgradeStat.Spells)) * might,
                Taken = (1 - Bonus(UpgradeStat.Armor)) * (buffs.Remaining(Buff.Stoneskin) > 0 ? stoneskin : 1),
                MountTaken = 1 - Bonus(UpgradeStat.Barding),
                Insulation = Bonus(UpgradeStat.Warmth),
                Leap = 1 + Bonus(UpgradeStat.Spring),
                Valor = 1 + Bonus(UpgradeStat.Valor),
                Veiled = buffs.Remaining(Buff.Veil) > 0,
                Wading = buffs.Remaining(Buff.Wading) > 0,
                Fireproof = buffs.Remaining(Buff.Fireward) > 0,
                Coating = buffs.Remaining(Buff.Cinder) > 0 ? Coating.Cinder : buffs.Remaining(Buff.Rime) > 0 ? Coating.Rime : Coating.None,
            };
        }
    }

    /// <inheritdoc />
    public void NextHand()
    {
        List<string> usable = Usable();
        if (usable.Count > 0)
        {
            satchel.Selected = usable[(usable.IndexOf(Hand!) + 1) % usable.Count];
        }
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, int>? NextCost(ForgeUpgrade upgrade)
        => satchel.Level(upgrade.Id) < upgrade.Costs.Count ? upgrade.Costs[satchel.Level(upgrade.Id)] : null;

    /// <inheritdoc />
    public bool Forge(ForgeUpgrade upgrade)
    {
        if (NextCost(upgrade) is not IReadOnlyDictionary<string, int> cost || !satchel.Spend(cost))
        {
            return false;
        }

        satchel.Raise(upgrade.Id);
        return true;
    }

    /// <inheritdoc />
    public bool Knows(BrewRecipe recipe) => satchel.Discovered(recipe.Result) || (recipe.Known && Seen(recipe.Ingredients));

    /// <inheritdoc />
    public bool Knows(ForgeUpgrade upgrade) => satchel.Level(upgrade.Id) > 0 || Seen(upgrade.Costs[0]);

    /// <inheritdoc />
    public bool Seen(IReadOnlyDictionary<string, int> cost) => cost.Keys.All(satchel.Found);

    /// <inheritdoc />
    public string? Brew(IReadOnlyDictionary<string, int> pot)
    {
        if (pot.Count == 0 || !satchel.Spend(pot))
        {
            return null;
        }

        BrewRecipe? recipe = Book.Brews.FirstOrDefault(brew => brew.Ingredients.Count == pot.Count && brew.Ingredients.All(pair => pot.GetValueOrDefault(pair.Key) == pair.Value));
        if (recipe is null)
        {
            return null;
        }

        satchel.Discover(recipe.Result);
        satchel.Add(recipe.Result);
        return recipe.Result;
    }

    /// <inheritdoc />
    public ItemInfo? Consume()
    {
        if (Hand is not string item)
        {
            return null;
        }

        satchel.Selected = item;
        satchel.Add(item, -1);
        return Book.Items[item];
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, int> Loot(EnemyKind kind)
    {
        IReadOnlyDictionary<string, int> found = Book.Drops.GetValueOrDefault(kind.ToString()) ?? new Dictionary<string, int>();
        foreach ((string item, int amount) in found)
        {
            satchel.Add(item, amount);
        }

        return found;
    }

    /// <inheritdoc />
    public int Bounty(EnemyKind kind) => Book.Bounties.GetValueOrDefault(kind.ToString());

    /// <inheritdoc />
    public int Cost(string item)
        => Book.Market.Stock.TryGetValue(item, out int price)
            ? Math.Max((int)MathF.Round(price * (1 - (0.05f * Math.Clamp(story?.Standing(Faction.League) ?? 0, -2, 3)))), 1)
            : 0;

    /// <inheritdoc />
    public bool Buy(string item)
    {
        if (!Book.Market.Stock.ContainsKey(item) || !satchel.Pay(Cost(item)))
        {
            return false;
        }

        satchel.Add(item);
        return true;
    }

    /// <inheritdoc />
    public bool Sell(string item)
    {
        if (!Book.Market.Wanted.TryGetValue(item, out int price) || !satchel.Spend(new Dictionary<string, int> { [item] = 1 }))
        {
            return false;
        }

        satchel.Earn(price);
        return true;
    }

    private List<string> Usable() => [.. Book.Items.Where(pair => pair.Value.Effect != PotionEffect.None && satchel.Count(pair.Key) > 0).Select(pair => pair.Key)];

    private float Bonus(UpgradeStat stat) => Book.Upgrades.Where(upgrade => upgrade.Stat == stat).Sum(upgrade => upgrade.Step * satchel.Level(upgrade.Id));
}
