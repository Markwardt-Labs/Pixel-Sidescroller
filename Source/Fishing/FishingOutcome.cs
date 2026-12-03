namespace Markwardt.PixelSidescroller;

/// <summary>What one step of fishing came to.</summary>
internal enum FishingOutcome
{
    /// <summary>Nothing happened.</summary>
    None,

    /// <summary>Something was pulled out.</summary>
    Caught,

    /// <summary>The line was pulled before anything had bitten.</summary>
    Scared,

    /// <summary>A bite was left too long.</summary>
    Escaped,
}
