namespace Markwardt.PixelSidescroller;

/// <summary>What the player carries, has equipped, has forged, has trained and has been asked to do.</summary>
internal interface ISatchel
{
    /// <summary>Gets a number that changes whenever the contents do, so that they can be saved.</summary>
    int Revision { get; }

    /// <summary>Gets or sets the item kept at hand.</summary>
    string Selected { get; set; }

    /// <summary>Gets how many coins are carried.</summary>
    int Coins { get; }

    /// <summary>Gets or sets the charms worn, the longest worn first.</summary>
    IReadOnlyList<string> Worn { get; set; }

    /// <summary>Gets or sets the traits trained, in the order they were.</summary>
    IReadOnlyList<string> Traits { get; set; }

    /// <summary>Gets or sets the gear equipped, or null when nothing has ever been.</summary>
    Loadout? Equipped { get; set; }

    /// <summary>Gets the traits discovered, whether or not they are trained.</summary>
    IReadOnlyList<string> Learned { get; }

    /// <summary>Gets all the experience ever earned.</summary>
    int Experience { get; }

    /// <summary>Adds experience.</summary>
    /// <param name="experience">How much.</param>
    void Train(int experience);

    /// <summary>Puts coins in.</summary>
    /// <param name="coins">How many.</param>
    void Earn(int coins);

    /// <summary>Takes coins out, if there are enough.</summary>
    /// <param name="coins">How many.</param>
    /// <returns>Whether they were taken.</returns>
    bool Pay(int coins);

    /// <summary>Gets whether a treasure chest has been emptied.</summary>
    /// <param name="chest">The chest.</param>
    /// <returns>Whether it has.</returns>
    bool Looted(string chest);

    /// <summary>Records a treasure chest as emptied.</summary>
    /// <param name="chest">The chest.</param>
    void Loot(string chest);

    /// <summary>Records a trait as discovered.</summary>
    /// <param name="trait">The trait.</param>
    void Learn(string trait);

    /// <summary>Gets whether a place has been visited.</summary>
    /// <param name="place">The place.</param>
    /// <returns>Whether it has.</returns>
    bool Visited(string place);

    /// <summary>Records a place as visited.</summary>
    /// <param name="place">The place.</param>
    void Visit(string place);

    /// <summary>Gets whether an area has been put on the map.</summary>
    /// <param name="area">The area.</param>
    /// <returns>Whether it has.</returns>
    bool Revealed(string area);

    /// <summary>Puts an area on the map, whether or not it has been visited.</summary>
    /// <param name="area">The area.</param>
    void Reveal(string area);

    /// <summary>Gets whether an item has ever been carried, even if none is now.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether it has.</returns>
    bool Found(string item);

    /// <summary>Gets how many of an item are carried.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The count.</returns>
    int Count(string item);

    /// <summary>Puts items in.</summary>
    /// <param name="item">The item.</param>
    /// <param name="amount">How many.</param>
    void Add(string item, int amount = 1);

    /// <summary>Gets whether there is enough of everything in a cost.</summary>
    /// <param name="cost">Items and amounts.</param>
    /// <returns>Whether it can be paid.</returns>
    bool Has(IReadOnlyDictionary<string, int> cost);

    /// <summary>Takes items out, all or nothing.</summary>
    /// <param name="cost">Items and amounts.</param>
    /// <returns>Whether they were taken.</returns>
    bool Spend(IReadOnlyDictionary<string, int> cost);

    /// <summary>Gets the level of an upgrade.</summary>
    /// <param name="upgrade">The upgrade.</param>
    /// <returns>The level, 0 when never forged.</returns>
    int Level(string upgrade);

    /// <summary>Raises an upgrade by a level.</summary>
    /// <param name="upgrade">The upgrade.</param>
    void Raise(string upgrade);

    /// <summary>Gets whether a recipe has been discovered.</summary>
    /// <param name="result">The potion it makes.</param>
    /// <returns>Whether it has.</returns>
    bool Discovered(string result);

    /// <summary>Records a discovered recipe.</summary>
    /// <param name="result">The potion it makes.</param>
    void Discover(string result);

    /// <summary>Gets the count kept for a quest under way.</summary>
    /// <param name="id">The quest.</param>
    /// <returns>The count, or null when the quest is not under way.</returns>
    int? Tracked(string id);

    /// <summary>Forgets a count that was being kept, as when something is given up.</summary>
    /// <param name="id">What was being counted.</param>
    void Untrack(string id);

    /// <summary>Records a quest as under way, with its count.</summary>
    /// <param name="id">The quest.</param>
    /// <param name="count">What has been counted towards it.</param>
    void Track(string id, int count);

    /// <summary>Gets whether a quest has been finished.</summary>
    /// <param name="id">The quest.</param>
    /// <returns>Whether it has.</returns>
    bool Completed(string id);

    /// <summary>Records a quest as finished.</summary>
    /// <param name="id">The quest.</param>
    void Complete(string id);

    /// <summary>Gets what is growing in a garden bed.</summary>
    /// <param name="bed">The bed.</param>
    /// <returns>The planting, or null when the bed is bare.</returns>
    Planting? Planted(string bed);

    /// <summary>Records something as planted in a bed.</summary>
    /// <param name="bed">The bed.</param>
    /// <param name="planting">What is planted.</param>
    void Plant(string bed, Planting planting);

    /// <summary>Records a bed as bare again.</summary>
    /// <param name="bed">The bed.</param>
    void Clear(string bed);

    /// <summary>
    /// Adds growing time to every bed of a crop. This does not count as a change to be saved at once, since it happens
    /// all the time.
    /// </summary>
    /// <param name="crop">The item planted.</param>
    /// <param name="seconds">How long they have grown.</param>
    /// <param name="ripe">The growing time past which there is no more.</param>
    void Nurture(string crop, double seconds, double ripe);

    /// <summary>Gets a copy of the contents to save.</summary>
    /// <returns>The copy.</returns>
    SatchelState Snapshot();

    /// <summary>Replaces the contents with saved ones.</summary>
    /// <param name="state">The saved contents.</param>
    void Restore(SatchelState state);
}

/// <inheritdoc cref="ISatchel" />
internal sealed class Satchel : ISatchel
{
    private SatchelState state = new();

    /// <inheritdoc />
    public int Revision { get; private set; }

    /// <inheritdoc />
    public string Selected
    {
        get => state.Selected;
        set
        {
            if (state.Selected != value)
            {
                state = state with { Selected = value };
                Revision++;
            }
        }
    }

    /// <inheritdoc />
    public int Coins => state.Coins;

    /// <inheritdoc />
    public int Experience => state.Experience;

    /// <inheritdoc />
    public IReadOnlyList<string> Worn
    {
        get => state.Worn;
        set
        {
            if (!state.Worn.SequenceEqual(value))
            {
                state = state with { Worn = [.. value] };
                Revision++;
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Traits
    {
        get => state.Traits;
        set
        {
            if (!state.Traits.SequenceEqual(value))
            {
                state = state with { Traits = [.. value] };
                Revision++;
            }
        }
    }

    /// <inheritdoc />
    public Loadout? Equipped
    {
        get => state.Equipped;
        set
        {
            if (state.Equipped != value)
            {
                state = state with { Equipped = value };
                Revision++;
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Learned => state.Learned;

    /// <inheritdoc />
    public void Learn(string trait)
    {
        if (!state.Learned.Contains(trait))
        {
            state.Learned.Add(trait);
            Revision++;
        }
    }

    /// <inheritdoc />
    public bool Revealed(string area) => state.Revealed.Contains(area);

    /// <inheritdoc />
    public void Reveal(string area)
    {
        if (!Revealed(area))
        {
            state.Revealed.Add(area);
            Revision++;
        }
    }

    /// <inheritdoc />
    public bool Visited(string place) => state.Visited.Contains(place);

    /// <inheritdoc />
    public void Visit(string place)
    {
        if (!Visited(place))
        {
            state.Visited.Add(place);
            Revision++;
        }
    }

    /// <inheritdoc />
    public bool Found(string item) => state.Items.ContainsKey(item);

    /// <inheritdoc />
    public void Train(int experience)
    {
        state = state with { Experience = Math.Max(state.Experience + experience, 0) };
        Revision++;
    }

    /// <inheritdoc />
    public void Earn(int coins)
    {
        state = state with { Coins = Math.Max(state.Coins + coins, 0) };
        Revision++;
    }

    /// <inheritdoc />
    public bool Pay(int coins)
    {
        if (coins > state.Coins)
        {
            return false;
        }

        Earn(-coins);
        return true;
    }

    /// <inheritdoc />
    public bool Looted(string chest) => state.Looted.Contains(chest);

    /// <inheritdoc />
    public void Loot(string chest)
    {
        if (!Looted(chest))
        {
            state.Looted.Add(chest);
            Revision++;
        }
    }

    /// <inheritdoc />
    public int Count(string item) => state.Items.GetValueOrDefault(item);

    /// <inheritdoc />
    public void Add(string item, int amount = 1)
    {
        state.Items[item] = Math.Max(Count(item) + amount, 0);
        Revision++;
    }

    /// <inheritdoc />
    public bool Has(IReadOnlyDictionary<string, int> cost) => cost.All(pair => Count(pair.Key) >= pair.Value);

    /// <inheritdoc />
    public bool Spend(IReadOnlyDictionary<string, int> cost)
    {
        if (!Has(cost))
        {
            return false;
        }

        foreach ((string item, int amount) in cost)
        {
            Add(item, -amount);
        }

        return true;
    }

    /// <inheritdoc />
    public int Level(string upgrade) => state.Upgrades.GetValueOrDefault(upgrade);

    /// <inheritdoc />
    public void Raise(string upgrade)
    {
        state.Upgrades[upgrade] = Level(upgrade) + 1;
        Revision++;
    }

    /// <inheritdoc />
    public bool Discovered(string result) => state.Discovered.Contains(result);

    /// <inheritdoc />
    public void Discover(string result)
    {
        if (!Discovered(result))
        {
            state.Discovered.Add(result);
            Revision++;
        }
    }

    /// <inheritdoc />
    public int? Tracked(string id) => state.Quests.TryGetValue(id, out int count) ? count : null;

    /// <inheritdoc />
    public void Untrack(string id)
    {
        if (state.Quests.Remove(id))
        {
            Revision++;
        }
    }

    /// <inheritdoc />
    public void Track(string id, int count)
    {
        if (Tracked(id) != count)
        {
            state.Quests[id] = count;
            Revision++;
        }
    }

    /// <inheritdoc />
    public bool Completed(string id) => state.Completed.Contains(id);

    /// <inheritdoc />
    public void Complete(string id)
    {
        if (!Completed(id))
        {
            state.Quests.Remove(id);
            state.Completed.Add(id);
            Revision++;
        }
    }

    /// <inheritdoc />
    public Planting? Planted(string bed) => state.Garden.GetValueOrDefault(bed);

    /// <inheritdoc />
    public void Plant(string bed, Planting planting)
    {
        state.Garden[bed] = planting;
        Revision++;
    }

    /// <inheritdoc />
    public void Clear(string bed)
    {
        if (state.Garden.Remove(bed))
        {
            Revision++;
        }
    }

    /// <inheritdoc />
    public void Nurture(string crop, double seconds, double ripe)
    {
        foreach ((string bed, Planting planting) in state.Garden.Where(pair => pair.Value.Crop == crop && pair.Value.Grown < ripe).ToList())
        {
            state.Garden[bed] = planting with { Grown = Math.Min(planting.Grown + seconds, ripe) };
        }
    }

    /// <inheritdoc />
    public SatchelState Snapshot()
        => state with { Items = new(state.Items), Upgrades = new(state.Upgrades), Discovered = [.. state.Discovered], Quests = new(state.Quests), Completed = [.. state.Completed], Looted = [.. state.Looted], Worn = [.. state.Worn], Traits = [.. state.Traits], Learned = [.. state.Learned], Visited = [.. state.Visited], Revealed = [.. state.Revealed], Garden = new(state.Garden) };

    /// <inheritdoc />
    public void Restore(SatchelState state)
    {
        // A hand-edited or damaged file may leave parts out.
        this.state = new SatchelState
        {
            Items = new(state.Items ?? new()),
            Upgrades = new(state.Upgrades ?? new()),
            Discovered = [.. state.Discovered ?? []],
            Quests = new(state.Quests ?? new()),
            Completed = [.. state.Completed ?? []],
            Selected = state.Selected ?? string.Empty,
            Coins = Math.Max(state.Coins, 0),
            Experience = Math.Max(state.Experience, 0),
            Looted = [.. state.Looted ?? []],
            Worn = [.. state.Worn ?? []],
            Traits = [.. state.Traits ?? []],
            Learned = [.. state.Learned ?? []],
            Visited = [.. state.Visited ?? []],
            Revealed = [.. state.Revealed ?? []],
            Equipped = state.Equipped,
            Garden = (state.Garden ?? new()).Where(pair => pair.Value?.Crop is not null && double.IsFinite(pair.Value.Grown)).ToDictionary(),
        };
        Revision++;
    }
}
