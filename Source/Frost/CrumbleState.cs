namespace Markwardt.PixelSidescroller;

/// <summary>What a rotten ledge is doing.</summary>
internal enum CrumbleState
{
    /// <summary>Sound enough to stand on.</summary>
    Whole,

    /// <summary>Giving way under a weight, for a moment yet.</summary>
    Cracking,

    /// <summary>Gone, until it forms again.</summary>
    Fallen,
}
