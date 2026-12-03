namespace Markwardt.PixelSidescroller;

/// <summary>Where the last used address and ports are remembered.</summary>
internal sealed record JoinFile
{
    /// <summary>Gets the file's path.</summary>
    public required string Path { get; init; }
}
