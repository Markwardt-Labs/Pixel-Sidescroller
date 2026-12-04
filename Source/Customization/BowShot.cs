namespace Markwardt.PixelSidescroller;

/// <summary>One picture of an archer taking aim.</summary>
/// <param name="Elevation">Degrees above level that the bow points, from -90 to 90, the way the upper body faces.</param>
/// <param name="Stage">How far it is drawn, as <see cref="BowAim.Stage"/> counts.</param>
/// <param name="Near">
/// Whether the upper body faces right as composed, and so holds the bow in its near hand.
/// </param>
/// <param name="Mounted">Whether the legs are those of a rider.</param>
/// <param name="Twisted">Whether a rider has turned in the saddle to shoot behind.</param>
internal readonly record struct BowShot(float Elevation, int Stage, bool Near, bool Mounted = false, bool Twisted = false);
