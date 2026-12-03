namespace Markwardt.PixelSidescroller;

/// <summary>
/// Who is in which level, and so which player simulates each: the one who has been there longest, so that a
/// level never changes hands under someone who stays.
/// </summary>
internal interface ILevelRoster
{
    /// <summary>Gets the simulating player of each occupied level.</summary>
    IReadOnlyDictionary<Location, int> Owners { get; }

    /// <summary>Puts a player in a level, moving them from any other.</summary>
    /// <param name="player">The player.</param>
    /// <param name="location">The level.</param>
    /// <returns>Whether they were not already there.</returns>
    bool Place(int player, Location location);

    /// <summary>Takes a player out altogether.</summary>
    /// <param name="player">The player.</param>
    void Remove(int player);

    /// <summary>Gets the level a player is in, if known.</summary>
    /// <param name="player">The player.</param>
    /// <returns>The level, or null.</returns>
    Location? Of(int player);

    /// <summary>Gets the players in a level, the longest there first.</summary>
    /// <param name="location">The level.</param>
    /// <returns>The players.</returns>
    IReadOnlyList<int> In(Location location);

    /// <summary>Forgets everyone.</summary>
    void Clear();
}

/// <inheritdoc cref="ILevelRoster" />
[Transient]
internal sealed class LevelRoster : ILevelRoster
{
    private readonly Dictionary<Location, List<int>> levels = new();

    /// <inheritdoc />
    public IReadOnlyDictionary<Location, int> Owners => levels.Where(pair => pair.Value.Count > 0).ToDictionary(pair => pair.Key, pair => pair.Value[0]);

    /// <inheritdoc />
    public bool Place(int player, Location location)
    {
        if (Of(player) == location)
        {
            return false;
        }

        Remove(player);
        if (!levels.TryGetValue(location, out List<int>? there))
        {
            there = levels[location] = [];
        }

        there.Add(player);
        return true;
    }

    /// <inheritdoc />
    public void Remove(int player)
    {
        foreach (List<int> there in levels.Values)
        {
            there.Remove(player);
        }
    }

    /// <inheritdoc />
    public Location? Of(int player) => levels.Where(pair => pair.Value.Contains(player)).Select(pair => (Location?)pair.Key).FirstOrDefault();

    /// <inheritdoc />
    public IReadOnlyList<int> In(Location location) => levels.TryGetValue(location, out List<int>? there) ? [.. there] : [];

    /// <inheritdoc />
    public void Clear() => levels.Clear();
}
