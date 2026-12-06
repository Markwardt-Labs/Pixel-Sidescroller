namespace Markwardt.PixelSidescroller;

/// <summary>What a faction is called and stands for.</summary>
internal sealed record FactionInfo
{
    /// <summary>Gets its name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what it wants, in a line.</summary>
    public required string Aim { get; init; }

    /// <summary>Gets the key its flags and shifts are written under.</summary>
    public required string Key { get; init; }
}
