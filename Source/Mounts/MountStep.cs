namespace Markwardt.PixelSidescroller;

/// <summary>What the mount did during one physics step.</summary>
/// <param name="Movement">How it moves the rider.</param>
/// <param name="Events">What happens to the world now.</param>
internal readonly record struct MountStep(Movement Movement, IReadOnlyList<CombatEvent> Events);
