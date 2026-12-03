namespace Markwardt.PixelSidescroller;

/// <summary>One material a menu line calls for, against how much of it is carried.</summary>
internal sealed record MenuNeed
{
    /// <summary>Gets the material's name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets its item icon.</summary>
    public required int Icon { get; init; }

    /// <summary>Gets how many are carried.</summary>
    public required int Have { get; init; }

    /// <summary>Gets how many are called for.</summary>
    public required int Need { get; init; }
}
