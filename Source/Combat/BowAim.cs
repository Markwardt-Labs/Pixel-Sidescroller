namespace Markwardt.PixelSidescroller;

/// <summary>
/// Where an aimed bow turns about and how it is drawn, shared by what aims it, the figure drawn and the arrow loosed, so
/// that all three agree.
/// </summary>
internal static class BowAim
{
    /// <summary>Gets how far along the aim from the pivot an arrow leaves.</summary>
    public static float Reach { get; } = 18;

    /// <summary>Gets the point the aim turns about, from the feet: near enough the shoulders of every outfit.</summary>
    /// <param name="facingRight">The way the feet, or the mount, face.</param>
    /// <param name="mounted">Whether the archer is in the saddle, which is counted from where the saddle puts them.</param>
    /// <returns>The offset.</returns>
    public static Vector2 Pivot(bool facingRight, bool mounted) => new(facingRight ? -3 : 3, mounted ? -36 : -32);

    /// <summary>Gets how far the bow is drawn in a pose of drawing or loosing it.</summary>
    /// <param name="pose">The pose.</param>
    /// <returns>0 as it is raised, 1 half drawn, 2 fully drawn and 3 just loosed.</returns>
    public static int Stage(PlayerPose pose) => pose.Kind == PoseKind.Loose ? 3 : pose.Progress < 0.25f ? 0 : pose.Progress < 0.9f ? 1 : 2;
}
