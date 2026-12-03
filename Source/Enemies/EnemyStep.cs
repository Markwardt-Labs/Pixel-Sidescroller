namespace Markwardt.PixelSidescroller;

/// <summary>What an enemy did during one step.</summary>
/// <param name="X">Where it is now, horizontally.</param>
/// <param name="FacingRight">Which way it faces.</param>
/// <param name="Row">The row of its sheet to show.</param>
/// <param name="Column">The column of its sheet to show.</param>
/// <param name="Strikes">Whether a melee blow lands now.</param>
/// <param name="Shoots">Whether an arrow is loosed now.</param>
/// <param name="Height">How far above its post it is, in pixels; 0 on the ground.</param>
/// <param name="Slams">Whether a wave is sent along the ground now.</param>
/// <param name="Calls">Whether it calls others to its side now.</param>
/// <param name="Burns">Whether the flames on it wear at it now.</param>
internal readonly record struct EnemyStep(float X, bool FacingRight, int Row, int Column, bool Strikes = false, bool Shoots = false, float Height = 0, bool Slams = false, bool Calls = false, bool Burns = false);
