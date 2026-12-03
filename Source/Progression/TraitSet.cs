namespace Markwardt.PixelSidescroller;

/// <summary>Some traits, small enough to hand to whatever resolves a move, here or at another machine.</summary>
/// <param name="Bits">One bit for each trait, by its number.</param>
internal readonly record struct TraitSet(ulong Bits)
{
    /// <summary>Makes a set of the given traits.</summary>
    /// <param name="traits">The traits.</param>
    /// <returns>The set.</returns>
    public static TraitSet Of(params IEnumerable<Trait> traits) => new(traits.Aggregate(0UL, (bits, trait) => bits | (1UL << (int)trait)));

    /// <summary>Gets whether a trait is among them.</summary>
    /// <param name="trait">The trait.</param>
    /// <returns>Whether it is.</returns>
    public bool Has(Trait trait) => (Bits & (1UL << (int)trait)) != 0;
}
