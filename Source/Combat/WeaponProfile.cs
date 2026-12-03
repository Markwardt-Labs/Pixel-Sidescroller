namespace Markwardt.PixelSidescroller;

/// <summary>How a melee weapon changes a warrior's blows.</summary>
/// <param name="Damage">Multiplies damage.</param>
/// <param name="Time">Multiplies how long a blow takes.</param>
/// <param name="Reach">How far it reaches, in pixels.</param>
internal readonly record struct WeaponProfile(float Damage, float Time, float Reach);
