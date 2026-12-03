namespace Markwardt.PixelSidescroller;

/// <summary>One thing a move does, at the moment it does it.</summary>
/// <param name="Kind">What happens.</param>
/// <param name="Damage">Damage dealt, before any bonus.</param>
/// <param name="Reach">How far a strike reaches, in pixels.</param>
/// <param name="Angle">Degrees above level an arrow leaves at.</param>
/// <param name="Speed">How fast a projectile leaves, in pixels per second.</param>
/// <param name="Hit">What sort of blow it is.</param>
internal readonly record struct CombatEvent(CombatEventKind Kind, float Damage = 0, float Reach = 0, float Angle = 0, float Speed = 0, HitKind Hit = HitKind.Light);
