namespace Markwardt.PixelSidescroller;

/// <summary>Something that can be grown in a garden bed.</summary>
internal sealed record Crop
{
    /// <summary>Gets the item that is planted and harvested.</summary>
    public required string Item { get; init; }

    /// <summary>Gets the seconds of play it takes to ripen in dry weather.</summary>
    public required double Seconds { get; init; }

    /// <summary>Gets how many a harvest gives.</summary>
    public required int Yield { get; init; }

    /// <summary>Gets whether it grows twice as fast after dark.</summary>
    public bool Nightblooming { get; init; }
}
