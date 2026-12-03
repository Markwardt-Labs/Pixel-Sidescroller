namespace Markwardt.PixelSidescroller;

/// <summary>Where the player's appearance is saved.</summary>
internal sealed record AppearanceFile
{
    /// <summary>Gets the file's path.</summary>
    public required string Path { get; init; }
}
