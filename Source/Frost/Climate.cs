namespace Markwardt.PixelSidescroller;

/// <summary>What round the player decides how the cold gets on.</summary>
/// <param name="Cold">Whether this is a place cold enough to tell.</param>
/// <param name="ByFire">Whether a fire is near enough to warm at.</param>
/// <param name="Storm">How hard a blizzard blows, from 0 to 1.</param>
/// <param name="Night">How far night has come on, from 0 to 1.</param>
/// <param name="Warmed">Whether something warming has been drunk.</param>
/// <param name="Insulation">The share by which furs slow the cold.</param>
/// <param name="Warded">Whether the cold cannot take hold at all.</param>
internal readonly record struct Climate(bool Cold, bool ByFire = false, float Storm = 0, float Night = 0, bool Warmed = false, float Insulation = 0, bool Warded = false);
