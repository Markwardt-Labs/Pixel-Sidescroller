namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Everything that fishing can bring up, found by fishing with every chance there is.</summary>
internal static class Catches
{
    /// <summary>Gets all that lives in any water, in rain or shine.</summary>
    /// <returns>The items.</returns>
    public static IReadOnlySet<string> All()
        => Enum.GetValues<Waters>().SelectMany(waters => In(waters, false).Concat(In(waters, true))).ToHashSet();

    /// <summary>Gets what lives in one sort of water.</summary>
    /// <param name="waters">The water.</param>
    /// <param name="rain">Whether it is raining on it.</param>
    /// <returns>The items.</returns>
    public static IReadOnlySet<string> In(Waters waters, bool rain)
    {
        HashSet<string> caught = [];
        for (int chance = 0; chance < 200; chance++)
        {
            double roll = chance / 200.0;
            Angler angler = new() { Roll = () => roll };
            angler.Cast(waters, rain);
            while (angler.State != AnglerState.Bite)
            {
                angler.Step(0.05, false);
            }

            caught.Add(angler.Step(0.05, true).Item!);
        }

        return caught;
    }
}
