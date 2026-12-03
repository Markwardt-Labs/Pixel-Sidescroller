namespace Markwardt.PixelSidescroller;

/// <summary>What a trait is called, what it does and where it stands in its tree.</summary>
internal sealed record TraitInfo
{
    /// <summary>Gets its name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what training it does.</summary>
    public required string Description { get; init; }

    /// <summary>Gets the tree it is in.</summary>
    public required TraitPath Path { get; init; }

    /// <summary>Gets how high in the tree it is, from 1 at the root.</summary>
    public required int Tier { get; init; }

    /// <summary>Gets the branch it is on: -1 left, 1 right, or 0 for the root and the crown.</summary>
    public required int Branch { get; init; }

    /// <summary>Gets the points it takes.</summary>
    public required int Cost { get; init; }

    /// <summary>Gets the traits below it, all of which must be trained first.</summary>
    public required IReadOnlyList<Trait> Requires { get; init; }
}
