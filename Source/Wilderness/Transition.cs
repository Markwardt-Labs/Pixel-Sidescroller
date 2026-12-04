namespace Markwardt.PixelSidescroller;

/// <summary>How a wilderness changes from one area's country into the other's, west to east.</summary>
internal sealed record Transition
{
    /// <summary>The length of the wilderness.</summary>
    public required float Length { get; init; }

    /// <summary>Whether the western country is under snow.</summary>
    public required bool WestCold { get; init; }

    /// <summary>Whether the eastern country is under snow.</summary>
    public required bool EastCold { get; init; }

    /// <summary>Whether the western country is marsh.</summary>
    public required bool WestMarsh { get; init; }

    /// <summary>Whether the eastern country is marsh.</summary>
    public required bool EastMarsh { get; init; }

    /// <summary>Whether the western country is burnt.</summary>
    public required bool WestAsh { get; init; }

    /// <summary>Whether the eastern country is burnt.</summary>
    public required bool EastAsh { get; init; }

    /// <summary>The light of the western country.</summary>
    public required Color WestTint { get; init; }

    /// <summary>The light of the eastern country.</summary>
    public required Color EastTint { get; init; }

    /// <summary>How much of the country at a spot is the eastern one's: none near the west end, all near the east.</summary>
    /// <param name="x">How far along the wilderness.</param>
    /// <returns>From 0 to 1.</returns>
    public float Share(float x) => Mathf.Clamp(((x / Length) - 0.2f) / 0.6f, 0, 1);

    /// <summary>How far under snow the country is at a spot.</summary>
    /// <param name="x">How far along the wilderness.</param>
    /// <returns>From 0 to 1.</returns>
    public float Cold(float x) => Mathf.Lerp(WestCold ? 1f : 0, EastCold ? 1f : 0, Share(x));

    /// <summary>How far gone to marsh the country is at a spot.</summary>
    /// <param name="x">How far along the wilderness.</param>
    /// <returns>From 0 to 1.</returns>
    public float Marsh(float x) => Mathf.Lerp(WestMarsh ? 1f : 0, EastMarsh ? 1f : 0, Share(x));

    /// <summary>How far burnt the country is at a spot.</summary>
    /// <param name="x">How far along the wilderness.</param>
    /// <returns>From 0 to 1.</returns>
    public float Ash(float x) => Mathf.Lerp(WestAsh ? 1f : 0, EastAsh ? 1f : 0, Share(x));

    /// <summary>The light at a spot.</summary>
    /// <param name="x">How far along the wilderness.</param>
    /// <returns>The tint.</returns>
    public Color Tint(float x) => WestTint.Lerp(EastTint, Share(x));
}
