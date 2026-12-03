namespace Markwardt.PixelSidescroller;

/// <summary>Where a scabbard hangs from a body in one frame.</summary>
/// <param name="X">The mouth of the scabbard, in pixels to the right of the middle of the head.</param>
/// <param name="Y">The mouth of the scabbard, in pixels below the top of the head.</param>
/// <param name="Trailing">
/// Whether the body is bent or crouched so far that the scabbard trails out behind it rather than hanging down.
/// </param>
internal readonly record struct HipAnchor(int X, int Y, bool Trailing = false);
