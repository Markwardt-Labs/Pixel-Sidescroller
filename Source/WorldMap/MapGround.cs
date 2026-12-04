namespace Markwardt.PixelSidescroller;

/// <summary>What the land of the world map is made of. Each value is its column in the map's sheet of ground tiles.</summary>
internal enum MapGround
{
    /// <summary>The middle of a river.</summary>
    DeepWater,

    /// <summary>Water near a bank.</summary>
    ShallowWater,

    /// <summary>A bank.</summary>
    Sand,

    /// <summary>Open grassland.</summary>
    Grass,

    /// <summary>Forest floor.</summary>
    Forest,

    /// <summary>Bare earth.</summary>
    Dirt,

    /// <summary>Stony ground.</summary>
    Rock,

    /// <summary>Snow.</summary>
    Snow,

    /// <summary>Sodden fen.</summary>
    Mire,

    /// <summary>Burnt ground.</summary>
    Ash,
}
