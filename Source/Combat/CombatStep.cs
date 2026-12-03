namespace Markwardt.PixelSidescroller;

/// <summary>What the move set decided during one physics step.</summary>
/// <param name="Pose">The pose to show.</param>
/// <param name="Movement">How the player may move.</param>
/// <param name="Events">What happens to the world now.</param>
internal readonly record struct CombatStep(PlayerPose Pose, Movement Movement, IReadOnlyList<CombatEvent> Events);
