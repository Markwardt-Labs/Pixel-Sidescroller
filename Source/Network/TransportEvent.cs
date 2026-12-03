namespace Markwardt.PixelSidescroller;

/// <summary>Something that happened on a transport.</summary>
internal sealed record TransportEvent
{
    /// <summary>Gets what happened.</summary>
    public required TransportEventKind Kind { get; init; }

    /// <summary>Gets which connection it happened on.</summary>
    public required int Peer { get; init; }

    /// <summary>Gets the channel a message arrived on.</summary>
    public byte Channel { get; init; }

    /// <summary>Gets the message's bytes.</summary>
    public ReadOnlyMemory<byte> Data { get; init; }
}
