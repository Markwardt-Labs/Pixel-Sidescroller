namespace Markwardt.PixelSidescroller;

/// <summary>The choices made and who stands where with the factions, read as conditions by dialogue, quests and scenes.</summary>
internal interface IStory
{
    /// <summary>Gets the faction sworn to, or none.</summary>
    Faction? Sworn { get; }

    /// <summary>Gets the factions that have been met, in the order they are declared.</summary>
    IReadOnlyList<Faction> Known { get; }

    /// <summary>Tells whether every condition holds.</summary>
    /// <param name="conditions">The conditions, none meaning always.</param>
    /// <returns>Whether all of them hold.</returns>
    bool Holds(IReadOnlyList<string> conditions);

    /// <summary>Tells whether a condition holds: a flag, <c>!flag</c>, <c>done:quest</c>, <c>active:quest</c>, <c>visited:Place</c>, <c>item:id&gt;=2</c>, <c>coins&gt;=20</c> or <c>wardens&gt;=2</c>.</summary>
    /// <param name="condition">The condition.</param>
    /// <returns>Whether it holds.</returns>
    bool Holds(string condition);

    /// <summary>Puts a flag away again, so that it can be set once more.</summary>
    /// <param name="flag">The flag.</param>
    void Clear(string flag);

    /// <summary>Tells whether a flag has been set.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>Whether it is set.</returns>
    bool Has(string flag);

    /// <summary>Sets a flag, which stays set.</summary>
    /// <param name="flag">The flag.</param>
    void Set(string flag);

    /// <summary>Sets flags and shifts standings together, as a choice or a reward does.</summary>
    /// <param name="sets">The flags: a name sets one, <c>-name</c> puts one away again and <c>+name</c> adds one to the count of that name.</param>
    /// <param name="shifts">The change in each faction's standing by its key.</param>
    void Apply(IReadOnlyList<string> sets, IReadOnlyDictionary<string, int> shifts);

    /// <summary>Records that an enemy of a kind has fallen.</summary>
    /// <param name="kind">The kind.</param>
    void Defeated(EnemyKind kind);

    /// <summary>Gets how a faction thinks of the player, as a whole number below or above nought.</summary>
    /// <param name="faction">The faction.</param>
    /// <returns>The standing.</returns>
    int Standing(Faction faction);

    /// <summary>Changes a faction's standing.</summary>
    /// <param name="faction">The faction.</param>
    /// <param name="amount">What to add.</param>
    void Shift(Faction faction, int amount);

    /// <summary>Names a standing in a word.</summary>
    /// <param name="faction">The faction.</param>
    /// <returns>The word.</returns>
    string Stance(Faction faction);

    /// <summary>Gets what a faction is called and wants.</summary>
    /// <param name="faction">The faction.</param>
    /// <returns>The details.</returns>
    FactionInfo Info(Faction faction);
}

/// <inheritdoc cref="IStory" />
internal sealed class Story(ISatchel satchel) : IStory
{
    private readonly string[] operators = [">=", "<=", ">", "<", "="];

    private readonly Dictionary<Faction, FactionInfo> infos = new()
    {
        [Faction.Wardens] = new() { Name = "The Bellwardens", Aim = "Keep the bell tolling, whatever it costs.", Key = "wardens" },
        [Faction.League] = new() { Name = "The Lantern League", Aim = "Let the valley stand on its own feet.", Key = "league" },
        [Faction.Covenant] = new() { Name = "The Ember Covenant", Aim = "Burn away what is rotten and begin again.", Key = "covenant" },
        [Faction.Circle] = new() { Name = "The Pale Circle", Aim = "Learn what lies beneath before deciding.", Key = "circle" },
    };

    /// <inheritdoc />
    public Faction? Sworn => Enum.GetValues<Faction>().Where(faction => Has($"sworn:{infos[faction].Key}")).Select(faction => (Faction?)faction).FirstOrDefault();

    /// <inheritdoc />
    public IReadOnlyList<Faction> Known => [.. Enum.GetValues<Faction>().Where(faction => Has($"met:{infos[faction].Key}"))];

    /// <inheritdoc />
    public bool Holds(IReadOnlyList<string> conditions) => conditions.All(Holds);

    /// <inheritdoc />
    public bool Holds(string condition)
    {
        bool negated = condition.StartsWith('!');
        string text = negated ? condition[1..] : condition;
        return Test(text.Trim()) != negated;
    }

    /// <inheritdoc />
    public bool Has(string flag) => satchel.Level(Flag(flag)) % 2 == 1;

    /// <inheritdoc />
    public void Set(string flag)
    {
        if (!Has(flag))
        {
            satchel.Raise(Flag(flag));
        }
    }

    /// <inheritdoc />
    public void Clear(string flag)
    {
        if (Has(flag))
        {
            satchel.Raise(Flag(flag));
        }
    }

    /// <inheritdoc />
    public void Apply(IReadOnlyList<string> sets, IReadOnlyDictionary<string, int> shifts)
    {
        foreach (string flag in sets)
        {
            if (flag.StartsWith('+'))
            {
                satchel.Raise($"count:{flag[1..]}");
            }
            else if (flag.StartsWith('-'))
            {
                Clear(flag[1..]);
            }
            else
            {
                Set(flag);
            }
        }

        foreach ((string key, int amount) in shifts)
        {
            if (Enum.GetValues<Faction>().Cast<Faction?>().FirstOrDefault(faction => infos[faction!.Value].Key == key) is Faction found)
            {
                Shift(found, amount);
            }
        }
    }

    /// <inheritdoc />
    public void Defeated(EnemyKind kind) => Set($"slain:{kind}");

    /// <inheritdoc />
    public int Standing(Faction faction) => satchel.Level($"standing:{infos[faction].Key}:up") - satchel.Level($"standing:{infos[faction].Key}:down");

    /// <inheritdoc />
    public void Shift(Faction faction, int amount)
    {
        string side = amount > 0 ? "up" : "down";
        for (int i = 0; i < Math.Abs(amount); i++)
        {
            satchel.Raise($"standing:{infos[faction].Key}:{side}");
        }
    }

    /// <inheritdoc />
    public string Stance(Faction faction)
        => Standing(faction) switch
        {
            >= 5 => "Devoted",
            >= 3 => "Trusted",
            >= 1 => "Friendly",
            0 => "Neutral",
            >= -2 => "Wary",
            _ => "Hostile",
        };

    /// <inheritdoc />
    public FactionInfo Info(Faction faction) => infos[faction];

    private string Flag(string flag) => $"story:{flag}";

    private bool Test(string text)
    {
        foreach (string symbol in operators)
        {
            int at = text.IndexOf(symbol, StringComparison.Ordinal);
            if (at > 0 && int.TryParse(text[(at + symbol.Length)..], out int wanted))
            {
                int value = Measure(text[..at]);
                return symbol switch
                {
                    ">=" => value >= wanted,
                    "<=" => value <= wanted,
                    ">" => value > wanted,
                    "<" => value < wanted,
                    _ => value == wanted,
                };
            }
        }

        if (text.StartsWith("done:", StringComparison.Ordinal))
        {
            return satchel.Completed(text[5..]);
        }

        if (text.StartsWith("active:", StringComparison.Ordinal))
        {
            return satchel.Tracked(text[7..]) is not null && !satchel.Completed(text[7..]);
        }

        if (text.StartsWith("visited:", StringComparison.Ordinal))
        {
            return satchel.Visited(text[8..]);
        }

        if (text == "sworn")
        {
            return Sworn is not null || Has("sworn:none");
        }

        return Has(text);
    }

    private int Measure(string name)
    {
        if (name == "coins")
        {
            return satchel.Coins;
        }

        if (name.StartsWith("count:", StringComparison.Ordinal))
        {
            return satchel.Level(name);
        }

        if (name.StartsWith("item:", StringComparison.Ordinal))
        {
            return satchel.Count(name[5..]);
        }

        return Enum.GetValues<Faction>().Cast<Faction?>().FirstOrDefault(faction => infos[faction!.Value].Key == name) is Faction found ? Standing(found) : 0;
    }
}
