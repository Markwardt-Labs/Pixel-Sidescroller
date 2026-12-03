namespace Markwardt.PixelSidescroller;

/// <summary>Where a patrolling walker is.</summary>
/// <param name="Offset">Pixels to the right of the starting point.</param>
/// <param name="FacingRight">Whether the walker faces right.</param>
/// <param name="Walking">Whether the walker is moving rather than resting.</param>
internal readonly record struct PatrolStep(float Offset, bool FacingRight, bool Walking);
