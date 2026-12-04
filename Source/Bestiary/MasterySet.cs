namespace Markwardt.PixelSidescroller;

/// <summary>How well each sort of enemy is known, packed so that it can travel with a fighter.</summary>
/// <param name="Bits">Two bits for each <see cref="EnemyKind"/>, holding its rank.</param>
internal readonly record struct MasterySet(ulong Bits)
{
    /// <summary>The highest rank there is.</summary>
    public static readonly int Highest = 2;

    private static readonly float bonus = 0.08f;

    /// <summary>Gets how well a sort of enemy is known.</summary>
    /// <param name="kind">The sort.</param>
    /// <returns>Its rank, from 0 to <see cref="Highest"/>.</returns>
    public int Rank(EnemyKind kind)
        => Fits(kind) ? Math.Min((int)((Bits >> Shift(kind)) & 3), Highest) : 0;

    /// <summary>Gets what a blow against a sort of enemy is multiplied by.</summary>
    /// <param name="kind">The sort.</param>
    /// <returns>The factor.</returns>
    public float Share(EnemyKind kind)
        => 1 + (bonus * Rank(kind));

    /// <summary>Gets a set with one sort of enemy known to a rank.</summary>
    /// <param name="kind">The sort.</param>
    /// <param name="rank">The rank.</param>
    /// <returns>The new set.</returns>
    public MasterySet With(EnemyKind kind, int rank)
        => Fits(kind) ? new((Bits & ~(3UL << Shift(kind))) | ((ulong)Math.Clamp(rank, 0, Highest) << Shift(kind))) : this;

    private bool Fits(EnemyKind kind)
        => (int)kind is >= 0 and < 32;

    private int Shift(EnemyKind kind)
        => (int)kind * 2;
}
