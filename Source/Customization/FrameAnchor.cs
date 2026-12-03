namespace Markwardt.PixelSidescroller;

/// <summary>Where things attach to a body in one frame, in pixels from the cell's top left.</summary>
/// <param name="HeadX">The middle of the head.</param>
/// <param name="HeadY">The top of the head.</param>
/// <param name="HandX">The middle of the weapon hand.</param>
/// <param name="HandY">The height of the weapon hand.</param>
internal readonly record struct FrameAnchor(int HeadX, int HeadY, int HandX, int HandY);
