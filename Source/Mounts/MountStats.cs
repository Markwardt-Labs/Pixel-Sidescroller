namespace Markwardt.PixelSidescroller;

/// <summary>What one sort of mount is capable of.</summary>
/// <param name="Health">Health when unhurt.</param>
/// <param name="Speed">Speed as a multiple of running on foot.</param>
/// <param name="Gallop">Galloping speed as a multiple of running on foot.</param>
/// <param name="Jump">Jumping speed as a multiple of jumping on foot.</param>
/// <param name="TrampleDamage">Damage of riding someone down.</param>
/// <param name="TrampleHit">The sort of blow riding someone down is.</param>
/// <param name="AttackDamage">Damage of the mount's own attack.</param>
/// <param name="AttackReach">How far that attack reaches, in pixels.</param>
/// <param name="AttackTime">Seconds that attack takes.</param>
/// <param name="AttackPush">Forward speed during that attack, or 0.</param>
/// <param name="AttackHit">The sort of blow that attack is.</param>
/// <param name="Steadfast">Whether even heavy blows fail to throw the rider.</param>
internal readonly record struct MountStats(float Health, float Speed, float Gallop, float Jump, float TrampleDamage, HitKind TrampleHit, float AttackDamage, float AttackReach, double AttackTime, float AttackPush, HitKind AttackHit, bool Steadfast);
