namespace Markwardt.PixelSidescroller;

/// <summary>One sort of thing that can be carried.</summary>
internal sealed record ItemInfo
{
    /// <summary>Gets the name shown.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what the player is told about it.</summary>
    public required string Description { get; init; }

    /// <summary>Gets its frame in the icon strip.</summary>
    public required int Icon { get; init; }

    /// <summary>Gets what using it does.</summary>
    public PotionEffect Effect { get; init; }

    /// <summary>Gets how much it restores or hurts.</summary>
    public float Amount { get; init; }

    /// <summary>Gets how many seconds a lasting effect lasts.</summary>
    public double Seconds { get; init; }
}
