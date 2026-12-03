namespace Markwardt.PixelSidescroller;

/// <summary>What an enemy knows during one step.</summary>
/// <param name="PlayerX">Where the player is, horizontally.</param>
/// <param name="PlayerDy">How far below the enemy the player is.</param>
/// <param name="Notice">How quickly it is noticing the player, per second; 0 when it cannot.</param>
/// <param name="PlayerAlive">Whether there is still someone to fight.</param>
/// <param name="Quiet">Whether the player is keeping low or out of sight, so that nothing feels them pass overhead.</param>
internal readonly record struct EnemyView(float PlayerX, float PlayerDy, float Notice, bool PlayerAlive = true, bool Quiet = false);
