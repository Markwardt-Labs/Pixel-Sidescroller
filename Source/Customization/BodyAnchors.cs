namespace Markwardt.PixelSidescroller;

/// <summary>Where the head and the weapon hand are in every frame of each body sheet, in cell pixels.</summary>
internal static class BodyAnchors
{
    /// <summary>Gets the anchors of <c>Assets/Hero/BodyTunic.png</c>, one per frame.</summary>
    public static IReadOnlyList<FrameAnchor> Tunic { get; } =
    [
        new(64, 49, 71, 74), new(64, 49, 71, 74), new(64, 50, 71, 74), new(64, 50, 71, 74), new(64, 50, 71, 74), new(64, 49, 71, 74),
        new(68, 52, 74, 68), new(68, 51, 74, 67), new(68, 50, 74, 67), new(68, 51, 75, 66), new(69, 51, 75, 66), new(68, 52, 73, 68),
        new(67, 62, 71, 81), new(66, 56, 73, 71), new(66, 55, 73, 69), new(65, 60, 73, 73), new(65, 53, 71, 69), new(66, 61, 70, 80),
        new(64, 49, 71, 70), new(64, 49, 75, 58), new(63, 50, 53, 52), new(63, 51, 79, 63), new(64, 52, 73, 74), new(64, 49, 70, 73),
    ];

    /// <summary>Gets the anchors of <c>Assets/Hero/BodyArmor.png</c>, one per frame.</summary>
    public static IReadOnlyList<FrameAnchor> Armor { get; } =
    [
        new(64, 49, 72, 73), new(64, 49, 72, 73), new(64, 50, 72, 73), new(64, 50, 72, 73), new(64, 50, 72, 73), new(64, 49, 72, 73),
        new(66, 52, 72, 69), new(66, 52, 73, 67), new(66, 51, 73, 67), new(66, 52, 70, 69), new(66, 53, 71, 69), new(66, 53, 70, 69),
        new(65, 63, 70, 79), new(64, 54, 70, 71), new(64, 57, 70, 71), new(64, 64, 69, 78), new(64, 55, 69, 71), new(65, 61, 70, 78),
        new(61, 51, 70, 70), new(61, 51, 70, 59), new(61, 51, 51, 52), new(63, 53, 78, 63), new(64, 54, 72, 76), new(62, 52, 71, 70),
    ];

    /// <summary>Gets the anchors of <c>Assets/Hero/BodyRobe.png</c>, one per frame.</summary>
    public static IReadOnlyList<FrameAnchor> Robe { get; } =
    [
        new(65, 49, 71, 72), new(65, 49, 71, 72), new(65, 50, 71, 73), new(65, 50, 71, 73), new(65, 50, 71, 73), new(65, 49, 71, 72),
        new(66, 50, 75, 68), new(66, 50, 72, 68), new(66, 50, 71, 68), new(66, 50, 72, 67), new(67, 51, 73, 69), new(66, 50, 74, 69),
        new(67, 59, 70, 77), new(65, 52, 71, 69), new(64, 54, 71, 70), new(64, 62, 72, 77), new(65, 52, 72, 68), new(66, 58, 70, 77),
        new(64, 49, 71, 71), new(63, 49, 73, 55), new(62, 49, 51, 52), new(64, 51, 80, 60), new(65, 52, 73, 73), new(64, 49, 71, 72),
    ];

    /// <summary>Gets the anchors of <c>Assets/Hero/BodyDress.png</c>, one per frame.</summary>
    public static IReadOnlyList<FrameAnchor> Dress { get; } =
    [
        new(64, 49, 71, 72), new(64, 49, 71, 72), new(64, 50, 71, 73), new(64, 50, 71, 73), new(64, 50, 71, 73), new(64, 49, 71, 72),
        new(66, 51, 74, 67), new(66, 50, 72, 67), new(65, 50, 70, 66), new(65, 51, 71, 64), new(66, 50, 72, 64), new(65, 50, 69, 66),
        new(66, 60, 69, 77), new(65, 53, 69, 70), new(64, 52, 69, 68), new(64, 58, 70, 73), new(64, 51, 68, 68), new(65, 59, 69, 77),
        new(64, 49, 72, 70), new(63, 49, 73, 57), new(63, 49, 56, 50), new(64, 50, 78, 60), new(65, 51, 72, 74), new(64, 49, 71, 70),
    ];
}
