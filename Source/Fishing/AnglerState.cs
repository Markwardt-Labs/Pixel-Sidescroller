namespace Markwardt.PixelSidescroller;

/// <summary>What the line is doing.</summary>
internal enum AnglerState
{
    /// <summary>No line is out.</summary>
    Idle,

    /// <summary>The float rides still.</summary>
    Waiting,

    /// <summary>Something is only mouthing the bait; pulling now scares it off.</summary>
    Nibble,

    /// <summary>The float is under: pull now.</summary>
    Bite,
}
