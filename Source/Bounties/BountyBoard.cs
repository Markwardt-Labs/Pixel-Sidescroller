namespace Markwardt.PixelSidescroller;

/// <summary>The rules of the bounty board: one contract in hand at a time, paid on return, with charms along the way.</summary>
internal interface IBountyBoard
{
    /// <summary>Gets the contracts posted.</summary>
    IReadOnlyList<Contract> Contracts { get; }

    /// <summary>Gets those on the board just now: nothing is posted for a country that has not been seen.</summary>
    IReadOnlyList<Contract> Posted { get; }

    /// <summary>Gets the contract in hand, or null.</summary>
    Contract? Active { get; }

    /// <summary>Gets how many have fallen towards the contract in hand.</summary>
    int Progress { get; }

    /// <summary>Gets whether the contract in hand is ready to be claimed.</summary>
    bool Filled { get; }

    /// <summary>Gets how many contracts have ever been claimed.</summary>
    int Claimed { get; }

    /// <summary>Takes a contract, if none is in hand.</summary>
    /// <param name="contract">The contract.</param>
    /// <returns>Whether it was taken.</returns>
    bool Take(Contract contract);

    /// <summary>Drops the contract in hand, and what was counted towards it.</summary>
    void GiveUp();

    /// <summary>Counts a fallen enemy.</summary>
    /// <param name="kind">The sort of enemy.</param>
    /// <returns>Whether it was the one that filled the contract in hand.</returns>
    bool Record(EnemyKind kind);

    /// <summary>Claims the contract in hand, once filled.</summary>
    /// <returns>What was paid, in words, or null when there was nothing to claim.</returns>
    string? Claim();
}

/// <inheritdoc cref="IBountyBoard" />
internal sealed class BountyBoard(ISatchel satchel, ICharms charms) : IBountyBoard
{
    private readonly string claims = "bounties";
    private readonly (Charm Charm, int At)[] milestones = [(Charm.Wellspring, 1), (Charm.Fang, 3), (Charm.Ember, 5)];

    /// <inheritdoc />
    public IReadOnlyList<Contract> Contracts { get; } =
    [
        new() { Id = "bones", Name = "Rattling bones", Target = EnemyKind.Skeleton, Count = 4, Goal = "Skeletons", Summary = "The dead walk the Wilds again.", Coins = 40, Experience = 60 },
        new() { Id = "highwaymen", Name = "Highwaymen", Target = EnemyKind.Bandit, Count = 3, Goal = "Bandits", Summary = "Bandit archers have been robbing the east road.", Coins = 45, Experience = 60 },
        new() { Id = "weeding", Name = "Weeding", Target = EnemyKind.Briar, Count = 3, Goal = "Briars", Summary = "Spitting briars have taken root in the Wilds.", Coins = 35, Experience = 50 },
        new() { Id = "ooze", Name = "Slime clearing", Target = EnemyKind.Slime, Count = 5, Goal = "Slimes", Summary = "The cave is thick with slimes.", Coins = 30, Experience = 45 },
        new() { Id = "shells", Name = "Hard shells", Target = EnemyKind.Shellback, Count = 2, Goal = "Shellbacks", Summary = "Beetles are chewing the cave props.", Coins = 45, Experience = 60 },
        new() { Id = "cobwebs", Name = "Cobwebs", Target = EnemyKind.Spider, Count = 3, Goal = "Cave spiders", Summary = "Spiders are dropping on the miners.", Coins = 45, Experience = 60 },
        new() { Id = "wings", Name = "Night wings", Target = EnemyKind.Bat, Count = 4, Goal = "Great bats", Summary = "Something in the Barrow is breeding great bats.", Coins = 40, Experience = 55 },
        new() { Id = "stones", Name = "Walking stones", Target = EnemyKind.Golem, Count = 2, Goal = "Stone golems", Summary = "Boulders have got up and walked, in the Wilds and the Barrow.", Coins = 60, Experience = 80 },
        new() { Id = "embers", Name = "Live coals", Target = EnemyKind.EmberSlime, Count = 2, Goal = "Ember slimes", Summary = "Something hot is creeping about the cave and the Barrow.", Coins = 45, Experience = 60 },
        new() { Id = "wolfpack", Name = "Wolf pack", Target = EnemyKind.FrostWolf, Count = 4, Goal = "Frost wolves", Summary = "White wolves are harrying the pass west of the village.", Coins = 55, Experience = 75 },
        new() { Id = "snowfight", Name = "Snowball fight", Target = EnemyKind.Imp, Count = 3, Goal = "Snow imps", Summary = "Something in the pass pelts every traveller.", Coins = 40, Experience = 55 },
        new() { Id = "shieldwall", Name = "Shield wall", Target = EnemyKind.Shieldbearer, Count = 2, Goal = "Shieldbearers", Summary = "The old guard has taken up its shields, in the Wilds and the Barrow.", Coins = 55, Experience = 75 },
        new() { Id = "toadpool", Name = "Too many toads", Target = EnemyKind.Toad, Count = 4, Goal = "Mire toads", Summary = "The eel traps are coming up empty. The toads of the Mirefen are why.", Coins = 45, Experience = 60 },
        new() { Id = "restless", Name = "Restless water", Target = EnemyKind.Drowned, Count = 3, Goal = "Drowned", Summary = "Things stand up out of the bog and walk.", Coins = 55, Experience = 75 },
        new() { Id = "powder", Name = "Powder monkeys", Target = EnemyKind.Sapper, Count = 3, Goal = "Goblin sappers", Summary = "Goblins are blowing holes in the Windspire.", Coins = 55, Experience = 75 },
        new() { Id = "coalpack", Name = "Coal pack", Target = EnemyKind.CinderHound, Count = 4, Goal = "Cinder hounds", Summary = "Red hounds are coming down the road out of the east.", Coins = 60, Experience = 80, Country = Location.Ashlands },
        new() { Id = "pyres", Name = "Small fires", Target = EnemyKind.PyreImp, Count = 3, Goal = "Pyre imps", Summary = "Something in the Ashlands throws coals at anyone passing.", Coins = 55, Experience = 70, Country = Location.Ashlands },
        new() { Id = "icerunners", Name = "Ice runners", Target = EnemyKind.FrostWolf, Count = 5, Goal = "Frost wolves", Summary = "Wolf packs run the Icefall in daylight.", Coins = 65, Experience = 85, Country = Location.Icefall },
        new() { Id = "ebbtide", Name = "Ebb tide", Target = EnemyKind.Drowned, Count = 4, Goal = "Drowned", Summary = "The drowned stand up on the Coast with every low tide.", Coins = 65, Experience = 85, Country = Location.Coast },
        new() { Id = "moltenpools", Name = "Molten pools", Target = EnemyKind.EmberSlime, Count = 3, Goal = "Ember slimes", Summary = "Slimes of live glass crawl the Glasslands.", Coins = 60, Experience = 80, Country = Location.Glasslands },
        new() { Id = "biggame", Name = "Big game", Target = EnemyKind.Brute, Count = 1, Goal = "Brute", Summary = "An orc holds the old ruins.", Coins = 55, Experience = 70 },
    ];

    /// <inheritdoc />
    public IReadOnlyList<Contract> Posted => [.. Contracts.Where(contract => contract.Country is not Location country || satchel.Visited(country.ToString()))];

    /// <inheritdoc />
    public Contract? Active => Contracts.FirstOrDefault(contract => satchel.Tracked(Key(contract)) is not null);

    /// <inheritdoc />
    public int Progress => Active is Contract contract ? Math.Min(satchel.Tracked(Key(contract)) ?? 0, contract.Count) : 0;

    /// <inheritdoc />
    public bool Filled => Active is Contract contract && Progress >= contract.Count;

    /// <inheritdoc />
    public int Claimed => satchel.Level(claims);

    /// <inheritdoc />
    public bool Take(Contract contract)
    {
        if (Active is not null)
        {
            return false;
        }

        satchel.Track(Key(contract), 0);
        return true;
    }

    /// <inheritdoc />
    public void GiveUp()
    {
        if (Active is Contract contract)
        {
            satchel.Untrack(Key(contract));
        }
    }

    /// <inheritdoc />
    public bool Record(EnemyKind kind)
    {
        if (Active is not Contract contract || contract.Target != kind || Filled)
        {
            return false;
        }

        satchel.Track(Key(contract), Progress + 1);
        return Filled;
    }

    /// <inheritdoc />
    public string? Claim()
    {
        if (!Filled || Active is not Contract contract)
        {
            return null;
        }

        satchel.Untrack(Key(contract));
        satchel.Raise(claims);
        satchel.Earn(contract.Coins);
        satchel.Train(contract.Experience);
        string paid = $"{contract.Coins} coins and {contract.Experience} XP";
        foreach ((Charm charm, int at) in milestones)
        {
            if (Claimed >= at && charms.Grant(charm))
            {
                return $"Paid {paid}, and the {charms.Info(charm).Name}!";
            }
        }

        return $"Paid {paid}.";
    }

    private string Key(Contract contract) => $"bounty:{contract.Id}";
}
