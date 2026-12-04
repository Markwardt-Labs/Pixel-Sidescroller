namespace Markwardt.PixelSidescroller;

/// <summary>Lays out the ground of a wilderness, always such that it can be crossed on foot either way.</summary>
internal interface IWildernessPlanner
{
    /// <summary>Lays out one wilderness.</summary>
    /// <param name="random">What decides its shape.</param>
    /// <returns>The plan.</returns>
    WildernessPlan Plan(Random random);
}

/// <inheritdoc />
internal sealed class WildernessPlanner : IWildernessPlanner
{
    private readonly int columns = 90;

    // The ends are left open and level, so that nobody arrives into a pit or onto a foe.
    private readonly int margin = 6;
    private readonly int highest = 2;
    private readonly int groundRow = 11;

    /// <inheritdoc />
    public WildernessPlan Plan(Random random)
    {
        int?[] heights = new int?[columns];
        int end = columns - margin;
        for (int x = 0; x < columns; x++)
        {
            heights[x] = 0;
        }

        int column = margin;
        int height = 0;
        bool crossed = false;
        while (column < end)
        {
            // Water lies only in low ground, two tiles wide, which is well within a jump.
            if (height == 0 && heights[column - 1] == 0 && !crossed && column + 5 < end && random.Next(3) == 0)
            {
                heights[column] = null;
                heights[column + 1] = null;
                column += 2;
                crossed = true;
            }

            int length = random.Next(4, 8);
            for (int step = 0; step < length && column < end; step++, column++)
            {
                heights[column] = height;
            }

            int next = Math.Clamp(height + random.Next(-1, 2), 0, highest);
            crossed &= next != height;
            height = next;
        }

        // Back down to the road's level by the far end, a tile at a time.
        for (int x = end - 1; x >= margin; x--)
        {
            if (heights[x] is int here && heights[x + 1] is int ahead)
            {
                heights[x] = Math.Min(here, ahead + 1);
            }
        }

        WildernessPlan plan = new() { Heights = heights, Ledges = [] };
        return plan with { Ledges = Planks(plan, random) };
    }

    // Planks go two tiles over a long enough level stretch, which a jump from the ground just reaches.
    private List<WildernessLedge> Planks(WildernessPlan plan, Random random)
    {
        List<int> spots = [];
        for (int x = margin + 3; x < columns - margin - 3; x++)
        {
            if (plan.Flat(x, 2) && (spots.Count == 0 || x - spots[^1] >= 9))
            {
                spots.Add(x);
            }
        }

        // There is always one to hold what the wilderness has to find, as near the middle as there is room for.
        int? kept = spots.OrderBy(x => Math.Abs(x - (columns / 2))).Select(x => (int?)x).FirstOrDefault();
        return [.. spots.Where(x => x == kept || random.Next(2) == 0).Select(x => new WildernessLedge(x - 1, groundRow - plan.Heights[x]!.Value - 2, 3))];
    }
}
