namespace Markwardt.PixelSidescroller;

/// <summary>Layout of the sheets in <c>Assets/Mounts/</c>.</summary>
internal static class MountSheet
{
    /// <summary>Gets the number of frames in each row.</summary>
    public static int Columns { get; } = 6;

    /// <summary>Gets the number of rows: standing, walking, galloping and attacking.</summary>
    public static int Rows { get; } = 4;

    /// <summary>Gets the width of a frame.</summary>
    public static int CellWidth { get; } = 128;

    /// <summary>Gets the height of a frame.</summary>
    public static int CellHeight { get; } = 96;

    /// <summary>Gets where the feet are in a frame.</summary>
    public static Vector2 Feet { get; } = new(64, 96);
}
