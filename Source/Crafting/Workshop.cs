namespace Markwardt.PixelSidescroller;

/// <summary>The rules of making and using things: forging, brewing, loot, the item at hand and what it all adds up to.</summary>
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

    /// <summary>Gets whether a recipe is written in the book.</summary>
    /// <param name="recipe">The recipe.</param>
    /// <returns>Whether it is known.</returns>
    bool Knows(BrewRecipe recipe);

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
}

/// <inheritdoc cref="IWorkshop" />
internal sealed class Workshop(ISatchel satchel, IBuffs buffs) : IWorkshop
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
        => Hand is not string item ? QuickKind.None : Book.Items[item].Effect == PotionEffect.Fire ? QuickKind.Throw : QuickKind.Drink;

    /// <inheritdoc />
    public Boons Boons
    {
        get
        {
            float might = buffs.Remaining(Buff.Strength) > 0 ? strength : 1;
            return new Boons
            {
                Melee = (1 + Bonus(UpgradeStat.Melee)) * might,
                Arrows = (1 + Bonus(UpgradeStat.Arrows)) * might,
                Spells = (1 + Bonus(UpgradeStat.Spells)) * might,
                Taken = (1 - Bonus(UpgradeStat.Armor)) * (buffs.Remaining(Buff.Stoneskin) > 0 ? stoneskin : 1),
                MountTaken = 1 - Bonus(UpgradeStat.Barding),
                Veiled = buffs.Remaining(Buff.Veil) > 0,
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
    public bool Knows(BrewRecipe recipe) => recipe.Known || satchel.Discovered(recipe.Result);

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

    private List<string> Usable() => [.. Book.Items.Where(pair => pair.Value.Effect != PotionEffect.None && satchel.Count(pair.Key) > 0).Select(pair => pair.Key)];

    private float Bonus(UpgradeStat stat) => Book.Upgrades.Where(upgrade => upgrade.Stat == stat).Sum(upgrade => upgrade.Step * satchel.Level(upgrade.Id));
}
