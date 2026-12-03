namespace Markwardt.PixelSidescroller;

/// <summary>Where the choice between fullscreen and a window is saved.</summary>
internal sealed record DisplayFile
{
    /// <summary>Gets the file's path.</summary>
    public required string Path { get; init; }
}
