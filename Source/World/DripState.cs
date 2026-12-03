namespace Markwardt.PixelSidescroller;

/// <summary>What a loose spike of rock is doing.</summary>
internal enum DripState
{
    /// <summary>Hanging from the roof.</summary>
    Hanging,

    /// <summary>Trembling, about to come away.</summary>
    Loose,

    /// <summary>On its way down.</summary>
    Falling,

    /// <summary>Broken, with another yet to grow.</summary>
    Gone,
}
