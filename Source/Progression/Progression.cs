namespace Markwardt.PixelSidescroller;

/// <summary>What experience adds up to: levels, the talents bought with them and what those talents do.</summary>
internal interface IProgression
{
    /// <summary>Gets all the experience ever earned.</summary>
    int Experience { get; }

    /// <summary>Gets the level reached, starting at 1.</summary>
    int Level { get; }

    /// <summary>Gets the experience earned towards the next level.</summary>
    int Into { get; }

    /// <summary>Gets the experience the next level takes from the start of this one, or 0 at the top level.</summary>
    int Needed { get; }

    /// <summary>Gets the talent points not yet spent.</summary>
    int Points { get; }

    /// <summary>Gets the most ranks a talent can have.</summary>
    int Ranks { get; }

    /// <summary>Gets what talents add to the most health, stamina and mana.</summary>
    float Vigor { get; }

    /// <summary>Gets the rank held in a talent.</summary>
    /// <param name="talent">The talent.</param>
    /// <returns>The rank, 0 when never taken.</returns>
    int Rank(Talent talent);

    /// <summary>Spends a point on the next rank of a talent.</summary>
    /// <param name="talent">The talent.</param>
    /// <returns>Whether there was a point and a rank to take.</returns>
    bool Learn(Talent talent);

    /// <summary>Earns what a fallen enemy is worth.</summary>
    /// <param name="kind">The sort of enemy.</param>
    /// <returns>The experience earned.</returns>
    int Defeated(EnemyKind kind);

    /// <summary>Earns what finishing a quest is worth.</summary>
    /// <returns>The experience earned.</returns>
    int Completed();

    /// <summary>Adds what talents do for a fight.</summary>
    /// <param name="boons">What gear and potions already do.</param>
    /// <returns>Both together.</returns>
    Boons Enhance(Boons boons);

    /// <summary>Gets the coins found where a fallen enemy would scatter some.</summary>
    /// <param name="coins">The coins without any talent.</param>
    /// <returns>The coins with it.</returns>
    int Fortunate(int coins);

    /// <summary>Gets what an item does in this player's hands.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The item as it will act.</returns>
    ItemInfo Brewed(ItemInfo item);
}

/// <inheritdoc cref="IProgression" />
internal sealed class Progression(ISatchel satchel) : IProgression
{
    private readonly int topLevel = 12;
    private readonly int step = 30;
    private readonly int questWorth = 80;
    private readonly float vigorPerRank = 10;
    private readonly float mightPerRank = 0.08f;
    private readonly float wardingPerRank = 0.07f;
    private readonly float fortunePerRank = 0.25f;
    private readonly float alchemyPerRank = 0.2f;
    private readonly Dictionary<EnemyKind, int> worth = new()
    {
        [EnemyKind.Skeleton] = 20,
        [EnemyKind.Bandit] = 25,
        [EnemyKind.Brute] = 60,
        [EnemyKind.Bat] = 10,
        [EnemyKind.Slime] = 12,
        [EnemyKind.Briar] = 18,
        [EnemyKind.Shellback] = 28,
        [EnemyKind.Mimic] = 40,
        [EnemyKind.Wisp] = 22,
        [EnemyKind.Spider] = 20,
        [EnemyKind.BarrowKing] = 300,
        [EnemyKind.SlimeQueen] = 180,
    };

    /// <inheritdoc />
    public int Experience => satchel.Experience;

    /// <inheritdoc />
    public int Level => Enumerable.Range(1, topLevel).Last(level => Experience >= Floor(level));

    /// <inheritdoc />
    public int Into => Experience - Floor(Level);

    /// <inheritdoc />
    public int Needed => Level < topLevel ? Floor(Level + 1) - Floor(Level) : 0;

    /// <inheritdoc />
    public int Points => Math.Max(Level - 1 - Enum.GetValues<Talent>().Sum(Rank), 0);

    /// <inheritdoc />
    public int Ranks => 3;

    /// <inheritdoc />
    public float Vigor => vigorPerRank * Rank(Talent.Vigor);

    /// <inheritdoc />
    public int Rank(Talent talent) => Math.Clamp(satchel.Level($"talent:{talent}"), 0, Ranks);

    /// <inheritdoc />
    public bool Learn(Talent talent)
    {
        if (Points == 0 || Rank(talent) >= Ranks)
        {
            return false;
        }

        satchel.Raise($"talent:{talent}");
        return true;
    }

    /// <inheritdoc />
    public int Defeated(EnemyKind kind) => Earn(worth.GetValueOrDefault(kind));

    /// <inheritdoc />
    public int Completed() => Earn(questWorth);

    /// <inheritdoc />
    public Boons Enhance(Boons boons)
    {
        float might = 1 + (mightPerRank * Rank(Talent.Might));
        return boons with
        {
            Melee = boons.Melee * might,
            Arrows = boons.Arrows * might,
            Spells = boons.Spells * might,
            Taken = boons.Taken * (1 - (wardingPerRank * Rank(Talent.Warding))),
        };
    }

    /// <inheritdoc />
    public int Fortunate(int coins) => (int)MathF.Round(coins * (1 + (fortunePerRank * Rank(Talent.Fortune))));

    /// <inheritdoc />
    public ItemInfo Brewed(ItemInfo item)
    {
        float potency = 1 + (alchemyPerRank * Rank(Talent.Alchemy));
        return item with { Amount = item.Amount * potency, Seconds = item.Seconds * potency };
    }

    private int Floor(int level) => step * (level - 1) * level;

    private int Earn(int experience)
    {
        if (experience > 0)
        {
            satchel.Train(experience);
        }

        return experience;
    }
}
