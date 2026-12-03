namespace Markwardt.PixelSidescroller;

/// <summary>How conspicuous the player is being.</summary>
internal enum Stance
{
    /// <summary>Standing without moving.</summary>
    Still,

    /// <summary>Moving or fighting.</summary>
    Walking,

    /// <summary>Running hard, which carries far.</summary>
    Sprinting,

    /// <summary>Keeping low and quiet.</summary>
    Crouching,
}
