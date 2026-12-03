namespace Markwardt.PixelSidescroller;

/// <summary>Where floor spikes are in their round.</summary>
internal enum SpikeState
{
    /// <summary>Sunk into the floor.</summary>
    Down,

    /// <summary>Points showing, about to rise.</summary>
    Warning,

    /// <summary>Driven up.</summary>
    Up,
}
