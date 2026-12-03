namespace Markwardt.PixelSidescroller;

/// <summary>The channels of the game's messages, apart so that a lost one holds back only its own kind.</summary>
internal static class Channels
{
    /// <summary>Joining, leaving, looks, moves and level ownership.</summary>
    public static byte Session { get; } = 0;

    /// <summary>Where each player is, sequenced.</summary>
    public static byte Players { get; } = 1;

    /// <summary>The state of a level, sequenced.</summary>
    public static byte World { get; } = 2;

    /// <summary>What players do, what lands on them and what they gather.</summary>
    public static byte Events { get; } = 3;

    /// <summary>Pictures and noises.</summary>
    public static byte Cues { get; } = 4;
}
