namespace Markwardt.PixelSidescroller;

/// <summary>A place within a level, as written to a save.</summary>
internal sealed record SavedPoint
{
    /// <summary>Gets the horizontal position.</summary>
    public required float X { get; init; }

    /// <summary>Gets the vertical position.</summary>
    public required float Y { get; init; }

    /// <summary>Gets the point as an engine position.</summary>
    [JsonIgnore]
    public Vector2 Position => new(X, Y);

    /// <summary>Makes a saved point of an engine position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The point.</returns>
    public static SavedPoint At(Vector2 position)
        => new() { X = position.X, Y = position.Y };
}
