namespace Markwardt.PixelSidescroller.Tests;

/// <summary>What the Old Workings can put in a haul.</summary>
internal static class Hauls
{
    /// <summary>Gets everything but coins that clearing its chambers brings.</summary>
    /// <returns>The item names.</returns>
    public static IEnumerable<string> All()
    {
        Delve delve = new(new Satchel(), new Vitals());
        return [.. Enumerable.Range(1, 5).SelectMany(chamber => delve.Clear(chamber, false).Items.Keys).Distinct()];
    }
}
