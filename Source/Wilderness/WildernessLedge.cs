namespace Markwardt.PixelSidescroller;

/// <summary>A run of planks over the ground of a wilderness.</summary>
/// <param name="Column">The leftmost tile's column.</param>
/// <param name="Row">The tile row the planks lie in.</param>
/// <param name="Width">How many tiles long.</param>
internal sealed record WildernessLedge(int Column, int Row, int Width);
