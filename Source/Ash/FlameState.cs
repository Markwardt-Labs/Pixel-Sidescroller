namespace Markwardt.PixelSidescroller;

/// <summary>What a flame vent is doing.</summary>
internal enum FlameState
{
    /// <summary>Quiet.</summary>
    Resting,

    /// <summary>Spitting sparks, about to go up.</summary>
    Spitting,

    /// <summary>Throwing up flame.</summary>
    Burning,
}
