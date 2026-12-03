namespace Markwardt.PixelSidescroller;

/// <summary>What a blow does to the state of whoever it lands on, beyond its damage.</summary>
internal enum Reaction
{
    /// <summary>Nothing more.</summary>
    None,

    /// <summary>Fire melting the ice that holds them.</summary>
    Thaw,

    /// <summary>A heavy blow breaking the ice that holds them.</summary>
    Shatter,
}
