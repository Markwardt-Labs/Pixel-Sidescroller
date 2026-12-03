namespace Markwardt.PixelSidescroller;

/// <summary>A blow about to land on someone.</summary>
/// <param name="Damage">Damage before any defence.</param>
/// <param name="Kind">The sort of blow.</param>
/// <param name="FromX">Where it comes from, horizontally.</param>
/// <param name="Knockback">How far it pushes its target, in pixels.</param>
/// <param name="Glanced">Whether armour has turned it, so that it does little and is not felt.</param>
internal readonly record struct Hit(float Damage, HitKind Kind, float FromX, float Knockback = 0, bool Glanced = false);
