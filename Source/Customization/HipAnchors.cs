namespace Markwardt.PixelSidescroller;

/// <summary>
/// Where the belt is on the side of each body sheet that a scabbard hangs on, in every frame, from the head anchor.
/// Frames are read from the art by hand, since a torso leans and folds away from under its head.
/// </summary>
internal static class HipAnchors
{
    /// <summary>Gets the anchors of <c>Assets/Hero/BodyTunic.png</c>, one per frame.</summary>
    public static IReadOnlyList<HipAnchor> Tunic { get; } =
    [
        new(2, 21), new(2, 21), new(2, 21), new(2, 21), new(2, 21), new(2, 21),
        new(-2, 19), new(-3, 19), new(-3, 20), new(-4, 21), new(-3, 21), new(-3, 22),
        new(-6, 17, true), new(-4, 18), new(-3, 19), new(-3, 19, true), new(-2, 19), new(-4, 18, true),
        new(2, 21), new(1, 21), new(3, 20), new(-3, 20), new(-3, 19), new(2, 21),
        new(-6, 18, true), new(-6, 18, true), new(-8, 17, true), new(-9, 16, true), new(-8, 15, true), new(-8, 17, true),
        new(2, 20), new(2, 20), new(7, 19), new(9, 18), new(-3, 19), new(-8, 17, true),
        new(2, 21), new(3, 21), new(4, 21), new(4, 21), new(4, 21), new(4, 21),
        new(1, 22), new(-1, 20), new(-2, 20), new(-8, 18), new(-7, 17, true), new(-13, 15, true),
        new(-10, 16, true), new(-10, 15, true), new(-11, 15, true), new(-10, 15, true), new(-9, 15, true), new(-10, 15, true),
        new(-3, 20), new(1, 21), new(-8, 18), new(-13, 15, true), new(-4, 19), new(3, 20),
        new(-2, 19), new(-3, 19), new(-3, 20), new(-4, 21), new(-3, 21), new(-3, 22),
        new(2, 20), new(2, 20), new(2, 20), new(2, 20), new(2, 20), new(2, 20),
        new(-1, 20), new(-3, 20, true), new(-3, 19), new(-7, 17, true), new(-8, 18, true), new(-2, 20, true),
    ];

    /// <summary>Gets the anchors of <c>Assets/Hero/BodyArmor.png</c>, one per frame.</summary>
    public static IReadOnlyList<HipAnchor> Armor { get; } =
    [
        new(2, 20), new(2, 20), new(2, 20), new(2, 20), new(2, 20), new(2, 20),
        new(-1, 19), new(-2, 18), new(-1, 18), new(-2, 19), new(-2, 19), new(-3, 19),
        new(-4, 18, true), new(-3, 17), new(-3, 16), new(-3, 15, true), new(-3, 16), new(-3, 17, true),
        new(2, 20), new(1, 19), new(4, 20), new(-2, 18), new(-4, 19), new(1, 20),
        new(-4, 17, true), new(-4, 17, true), new(-6, 15, true), new(-6, 15, true), new(-6, 14, true), new(-6, 15, true),
        new(1, 19), new(1, 19), new(8, 19), new(9, 18), new(-3, 17), new(-4, 15, true),
        new(3, 20), new(3, 19), new(4, 19), new(4, 19), new(4, 19), new(4, 19),
        new(2, 19), new(1, 20), new(0, 19), new(-3, 17), new(-4, 18, true), new(-8, 14, true),
        new(-7, 14, true), new(-7, 14, true), new(-7, 14, true), new(-8, 14, true), new(-7, 14, true), new(-8, 14, true),
        new(-2, 18), new(1, 20), new(-3, 17), new(-8, 14, true), new(-4, 19), new(4, 20),
        new(-1, 19), new(-2, 18), new(-1, 18), new(-2, 19), new(-2, 19), new(-3, 19),
        new(1, 19), new(1, 19), new(1, 19), new(1, 19), new(1, 19), new(1, 19),
        new(1, 20), new(-2, 18, true), new(-4, 19), new(-4, 18, true), new(-3, 17, true), new(0, 19, true),
    ];

    /// <summary>Gets the anchors of <c>Assets/Hero/BodyRobe.png</c>, one per frame.</summary>
    public static IReadOnlyList<HipAnchor> Robe { get; } =
    [
        new(1, 20), new(1, 20), new(1, 20), new(1, 20), new(1, 20), new(1, 20),
        new(-1, 19), new(-2, 19), new(-2, 19), new(-2, 21), new(-2, 20), new(-2, 21),
        new(-5, 19, true), new(-4, 19), new(-4, 19), new(-3, 19, true), new(-3, 19), new(-4, 19, true),
        new(1, 20), new(1, 20), new(3, 21), new(-4, 19), new(-4, 19), new(1, 20),
        new(-6, 18, true), new(-6, 18, true), new(-7, 17, true), new(-8, 17, true), new(-8, 17, true), new(-6, 17, true),
        new(1, 19), new(1, 19), new(6, 19), new(8, 19), new(-2, 19), new(-8, 18, true),
        new(2, 20), new(3, 20), new(3, 20), new(3, 20), new(3, 20), new(3, 20),
        new(2, 20), new(0, 19), new(0, 19), new(-4, 18), new(-6, 17, true), new(-10, 14, true),
        new(-9, 16, true), new(-9, 15, true), new(-10, 16, true), new(-9, 16, true), new(-9, 15, true), new(-10, 16, true),
        new(-4, 19), new(1, 20), new(-4, 18), new(-10, 14, true), new(-4, 19), new(3, 21),
        new(-1, 19), new(-2, 19), new(-2, 19), new(-2, 21), new(-2, 20), new(-2, 21),
        new(1, 19), new(1, 19), new(1, 19), new(1, 19), new(1, 19), new(1, 19),
        new(0, 19), new(-4, 19, true), new(-4, 19), new(-6, 17, true), new(-4, 18, true), new(0, 19, true),
    ];

    /// <summary>Gets the anchors of <c>Assets/Hero/BodyDress.png</c>, one per frame.</summary>
    public static IReadOnlyList<HipAnchor> Dress { get; } =
    [
        new(2, 20), new(2, 20), new(2, 20), new(2, 20), new(2, 20), new(2, 20),
        new(-2, 19), new(-3, 19), new(-2, 19), new(-2, 19), new(-2, 19), new(-2, 19),
        new(-3, 18, true), new(-3, 19), new(-2, 19), new(-3, 19, true), new(-3, 18), new(-3, 18, true),
        new(2, 20), new(1, 19), new(3, 20), new(-3, 18), new(-4, 18), new(1, 20),
        new(-5, 17, true), new(-5, 17, true), new(-6, 16, true), new(-6, 16, true), new(-6, 16, true), new(-6, 16, true),
        new(1, 18), new(1, 18), new(7, 18), new(10, 18), new(-5, 17), new(-6, 17, true),
        new(1, 19), new(3, 19), new(3, 19), new(3, 19), new(3, 19), new(3, 19),
        new(1, 19), new(4, 20), new(2, 19), new(-2, 18), new(-7, 17, true), new(-10, 14, true),
        new(-8, 15, true), new(-8, 15, true), new(-8, 15, true), new(-8, 15, true), new(-8, 15, true), new(-8, 15, true),
        new(-3, 19), new(1, 20), new(-2, 18), new(-10, 14, true), new(-3, 19), new(3, 20),
        new(-2, 19), new(-3, 19), new(-2, 19), new(-2, 19), new(-2, 19), new(-2, 19),
        new(1, 18), new(1, 18), new(1, 18), new(1, 18), new(1, 18), new(1, 18),
        new(4, 20), new(-3, 18, true), new(-4, 18), new(-7, 17, true), new(-2, 18, true), new(2, 19, true),
    ];
}
