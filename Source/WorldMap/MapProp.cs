namespace Markwardt.PixelSidescroller;

/// <summary>A tree or rock standing on the world map.</summary>
/// <param name="Rock">Whether it is drawn from the sheet of rocks rather than the sheet of trees.</param>
/// <param name="Source">The part of that sheet that shows it.</param>
/// <param name="Corner">Where the top left of that part goes on the map.</param>
internal readonly record struct MapProp(bool Rock, Rect2I Source, Vector2I Corner)
{
    /// <summary>Gets the height on the map it stands at, which sets what it is drawn in front of.</summary>
    public int Base => Corner.Y + Source.Size.Y;
}
