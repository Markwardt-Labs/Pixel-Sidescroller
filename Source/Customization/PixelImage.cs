namespace Markwardt.PixelSidescroller;

/// <summary>An image as raw pixels, four bytes (red, green, blue, alpha) each, row by row.</summary>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
/// <param name="Pixels">The pixel bytes.</param>
internal readonly record struct PixelImage(int Width, int Height, ReadOnlyMemory<byte> Pixels);
