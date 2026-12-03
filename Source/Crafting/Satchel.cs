namespace Markwardt.PixelSidescroller;

/// <summary>What the player carries, has forged and has learned.</summary>
internal interface ISatchel
{
    /// <summary>Gets a number that changes whenever the contents do, so that they can be saved.</summary>
    int Revision { get; }

    /// <summary>Gets or sets the item kept at hand.</summary>
    string Selected { get; set; }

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
    public SatchelState Snapshot()
        => state with { Items = new(state.Items), Upgrades = new(state.Upgrades), Discovered = [.. state.Discovered] };

    /// <inheritdoc />
    public void Restore(SatchelState state)
    {
        // A hand-edited or damaged file may leave parts out.
        this.state = new SatchelState
        {
            Items = new(state.Items ?? new()),
            Upgrades = new(state.Upgrades ?? new()),
            Discovered = [.. state.Discovered ?? []],
            Selected = state.Selected ?? string.Empty,
        };
        Revision++;
    }
}
