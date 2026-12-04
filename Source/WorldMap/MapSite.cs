namespace Markwardt.PixelSidescroller;

/// <summary>A place shown on the world map by a landmark.</summary>
internal sealed record MapSite
{
    /// <summary>Gets the place.</summary>
    public required Location Place { get; init; }

    /// <summary>Gets what the map calls it.</summary>
    public required string Name { get; init; }

    /// <summary>Gets which cell of the landmark sheet shows it.</summary>
    public required int Cell { get; init; }

    /// <summary>Gets where the middle of the bottom edge of that cell goes on the map.</summary>
    public required Vector2I Foot { get; init; }

    /// <summary>Gets the part of the map the landmark's art covers.</summary>
    public required Rect2I Bounds { get; init; }

    /// <summary>Gets the part of the map the place's name goes on.</summary>
    public Rect2I Plate => new(Foot.X - 50, Foot.Y - 6, 100, 24);
}
