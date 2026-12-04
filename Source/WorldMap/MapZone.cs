namespace Markwardt.PixelSidescroller;

/// <summary>
/// A building, cave or the like that is part of an area of the world map: listed under the area's name rather than
/// being somewhere of its own to travel to.
/// </summary>
internal sealed record MapZone
{
    /// <summary>Gets the place.</summary>
    public required Location Place { get; init; }

    /// <summary>Gets what the map calls it.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the picture that shows where it is in the area, or null when the area's own already holds it.</summary>
    public MapLandmark? Landmark { get; init; }
}
