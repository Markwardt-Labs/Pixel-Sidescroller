namespace Markwardt.PixelSidescroller;

/// <summary>What an enemy did during one step.</summary>
/// <param name="X">Where it is now, horizontally.</param>
/// <param name="FacingRight">Which way it faces.</param>
/// <param name="Row">The row of its sheet to show.</param>
/// <param name="Column">The column of its sheet to show.</param>
/// <param name="Strikes">Whether a melee blow lands now.</param>
/// <param name="Shoots">Whether an arrow is loosed now.</param>
internal readonly record struct EnemyStep(float X, bool FacingRight, int Row, int Column, bool Strikes = false, bool Shoots = false);
