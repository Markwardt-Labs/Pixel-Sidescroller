namespace Markwardt.PixelSidescroller;

/// <summary>What experience adds up to: levels, and the trait points they bring.</summary>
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

    /// <summary>Gets all the trait points the levels reached have brought, spent or not.</summary>
    int TraitPoints { get; }

    /// <summary>Earns what a fallen enemy is worth.</summary>
    /// <param name="kind">The sort of enemy.</param>
    /// <returns>The experience earned.</returns>
    int Defeated(EnemyKind kind);

    /// <summary>Earns what finishing a quest is worth.</summary>
    /// <returns>The experience earned.</returns>
    int Completed();
}

/// <inheritdoc cref="IProgression" />
internal sealed class Progression(ISatchel satchel) : IProgression
{
    private readonly int topLevel = 12;
    private readonly int step = 30;
    private readonly int questWorth = 80;
    private readonly int pointsPerLevel = 2;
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
        [EnemyKind.Golem] = 55,
        [EnemyKind.EmberSlime] = 24,
        [EnemyKind.FrostWolf] = 26,
        [EnemyKind.Imp] = 22,
        [EnemyKind.Troll] = 240,
        [EnemyKind.Shieldbearer] = 34,
        [EnemyKind.Toad] = 22,
        [EnemyKind.Drowned] = 36,
        [EnemyKind.Gulper] = 250,
        [EnemyKind.Sapper] = 28,
        [EnemyKind.Warden] = 270,
        [EnemyKind.CinderHound] = 30,
        [EnemyKind.PyreImp] = 26,
        [EnemyKind.Colossus] = 280,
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
    public int TraitPoints => (Level - 1) * pointsPerLevel;

    /// <inheritdoc />
    public int Defeated(EnemyKind kind) => Earn(worth.GetValueOrDefault(kind));

    /// <inheritdoc />
    public int Completed() => Earn(questWorth);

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
