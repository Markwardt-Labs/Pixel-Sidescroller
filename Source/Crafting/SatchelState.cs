namespace Markwardt.PixelSidescroller;

/// <summary>What is saved of the satchel.</summary>
internal sealed record SatchelState
{
    /// <summary>Gets how many of each item are carried.</summary>
    public Dictionary<string, int> Items { get; init; } = new() { ["healing"] = 2 };

    /// <summary>Gets the level of each upgrade.</summary>
    public Dictionary<string, int> Upgrades { get; init; } = new();

    /// <summary>Gets the potions whose recipes have been discovered.</summary>
    public List<string> Discovered { get; init; } = [];

    /// <summary>Gets the item kept at hand.</summary>
    public string Selected { get; init; } = "healing";
}
