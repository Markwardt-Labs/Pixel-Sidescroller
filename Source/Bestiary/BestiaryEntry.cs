namespace Markwardt.PixelSidescroller;

/// <summary>What the bestiary holds about one sort of enemy.</summary>
internal sealed record BestiaryEntry
{
    /// <summary>Gets which enemy it is.</summary>
    public required EnemyKind Kind { get; init; }

    /// <summary>Gets what it is called.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what is known of it once one has been felled.</summary>
    public required string Lore { get; init; }

    /// <summary>Gets where it is weak, which is only learned by studying it.</summary>
    public required string Weakness { get; init; }

    /// <summary>Gets how many must fall before it is studied.</summary>
    public required int Studied { get; init; }

    /// <summary>Gets how many must fall before it is mastered.</summary>
    public required int Mastered { get; init; }
}
