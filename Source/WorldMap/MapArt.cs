namespace Markwardt.PixelSidescroller;

/// <summary>The sheets the world map is painted from, all eight bits a channel with alpha.</summary>
internal sealed record MapArt
{
    /// <summary>Gets the ground tiles: a column per <see cref="MapGround"/>, twelve looks down each.</summary>
    public required Image Ground { get; init; }

    /// <summary>Gets the road tiles: a column per shape, four looks down for each <see cref="MapRoad"/>.</summary>
    public required Image Roads { get; init; }

    /// <summary>Gets the trees.</summary>
    public required Image Trees { get; init; }

    /// <summary>Gets the rocks and peaks.</summary>
    public required Image Rocks { get; init; }

    /// <summary>Gets the landmarks, a cell to each place.</summary>
    public required Image Landmarks { get; init; }
}
