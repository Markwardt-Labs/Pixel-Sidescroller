namespace Markwardt.PixelSidescroller;

/// <summary>The areas of the world as a network: which areas there are and which are connected.</summary>
internal interface IAreaNetwork
{
    /// <summary>Every area.</summary>
    IReadOnlyList<Location> Areas { get; }

    /// <summary>Every connection between two areas.</summary>
    IReadOnlyList<Road> Roads { get; }

    /// <summary>The areas connected to an area.</summary>
    /// <param name="area">The area.</param>
    /// <returns>Its neighbors, none for a place that is not an area.</returns>
    IReadOnlyList<Location> Neighbors(Location area);

    /// <summary>The road a place is the wilderness of.</summary>
    /// <param name="place">Any place.</param>
    /// <returns>The road, or null if the place is not wilderness.</returns>
    Road? RoadAt(Location place);

    /// <summary>What an area is called in the middle of a sentence.</summary>
    /// <param name="area">The area.</param>
    /// <returns>The name.</returns>
    string Name(Location area);
}

/// <inheritdoc />
internal sealed class AreaNetwork : IAreaNetwork
{
    /// <inheritdoc />
    public IReadOnlyList<Location> Areas { get; } = [Location.Village, Location.Wilds, Location.Frostfell, Location.Mirefen, Location.Ashlands, Location.Icefall, Location.Coast, Location.Glasslands];

    /// <inheritdoc />
    public IReadOnlyList<Road> Roads { get; } =
    [
        new Road { Way = Location.FrostPass, West = Location.Frostfell, East = Location.Village, WestDoor = "East", EastDoor = "Frostfell", Blessing = Buff.Warmth },
        new Road { Way = Location.Boardwalk, West = Location.Mirefen, East = Location.Village, WestDoor = "East", EastDoor = "Mirefen", Blessing = Buff.Wading },
        new Road { Way = Location.EastRoad, West = Location.Village, East = Location.Wilds, WestDoor = "Wilds", EastDoor = "West", Blessing = Buff.Strength },
        new Road { Way = Location.AshRoad, West = Location.Wilds, East = Location.Ashlands, WestDoor = "Ashlands", EastDoor = "West", Blessing = Buff.Fireward },
        new Road { Way = Location.IceRoad, West = Location.Wilds, East = Location.Icefall, WestDoor = "Icefall", EastDoor = "West", Blessing = Buff.Warmth },
        new Road { Way = Location.CoastRoad, West = Location.Mirefen, East = Location.Coast, WestDoor = "Coast", EastDoor = "West", Blessing = Buff.Wading },
        new Road { Way = Location.GlassRoad, West = Location.Ashlands, East = Location.Glasslands, WestDoor = "Glass", EastDoor = "West", Blessing = Buff.Fireward },
    ];

    /// <inheritdoc />
    public IReadOnlyList<Location> Neighbors(Location area)
        => [.. Roads.Where(road => road.West == area || road.East == area).Select(road => road.West == area ? road.East : road.West)];

    /// <inheritdoc />
    public Road? RoadAt(Location place) => Roads.FirstOrDefault(road => road.Way == place);

    /// <inheritdoc />
    public string Name(Location area)
        => area switch
        {
            Location.Village => "the village",
            Location.Wilds => "the Wilds",
            Location.Mirefen => "the Mirefen",
            Location.Ashlands => "the Ashlands",
            Location.Icefall => "the Icefall",
            Location.Coast => "the Coast",
            Location.Glasslands => "the Glasslands",
            _ => area.ToString(),
        };
}
