namespace Markwardt.PixelSidescroller;

/// <summary>The rules of setting out across the world map.</summary>
internal interface IWorldTravel
{
    /// <summary>Gets why a journey cannot be started.</summary>
    /// <param name="outdoors">Whether the player is under the open sky.</param>
    /// <param name="hunted">Whether an enemy close by is after them.</param>
    /// <returns>What to tell the player, or null when they are free to go.</returns>
    string? Refusal(bool outdoors, bool hunted);

    /// <summary>
    /// Gets the doorway a traveller arrives by: the one the last step of the shortest way there on foot comes out of.
    /// </summary>
    /// <param name="from">Where the journey starts.</param>
    /// <param name="to">Where it ends.</param>
    /// <param name="ways">Each doorway: the place it is in, the place it leads to and the doorway it comes out of.</param>
    /// <returns>The doorway's name, or null when there is no way there or the journey goes nowhere.</returns>
    string? Entrance(Location from, Location to, IReadOnlyList<(Location From, Location To, string Door)> ways);
}

/// <inheritdoc />
internal sealed class WorldTravel : IWorldTravel
{
    /// <inheritdoc />
    public string? Refusal(bool outdoors, bool hunted)
        => !outdoors ? "Step outside to travel" : hunted ? "Not while enemies are after you" : null;

    /// <inheritdoc />
    public string? Entrance(Location from, Location to, IReadOnlyList<(Location From, Location To, string Door)> ways)
    {
        HashSet<Location> seen = [from];
        Queue<Location> next = new([from]);
        while (next.TryDequeue(out Location at))
        {
            foreach ((Location _, Location ahead, string door) in ways.Where(way => way.From == at))
            {
                if (!seen.Add(ahead))
                {
                    continue;
                }

                if (ahead == to)
                {
                    return door;
                }

                next.Enqueue(ahead);
            }
        }

        return null;
    }
}
