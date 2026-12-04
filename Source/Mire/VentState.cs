namespace Markwardt.PixelSidescroller;

/// <summary>What a gas vent is doing.</summary>
internal enum VentState
{
    /// <summary>Quiet, with nothing over it that can do harm.</summary>
    Resting,

    /// <summary>Under a cloud of marsh gas, which poisons and which flame sets off.</summary>
    Gathered,

    /// <summary>Burnt out, and slow to gather again.</summary>
    Spent,
}
