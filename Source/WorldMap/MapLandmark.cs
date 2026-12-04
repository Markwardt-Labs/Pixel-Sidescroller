namespace Markwardt.PixelSidescroller;

/// <summary>A picture from the map's sheet of landmarks, standing on the world map.</summary>
/// <param name="Cell">Which cell of the sheet it is.</param>
/// <param name="Foot">Where the middle of the bottom edge of that cell goes on the map.</param>
/// <param name="Bounds">The part of the map its art covers.</param>
internal readonly record struct MapLandmark(int Cell, Vector2I Foot, Rect2I Bounds);
