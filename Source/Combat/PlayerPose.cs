namespace Markwardt.PixelSidescroller;

/// <summary>The player's pose, as the animation needs it.</summary>
/// <param name="Kind">What the body is doing.</param>
/// <param name="Progress">How far through it, from 0 to 1.</param>
/// <param name="Variant">Which form of it: the combo step of a strike, the spell of a cast, or 1 for an upward shot or a weapon switched while keeping low.</param>
internal readonly record struct PlayerPose(PoseKind Kind, float Progress = 0, int Variant = 0)
{
    /// <summary>Gets whether a spin has the figure turned away from the way it faces.</summary>
    public bool Turned => Kind == PoseKind.Whirl && (int)(Progress * 12) % 4 >= 2;

    /// <summary>
    /// Gets where an aimed bow points, in degrees above level toward the way faced, past 90 being behind. Null when no
    /// bow is aimed.
    /// </summary>
    public float? Aim { get; init; }

    /// <summary>Gets whether the pose is held from the saddle.</summary>
    public bool Mounted { get; init; }

    /// <summary>Gets whether the weapon is put away, on the back or at the hip.</summary>
    public bool Stowed { get; init; }

    /// <summary>Gets whether the figure faces left, which tells walking forward from backing away.</summary>
    public bool FacingLeft { get; init; }
}
