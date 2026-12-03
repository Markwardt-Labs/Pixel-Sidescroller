namespace Markwardt.PixelSidescroller;

/// <summary>Where the rider sits in every frame of each mount sheet, in cell pixels.</summary>
internal static class MountAnchors
{
    /// <summary>Gets the saddle of <c>Assets/Mounts/Horse.png</c>, one point per frame.</summary>
    public static IReadOnlyList<Vector2I> Horse { get; } =
    [
        new(61, 55), new(61, 55), new(61, 55), new(61, 55), new(61, 55), new(61, 55),
        new(61, 55), new(61, 55), new(61, 56), new(61, 55), new(61, 55), new(61, 55),
        new(61, 56), new(61, 56), new(61, 54), new(61, 54), new(61, 57), new(61, 58),
        new(61, 57), new(55, 52), new(53, 45), new(53, 45), new(57, 53), new(61, 57),
    ];

    /// <summary>Gets the saddle of <c>Assets/Mounts/Wolf.png</c>, one point per frame.</summary>
    public static IReadOnlyList<Vector2I> Wolf { get; } =
    [
        new(62, 59), new(62, 59), new(62, 56), new(62, 58), new(62, 59), new(62, 59),
        new(62, 61), new(62, 62), new(62, 61), new(62, 61), new(62, 61), new(62, 61),
        new(62, 62), new(62, 62), new(62, 59), new(62, 61), new(62, 63), new(62, 62),
        new(60, 64), new(56, 60), new(57, 51), new(59, 53), new(59, 58), new(60, 59),
    ];

    /// <summary>Gets the saddle of <c>Assets/Mounts/Boar.png</c>, one point per frame.</summary>
    public static IReadOnlyList<Vector2I> Boar { get; } =
    [
        new(54, 59), new(54, 59), new(54, 58), new(54, 58), new(54, 59), new(54, 59),
        new(54, 59), new(54, 58), new(54, 57), new(54, 58), new(54, 59), new(54, 59),
        new(54, 59), new(54, 59), new(54, 56), new(54, 58), new(54, 60), new(54, 59),
        new(54, 60), new(54, 62), new(53, 63), new(55, 59), new(54, 56), new(53, 61),
    ];

    /// <summary>Gets the saddle points of a mount.</summary>
    /// <param name="kind">Which mount.</param>
    /// <returns>One point per frame.</returns>
    public static IReadOnlyList<Vector2I> Of(MountKind kind)
        => kind switch
        {
            MountKind.Horse => Horse,
            MountKind.Wolf => Wolf,
            _ => Boar,
        };
}
