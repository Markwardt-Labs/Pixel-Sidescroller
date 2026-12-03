namespace Markwardt.PixelSidescroller;

/// <summary>The result of one step of fishing.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Item">The item caught, or null.</param>
internal readonly record struct FishingStep(FishingOutcome Outcome, string? Item = null);
