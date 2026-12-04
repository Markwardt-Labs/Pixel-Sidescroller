namespace Markwardt.PixelSidescroller;

/// <summary>A kind of road on the world map. Each value is its block of four rows in the map's sheet of road tiles.</summary>
internal enum MapRoad
{
    /// <summary>A dirt track.</summary>
    Track,

    /// <summary>Cobbles, in the village and over water.</summary>
    Cobbles,

    /// <summary>A track worn through snow.</summary>
    SnowTrack,
}
