namespace Markwardt.PixelSidescroller;

/// <summary>What is growing in one garden bed, as saved.</summary>
internal sealed record Planting
{
    /// <summary>Gets the item planted.</summary>
    public required string Crop { get; init; }

    /// <summary>Gets the seconds of growing it has had.</summary>
    public double Grown { get; init; }
}
