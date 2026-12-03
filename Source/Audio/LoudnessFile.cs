namespace Markwardt.PixelSidescroller;

/// <summary>Where the sound volume is saved.</summary>
internal sealed record LoudnessFile
{
    /// <summary>Gets the file's path.</summary>
    public required string Path { get; init; }
}
