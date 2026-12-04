namespace Markwardt.PixelSidescroller;

/// <summary>Scatter that comes out the same every time, so that the world map never changes between visits.</summary>
internal interface IMapNoise
{
    /// <summary>Gets a number belonging to a spot, with no pattern to its neighbors.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="salt">What it is for, so that two uses of a spot differ.</param>
    /// <returns>A number from 0 up to but not including 1.</returns>
    float At(int x, int y, int salt);

    /// <summary>Gets a number that changes gently from place to place.</summary>
    /// <param name="point">The place.</param>
    /// <param name="scale">Over how far it changes.</param>
    /// <param name="salt">What it is for.</param>
    /// <returns>A number from 0 to 1.</returns>
    float Smooth(Vector2 point, float scale, int salt);
}

/// <inheritdoc />
internal sealed class MapNoise : IMapNoise
{
    /// <inheritdoc />
    public float At(int x, int y, int salt)
    {
        uint mixed = unchecked(((uint)x * 374761393u) + ((uint)y * 668265263u) + ((uint)salt * 2246822519u));
        mixed = unchecked((mixed ^ (mixed >> 13)) * 1274126177u);
        return ((mixed ^ (mixed >> 16)) & 0xFFFFFF) / 16777216f;
    }

    /// <inheritdoc />
    public float Smooth(Vector2 point, float scale, int salt)
    {
        Vector2 scaled = point / scale;
        int x = Mathf.FloorToInt(scaled.X);
        int y = Mathf.FloorToInt(scaled.Y);
        float tx = Mathf.SmoothStep(0, 1, scaled.X - x);
        float ty = Mathf.SmoothStep(0, 1, scaled.Y - y);
        float top = Mathf.Lerp(At(x, y, salt), At(x + 1, y, salt), tx);
        float bottom = Mathf.Lerp(At(x, y + 1, salt), At(x + 1, y + 1, salt), tx);
        return Mathf.Lerp(top, bottom, ty);
    }
}
