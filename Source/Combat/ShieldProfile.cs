namespace Markwardt.PixelSidescroller;

/// <summary>How a shield changes what blows do.</summary>
/// <param name="Cost">Multiplies the stamina a blocked blow costs.</param>
/// <param name="Through">The share of a blocked blow that still hurts.</param>
/// <param name="Parry">Seconds added to the time a guard just raised parries in.</param>
/// <param name="Front">Multiplies what a blow from the front does when it is not being guarded against.</param>
internal readonly record struct ShieldProfile(float Cost, float Through, double Parry, float Front);
