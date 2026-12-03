namespace Markwardt.PixelSidescroller;

/// <summary>Somewhere a waystone stands.</summary>
internal sealed record WayPoint
{
    /// <summary>Gets what the stone is remembered by.</summary>
    public required string Id { get; init; }

    /// <summary>Gets what the place is called.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the location it is in.</summary>
    public required Location Location { get; init; }

    /// <summary>Gets where the stone stands there.</summary>
    public required Vector2 Position { get; init; }
}
