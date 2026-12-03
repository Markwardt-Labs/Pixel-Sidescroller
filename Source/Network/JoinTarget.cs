namespace Markwardt.PixelSidescroller;

/// <summary>The address and ports last used for playing together.</summary>
internal sealed record JoinTarget
{
    /// <summary>Gets the address of the host last joined.</summary>
    public string Address { get; init; } = "127.0.0.1";

    /// <summary>Gets the port of the host last joined.</summary>
    public int Port { get; init; } = 24565;

    /// <summary>Gets the port last listened on.</summary>
    public int Hosting { get; init; } = 24565;
}
