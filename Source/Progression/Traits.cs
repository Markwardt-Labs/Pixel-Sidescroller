namespace Markwardt.PixelSidescroller;

/// <summary>The trait trees: what can be trained, what has been, and what the trained ones add to.</summary>
internal interface ITraits
{
    /// <summary>Gets the trait points not spent.</summary>
    int Points { get; }

    /// <summary>Gets what traits add to the most health, stamina and mana.</summary>
    float Vigor { get; }

    /// <summary>Gets what traits multiply the recovery of stamina and mana by.</summary>
    float Haste { get; }

    /// <summary>Gets the traits of a path, in the order of its tree.</summary>
    /// <param name="path">The path.</param>
    /// <returns>Its traits.</returns>
    IReadOnlyList<Trait> Of(TraitPath path);

    /// <summary>Gets what is said of a trait.</summary>
    /// <param name="trait">The trait.</param>
    /// <returns>Its description and place.</returns>
    TraitInfo Info(Trait trait);

    /// <summary>Gets whether a trait has been discovered. A trained one always has.</summary>
    /// <param name="trait">The trait.</param>
    /// <returns>Whether it has.</returns>
    bool Known(Trait trait);

    /// <summary>Discovers a trait, so that it can be seen and trained.</summary>
    /// <param name="trait">The trait.</param>
    /// <returns>Whether it was new.</returns>
    bool Learn(Trait trait);

    /// <summary>Gets the trait beating a boss teaches.</summary>
    /// <param name="boss">The sort of enemy.</param>
    /// <returns>The trait, or null when there is nothing to learn from it.</returns>
    Trait? From(EnemyKind boss);

    /// <summary>Gets whether a trait is trained.</summary>
    /// <param name="trait">The trait.</param>
    /// <returns>Whether it is.</returns>
    bool Trained(Trait trait);

    /// <summary>Gets whether a trait could be trained now: it is known and not trained already, what it needs is, and the points are there.</summary>
    /// <param name="trait">The trait.</param>
    /// <returns>Whether it could.</returns>
    bool CanTrain(Trait trait);

    /// <summary>Trains a trait, spending its points.</summary>
    /// <param name="trait">The trait.</param>
    /// <returns>Whether it was trained.</returns>
    bool Train(Trait trait);

    /// <summary>Gets the trained traits that stand on a trait, directly or through others.</summary>
    /// <param name="trait">The trait.</param>
    /// <returns>What would be given up along with it.</returns>
    IReadOnlyList<Trait> Dependents(Trait trait);

    /// <summary>Gives up a trait and whatever stands on it, returning their points.</summary>
    /// <param name="trait">The trait.</param>
    /// <returns>Whether it had been trained.</returns>
    bool Untrain(Trait trait);

    /// <summary>
    /// Gets the trained traits that count while fighting a certain way. A fighting path counts only in its own way, and
    /// the others always.
    /// </summary>
    /// <param name="style">The way of fighting.</param>
    /// <returns>The traits.</returns>
    TraitSet Active(PlayStyle style);

    /// <summary>Adds what traits do for a fight.</summary>
    /// <param name="boons">What gear and potions already do.</param>
    /// <param name="style">The way of fighting.</param>
    /// <returns>Both together.</returns>
    Boons Enhance(Boons boons, PlayStyle style);

    /// <summary>Gets the coins found where a fallen enemy would scatter some.</summary>
    /// <param name="coins">The coins without any trait.</param>
    /// <returns>The coins with it.</returns>
    int Fortunate(int coins);

    /// <summary>Gets what an item does in this player's hands.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The item as it will act.</returns>
    ItemInfo Brewed(ItemInfo item);
}

/// <inheritdoc cref="ITraits" />
internal sealed class Traits(ISatchel satchel, IProgression progression) : ITraits
{
    private readonly int perPath = 6;
    private readonly int[] tiers = [1, 2, 3, 2, 3, 4];
    private readonly int[] branches = [0, -1, -1, 1, 1, 0];
    private readonly int[] costs = [1, 1, 2, 3];
    private readonly int[][] below = [[], [0], [1], [0], [3], [2, 4]];
    private readonly float mightBonus = 0.1f;
    private readonly float paragonMight = 1.1f;
    private readonly float vigor = 20;
    private readonly float renewal = 1.3f;
    private readonly float warding = 0.9f;
    private readonly float horsemanship = 0.85f;
    private readonly float warBeast = 0.8f;
    private readonly float fortune = 1.5f;
    private readonly float alchemy = 1.4f;
    private readonly Dictionary<EnemyKind, Trait> bosses = new()
    {
        [EnemyKind.SlimeQueen] = Trait.ManaWard,
        [EnemyKind.BarrowKing] = Trait.LastStand,
        [EnemyKind.Troll] = Trait.ArrowStorm,
        [EnemyKind.Gulper] = Trait.Shadowstep,
        [EnemyKind.Warden] = Trait.WarBeast,
    };
    private readonly Dictionary<Trait, (string Name, string Description)> words = new()
    {
        [Trait.HeavyHands] = ("Heavy Hands", "Melee blows hurt 10% more."),
        [Trait.ShieldArm] = ("Shield Arm", "Blocking costs 40% less stamina."),
        [Trait.KeenGuard] = ("Keen Guard", "The moment to parry is longer, and an attack made right after one is half as strong again."),
        [Trait.Sunder] = ("Sunder", "The heavy blow costs a third less stamina and hurts 25% more."),
        [Trait.Whirlwind] = ("Whirlwind", "Combo finishers and sprinting lunges strike behind you as well."),
        [Trait.LastStand] = ("Last Stand", "A blow that would defeat you leaves you with a quarter of your health instead, once every 90 seconds."),
        [Trait.ArcaneStudy] = ("Arcane Study", "Spells hurt 10% more."),
        [Trait.Wildfire] = ("Wildfire", "Firebolts burst more than twice as wide."),
        [Trait.ChainLightning] = ("Chain Lightning", "Lightning leaps on to a second foe nearby for half the harm."),
        [Trait.ClearMind] = ("Clear Mind", "Spells cost a quarter less mana."),
        [Trait.DeepWinter] = ("Deep Winter", "The frost nova reaches 40% further and is ready again in 3.5 seconds, not 5."),
        [Trait.ManaWard] = ("Mana Ward", "While you have mana, it takes 40% of every blow in place of your health."),
        [Trait.SteadyAim] = ("Steady Aim", "Arrows hurt 10% more."),
        [Trait.QuickDraw] = ("Quick Draw", "The bow reaches full draw in half a second, not 0.8."),
        [Trait.PiercingArrows] = ("Piercing Arrows", "A fully drawn arrow passes through up to two foes and on to a third."),
        [Trait.Fletcher] = ("Fletcher", "Shots, fan shots and volleys cost half the stamina."),
        [Trait.WideFan] = ("Wide Fan", "The fan shot looses five arrows, not three."),
        [Trait.ArrowStorm] = ("Arrow Storm", "A volley drops 22 arrows, not 14, and is ready again in 5 seconds, not 7."),
        [Trait.LightFeet] = ("Light Feet", "You creep much faster while crouched."),
        [Trait.Ambusher] = ("Ambusher", "Sneak attacks do six times the harm, not four."),
        [Trait.Assassin] = ("Assassin", "An execution fells a brute outright and takes 30% of a boss, not 20%."),
        [Trait.Cutthroat] = ("Cutthroat", "Backstabs do two and a half times the harm, not one and a half."),
        [Trait.SmokeMaster] = ("Smoke Master", "A smoke bomb hides you twice as long and is ready again in 6 seconds, not 10."),
        [Trait.Shadowstep] = ("Shadowstep", "A dodge hides you for a moment, and nearby foes lose track of you."),
        [Trait.Horsemanship] = ("Horsemanship", "Your mount takes 15% less harm."),
        [Trait.LongWind] = ("Long Wind", "Galloping and your mount's attack use 35% less wind."),
        [Trait.ThunderCharge] = ("Thunder Charge", "Charging blows and trampling hurt 50% more."),
        [Trait.SureSeat] = ("Sure Seat", "Heavy blows and broken guards no longer throw you from the saddle."),
        [Trait.LoyalBeast] = ("Loyal Beast", "A mount that bolts returns in 8 seconds, not 20."),
        [Trait.WarBeast] = ("War Beast", "Your mount's attack hurts 50% more, and it takes a further 20% less harm."),
        [Trait.Vigor] = ("Vigor", "Adds 20 to your most health, stamina and mana."),
        [Trait.Warding] = ("Warding", "Foes hurt you 10% less."),
        [Trait.Renewal] = ("Renewal", "Stamina and mana come back 30% faster."),
        [Trait.Fortune] = ("Fortune", "Foes scatter 50% more coins."),
        [Trait.Alchemy] = ("Alchemy", "Potions and flasks are 40% stronger and longer lasting."),
        [Trait.Paragon] = ("Paragon", "Adds a further 20 to your most health, stamina and mana, and all you do hurts 10% more."),
    };

    /// <inheritdoc />
    public int Points => progression.TraitPoints - Held().Sum(trait => Info(trait).Cost);

    /// <inheritdoc />
    public float Vigor => (Trained(Trait.Vigor) ? vigor : 0) + (Trained(Trait.Paragon) ? vigor : 0);

    /// <inheritdoc />
    public float Haste => Trained(Trait.Renewal) ? renewal : 1;

    /// <inheritdoc />
    public IReadOnlyList<Trait> Of(TraitPath path) => [.. Enumerable.Range((int)path * perPath, perPath).Select(number => (Trait)number)];

    /// <inheritdoc />
    public TraitInfo Info(Trait trait)
    {
        int place = (int)trait % perPath;
        int root = (int)trait - place;
        return new TraitInfo
        {
            Name = words[trait].Name,
            Description = words[trait].Description,
            Path = (TraitPath)((int)trait / perPath),
            Tier = tiers[place],
            Branch = branches[place],
            Cost = costs[tiers[place] - 1],
            Requires = [.. below[place].Select(other => (Trait)(root + other))],
        };
    }

    /// <inheritdoc />
    public bool Known(Trait trait) => satchel.Learned.Contains(trait.ToString()) || Trained(trait);

    /// <inheritdoc />
    public bool Learn(Trait trait)
    {
        if (Known(trait))
        {
            return false;
        }

        satchel.Learn(trait.ToString());
        return true;
    }

    /// <inheritdoc />
    public Trait? From(EnemyKind boss) => bosses.TryGetValue(boss, out Trait trait) ? trait : null;

    /// <inheritdoc />
    public bool Trained(Trait trait) => Held().Contains(trait);

    /// <inheritdoc />
    public bool CanTrain(Trait trait) => Known(trait) && !Trained(trait) && Info(trait).Requires.All(Trained) && Info(trait).Cost <= Points;

    /// <inheritdoc />
    public bool Train(Trait trait)
    {
        if (!CanTrain(trait))
        {
            return false;
        }

        satchel.Traits = [.. Held().Append(trait).Select(held => held.ToString())];
        return true;
    }

    /// <inheritdoc />
    public IReadOnlyList<Trait> Dependents(Trait trait)
    {
        // Held in the order trained, so whatever a trait stands on comes before it.
        List<Trait> fallen = [trait];
        fallen.AddRange(Held().Where(held => held != trait && Info(held).Requires.Any(fallen.Contains)));
        return [.. fallen.Skip(1)];
    }

    /// <inheritdoc />
    public bool Untrain(Trait trait)
    {
        if (!Trained(trait))
        {
            return false;
        }

        IReadOnlyList<Trait> dependents = Dependents(trait);

        // Given up is not forgotten, even by a save from before discovery was recorded.
        foreach (Trait given in dependents.Append(trait))
        {
            satchel.Learn(given.ToString());
        }

        satchel.Traits = [.. Held().Where(held => held != trait && !dependents.Contains(held)).Select(held => held.ToString())];
        return true;
    }

    /// <inheritdoc />
    public TraitSet Active(PlayStyle style)
        => TraitSet.Of(Held().Where(trait => Info(trait).Path is TraitPath.Rider or TraitPath.Wayfarer || Info(trait).Path == (TraitPath)style));

    /// <inheritdoc />
    public Boons Enhance(Boons boons, PlayStyle style)
    {
        TraitSet active = Active(style);
        float all = active.Has(Trait.Paragon) ? paragonMight : 1;
        return boons with
        {
            Melee = boons.Melee * all * (active.Has(Trait.HeavyHands) ? 1 + mightBonus : 1),
            Arrows = boons.Arrows * all * (active.Has(Trait.SteadyAim) ? 1 + mightBonus : 1),
            Spells = boons.Spells * all * (active.Has(Trait.ArcaneStudy) ? 1 + mightBonus : 1),
            Taken = boons.Taken * (active.Has(Trait.Warding) ? warding : 1),
            MountTaken = boons.MountTaken * (active.Has(Trait.Horsemanship) ? horsemanship : 1) * (active.Has(Trait.WarBeast) ? warBeast : 1),
            Traits = active,
        };
    }

    /// <inheritdoc />
    public int Fortunate(int coins) => Trained(Trait.Fortune) ? (int)MathF.Round(coins * fortune) : coins;

    /// <inheritdoc />
    public ItemInfo Brewed(ItemInfo item)
    {
        float potency = Trained(Trait.Alchemy) ? alchemy : 1;
        return item with { Amount = item.Amount * potency, Seconds = item.Seconds * potency };
    }

    // A saved file may name what is not a trait, what stands on nothing, or more than the points pay for.
    private List<Trait> Held()
    {
        List<Trait> held = [];
        int left = progression.TraitPoints;
        foreach (string name in satchel.Traits)
        {
            if (Enum.TryParse(name, out Trait trait) && Enum.IsDefined(trait) && !held.Contains(trait) && Info(trait) is TraitInfo info
                && info.Requires.All(held.Contains) && info.Cost <= left)
            {
                held.Add(trait);
                left -= info.Cost;
            }
        }

        return held;
    }
}
