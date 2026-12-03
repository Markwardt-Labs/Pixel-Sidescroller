namespace Markwardt.PixelSidescroller;

/// <summary>What a transport has to report.</summary>
internal enum TransportEventKind
{
    /// <summary>A connection was made.</summary>
    Connected,

    /// <summary>A connection ended, or could not be made.</summary>
    Disconnected,

    /// <summary>A message arrived.</summary>
    Received,
}
