namespace Markwardt.PixelSidescroller;

/// <summary>What the player is asking for during one physics step.</summary>
/// <param name="Move">Horizontal direction, from -1 (left) to 1 (right).</param>
/// <param name="JumpPressed">Whether jump was pressed during this step.</param>
/// <param name="JumpHeld">Whether jump is being held.</param>
/// <param name="AttackPressed">Whether attack was pressed during this step.</param>
internal readonly record struct PlayerCommand(float Move, bool JumpPressed, bool JumpHeld, bool AttackPressed);
