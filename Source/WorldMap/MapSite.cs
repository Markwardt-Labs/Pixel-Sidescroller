namespace Markwardt.PixelSidescroller;

/// <summary>A major area of the world, cut off from the others, shown on the world map by a landmark.</summary>
internal sealed record MapSite
{
    /// <summary>Gets the place that is the area itself, where a journey to it ends.</summary>
    public required Location Place { get; init; }

    /// <summary>Gets what the map calls it.</summary>
    public required string Name { get; init; }

    /// <summary>Gets which cell of the landmark sheet shows it.</summary>
    public required int Cell { get; init; }

    /// <summary>Gets where the middle of the bottom edge of that cell goes on the map.</summary>
    public required Vector2I Foot { get; init; }

    /// <summary>Gets the part of the map the landmark's art covers.</summary>
    public required Rect2I Bounds { get; init; }

    /// <summary>Gets the places that are parts of the area.</summary>
    public IReadOnlyList<MapZone> Zones { get; init; } = [];

    /// <summary>Gets the pictures that make up the area: its own landmark, then those of its zones.</summary>
    public IReadOnlyList<MapLandmark> Landmarks
        => [new MapLandmark(Cell, Foot, Bounds), .. Zones.Where(zone => zone.Landmark is not null).Select(zone => zone.Landmark!.Value)];

    /// <summary>Gets the part of the map the area's name and what is said of it go on.</summary>
    public Rect2I Plate => new(Foot.X - 75, Foot.Y - 6, 150, 36);

    /// <summary>Gets the part of the map the whole area takes up, its name included.</summary>
    public Rect2I Reach => Landmarks.Aggregate(Plate, (reach, landmark) => reach.Merge(landmark.Bounds));
}
