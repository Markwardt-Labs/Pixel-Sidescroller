namespace Markwardt.PixelSidescroller;

/// <summary>Decides which of a place's enemies are champions this visit.</summary>
internal interface IChampions
{
    /// <summary>Picks the champions of a visit: often one, sometimes none, and after dark sometimes two.</summary>
    /// <param name="eligible">How many enemies could be one.</param>
    /// <param name="dark">Whether it is night.</param>
    /// <returns>Which of them, counting from 0, and what each is.</returns>
    IReadOnlyList<(int Index, Champion Kind)> Choose(int eligible, bool dark);
}

/// <inheritdoc cref="IChampions" />
internal sealed class Champions : IChampions
{
    /// <summary>Gets the item every champion drops, which comes from nowhere else.</summary>
    public static string Trophy { get; } = "crest";

    private readonly Random random = new();
    private readonly double byDay = 0.5;
    private readonly double byNight = 0.8;
    private readonly double second = 0.4;

    /// <inheritdoc />
    public IReadOnlyList<(int Index, Champion Kind)> Choose(int eligible, bool dark)
    {
        if (eligible <= 0 || random.NextDouble() >= (dark ? byNight : byDay))
        {
            return [];
        }

        int count = dark && eligible > 1 && random.NextDouble() < second ? 2 : 1;
        Champion[] kinds = [Champion.Hulking, Champion.Frenzied, Champion.Leeching, Champion.Volatile];
        return [.. Enumerable.Range(0, eligible).OrderBy(_ => random.Next()).Take(count).Select(index => (index, kinds[random.Next(kinds.Length)]))];
    }
}
