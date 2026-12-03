namespace Markwardt.PixelSidescroller;

/// <summary>Something that happened in a shared game.</summary>
internal sealed record CoopEvent
{
    /// <summary>Gets what happened.</summary>
    public required CoopEventKind Kind { get; init; }

    /// <summary>Gets the player it concerns.</summary>
    public int Player { get; init; }

    /// <summary>Gets the message, for <see cref="CoopEventKind.Message"/>.</summary>
    public Packet? Packet { get; init; }

    /// <summary>Gets why, for <see cref="CoopEventKind.Ended"/>.</summary>
    public string Reason { get; init; } = string.Empty;
}
