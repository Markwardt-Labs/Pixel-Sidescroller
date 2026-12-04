namespace Markwardt.PixelSidescroller;

/// <summary>
/// Where the hand of a shield arm is in every pose of the body art, in pixels from the head anchor. The art script reads
/// these to draw the arm, so the entries are written as plain numbers.
/// </summary>
internal static class ShieldAnchors
{
    /// <summary>Gets the shield hand of each pose, one row of the body art to a line.</summary>
    public static IReadOnlyList<Vector2I> Hands { get; } =
    [
        new(2, 21), new(2, 21), new(2, 21), new(2, 21), new(2, 21), new(2, 21),
        new(-1, 20), new(-1, 20), new(-1, 20), new(4, 17), new(5, 15), new(1, 18),
        new(-14, 18), new(-13, 18), new(-11, 20), new(-12, 20), new(-11, 21), new(-12, 19),
        new(2, 21), new(2, 20), new(4, 20), new(0, 21), new(-1, 21), new(2, 21),
        new(-10, 20), new(-10, 20), new(-15, 19), new(-16, 19), new(-15, 18), new(-15, 19),
        new(5, 15), new(5, 15), new(5, 15), new(4, 17), new(3, 19), new(0, 18),
        new(2, 21), new(2, 21), new(2, 21), new(2, 21), new(2, 21), new(2, 21),
        new(2, 21), new(2, 21), new(0, 20), new(-2, 19), new(-4, 18), new(-19, 11),
        new(-22, 13), new(-22, 13), new(-22, 13), new(-22, 13), new(-22, 13), new(-22, 13),
        new(0, 21), new(2, 21), new(-2, 20), new(-19, 11), new(2, 20), new(3, 20),
        new(-2, 20), new(-2, 20), new(-2, 20), new(-2, 20), new(-2, 20), new(-2, 20),
        new(5, 15), new(5, 15), new(5, 15), new(5, 15), new(5, 15), new(5, 15),
        new(1, 20), new(0, 20), new(0, 20), new(-16, 12), new(-14, 14), new(-8, 20),
    ];
}
