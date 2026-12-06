namespace Markwardt.PixelSidescroller;

/// <summary>The pit's trials, the player's record at them, and what they pay.</summary>
internal interface ITrials
{
    /// <summary>Gets every trial, easiest first.</summary>
    IReadOnlyList<TrialInfo> All { get; }

    /// <summary>Gets whether a trial may be entered, which takes having won the one before.</summary>
    /// <param name="tier">The trial.</param>
    /// <returns>Whether it may.</returns>
    bool Unlocked(int tier);

    /// <summary>Gets how often a trial has been won.</summary>
    /// <param name="tier">The trial.</param>
    /// <returns>The count.</returns>
    int Wins(int tier);

    /// <summary>Gets the quickest win of a trial.</summary>
    /// <param name="tier">The trial.</param>
    /// <returns>The seconds, or null when it has never been won.</returns>
    int? Best(int tier);

    /// <summary>Records a win and pays for it.</summary>
    /// <param name="tier">The trial.</param>
    /// <param name="seconds">How long it took.</param>
    /// <returns>What was paid, or null when there is no such trial.</returns>
    TrialReward? Win(int tier, double seconds);
}

/// <inheritdoc cref="ITrials" />
internal sealed class Trials(ISatchel satchel, ICharms charms, IStory? story = null) : ITrials
{
    private readonly int repeatShare = 4;

    /// <inheritdoc />
    public IReadOnlyList<TrialInfo> All { get; } =
    [
        new()
        {
            Tier = 1,
            Name = "Initiate's trial",
            Description = "Three waves of what anyone might meet on the road.",
            Coins = 60,
            Experience = 120,
            Items = new Dictionary<string, int> { ["healing"] = 3 },
        },
        new()
        {
            Tier = 2,
            Name = "Veteran's trial",
            Description = "Four waves, with shields and shells among them.",
            Coins = 130,
            Experience = 260,
            Items = new Dictionary<string, int> { ["iron"] = 4, ["crystal"] = 2 },
        },
        new()
        {
            Tier = 3,
            Name = "Champion's trial",
            Description = "Four waves of the worst the keeper of the pit can catch.",
            Coins = 220,
            Experience = 450,
            Items = new Dictionary<string, int> { ["heartstone"] = 2 },
            Charm = Charm.Laurel,
            Trait = Trait.Paragon,
        },
        new()
        {
            Tier = 4,
            Name = "The Moot",
            Description = "Four waves, fought for the banner you have chosen before all the others.",
            Coins = 150,
            Experience = 400,
            Needs = ["moot:champion"],
            Marks = "moot:won",
        },
    ];

    /// <inheritdoc />
    public bool Unlocked(int tier)
        => Find(tier) is TrialInfo trial && (trial.Needs.Count > 0 ? story?.Holds(trial.Needs) == true : tier == 1 || Wins(tier - 1) > 0);

    /// <inheritdoc />
    public int Wins(int tier)
        => satchel.Level($"trial:{tier}");

    /// <inheritdoc />
    public int? Best(int tier)
        => satchel.Tracked(BestKey(tier));

    /// <inheritdoc />
    public TrialReward? Win(int tier, double seconds)
    {
        if (Find(tier) is not TrialInfo trial)
        {
            return null;
        }

        bool first = Wins(tier) == 0;
        satchel.Raise($"trial:{tier}");
        if (trial.Marks is string mark)
        {
            story?.Set(mark);
        }

        int took = Math.Max((int)Math.Ceiling(seconds), 1);
        bool fastest = Best(tier) is not int best || took < best;
        if (fastest)
        {
            satchel.Track(BestKey(tier), took);
        }

        int coins = first ? trial.Coins : trial.Coins / repeatShare;
        int experience = first ? trial.Experience : trial.Experience / repeatShare;
        satchel.Earn(coins);
        satchel.Train(experience);
        IReadOnlyDictionary<string, int> items = first ? trial.Items : new Dictionary<string, int>();
        foreach ((string item, int amount) in items)
        {
            satchel.Add(item, amount);
        }

        Charm? charm = trial.Charm is Charm prize && charms.Grant(prize) ? prize : null;
        return new TrialReward { Coins = coins, Experience = experience, First = first, Fastest = fastest, Items = items, Charm = charm };
    }

    private string BestKey(int tier)
        => $"trial:best:{tier}";

    private TrialInfo? Find(int tier)
        => All.FirstOrDefault(trial => trial.Tier == tier);
}
