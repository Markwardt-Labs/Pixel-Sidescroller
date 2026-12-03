namespace Markwardt.PixelSidescroller;

/// <summary>The player's pose, as the animation needs it.</summary>
/// <param name="Kind">What the body is doing.</param>
/// <param name="Progress">How far through it, from 0 to 1.</param>
/// <param name="Variant">Which form of it: the combo step of a strike, the spell of a cast, or 1 for an upward shot.</param>
internal readonly record struct PlayerPose(PoseKind Kind, float Progress = 0, int Variant = 0)
{
    /// <summary>Gets whether the pose is held from the saddle.</summary>
    public bool Mounted { get; init; }
}
