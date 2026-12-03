namespace Markwardt.PixelSidescroller;

/// <summary>Where the satchel is saved.</summary>
internal sealed record SatchelFile
{
    /// <summary>Gets the file's path.</summary>
    public required string Path { get; init; }
}
