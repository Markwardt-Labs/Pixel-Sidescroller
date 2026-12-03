namespace Markwardt.PixelSidescroller;

/// <summary>This machine's part in a shared game.</summary>
internal enum CoopRole
{
    /// <summary>Playing alone.</summary>
    Alone,

    /// <summary>Listening for players to join this campaign.</summary>
    Host,

    /// <summary>Asking to join someone else's.</summary>
    Joining,

    /// <summary>Playing in someone else's.</summary>
    Guest,
}
