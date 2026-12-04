namespace Markwardt.PixelSidescroller;

/// <summary>A connection between two areas, crossed on foot through the wilderness lying between them.</summary>
internal sealed record Road
{
    /// <summary>The wilderness itself.</summary>
    public required Location Way { get; init; }

    /// <summary>The area at the wilderness's western end.</summary>
    public required Location West { get; init; }

    /// <summary>The area at the wilderness's eastern end.</summary>
    public required Location East { get; init; }

    /// <summary>The name of the door in the western area that leads into the wilderness.</summary>
    public required string WestDoor { get; init; }

    /// <summary>The name of the door in the eastern area that leads into the wilderness.</summary>
    public required string EastDoor { get; init; }

    /// <summary>What the shrine beside it grants.</summary>
    public required Buff Blessing { get; init; }

    /// <summary>The door in one of the two areas that leads into the wilderness.</summary>
    /// <param name="area">Either end of the road.</param>
    /// <returns>The door's name.</returns>
    public string DoorIn(Location area) => area == West ? WestDoor : EastDoor;
}
