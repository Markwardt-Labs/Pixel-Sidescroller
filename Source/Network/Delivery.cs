namespace Markwardt.PixelSidescroller;

/// <summary>What a transport promises about a message.</summary>
internal enum Delivery
{
    /// <summary>It arrives, and in the order sent on its channel.</summary>
    Reliable,

    /// <summary>It may be lost, and is dropped if something sent later on its channel has already arrived.</summary>
    Sequenced,
}
