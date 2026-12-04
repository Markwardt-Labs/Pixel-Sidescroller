namespace Markwardt.PixelSidescroller;

/// <summary>Where the cells of the world map's 2:1 isometric grid lie on it.</summary>
internal interface IIsometricGrid
{
    /// <summary>Gets the size of the diamond a cell covers.</summary>
    Vector2I Tile { get; }

    /// <summary>Gets the middle of a cell on the map.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The point.</returns>
    Vector2I ToMap(Vector2I cell);

    /// <summary>Gets a point of the map in cells, a whole number being the middle of a cell.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The position on the grid.</returns>
    Vector2 ToGrid(Vector2 point);

    /// <summary>Gets the cell a point of the map lies in.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The cell.</returns>
    Vector2I ToCell(Vector2 point);

    /// <summary>Gets the cells whose diamonds show on a map of a size, from the back to the front.</summary>
    /// <param name="size">The size of the map.</param>
    /// <returns>The cells.</returns>
    IEnumerable<Vector2I> Covering(Vector2I size);
}

/// <inheritdoc />
internal sealed class IsometricGrid : IIsometricGrid
{
    private readonly Vector2I origin = new(640, 0);

    /// <inheritdoc />
    public Vector2I Tile { get; } = new(32, 16);

    /// <inheritdoc />
    public Vector2I ToMap(Vector2I cell)
        => origin + new Vector2I((cell.X - cell.Y) * Tile.X / 2, (cell.X + cell.Y) * Tile.Y / 2);

    /// <inheritdoc />
    public Vector2 ToGrid(Vector2 point)
    {
        float across = (point.X - origin.X) / (Tile.X / 2f);
        float down = (point.Y - origin.Y) / (Tile.Y / 2f);
        return new Vector2((down + across) / 2, (down - across) / 2);
    }

    /// <inheritdoc />
    public Vector2I ToCell(Vector2 point)
    {
        Vector2 grid = ToGrid(point);
        return new Vector2I(Mathf.FloorToInt(grid.X + 0.5f), Mathf.FloorToInt(grid.Y + 0.5f));
    }

    /// <inheritdoc />
    public IEnumerable<Vector2I> Covering(Vector2I size)
    {
        int halfWidth = Tile.X / 2;
        int halfHeight = Tile.Y / 2;
        int left = -((origin.X / halfWidth) + 1);
        int right = ((size.X - origin.X) / halfWidth) + 1;
        for (int sum = -1; sum <= (size.Y / halfHeight) + 1; sum++)
        {
            for (int across = left; across <= right; across++)
            {
                if (((sum + across) & 1) == 0)
                {
                    yield return new Vector2I((sum + across) / 2, (sum - across) / 2);
                }
            }
        }
    }
}
