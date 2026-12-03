namespace Markwardt.PixelSidescroller;

/// <summary>What a shared game has to report.</summary>
internal enum CoopEventKind
{
    /// <summary>To the host: a player is asking to join, and waits to be admitted.</summary>
    Arrived,

    /// <summary>To the host: an admitted player is gone.</summary>
    Departed,

    /// <summary>To a joiner: the host has let them in.</summary>
    Joined,

    /// <summary>A message arrived.</summary>
    Message,

    /// <summary>To a joiner: the host cannot be reached, said no, or is gone.</summary>
    Ended,
}
