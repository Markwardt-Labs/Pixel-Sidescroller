namespace Markwardt.PixelSidescroller;

/// <summary>What is saved of the satchel.</summary>
internal sealed record SatchelState
{
    /// <summary>Gets how many of each item are carried.</summary>
    public Dictionary<string, int> Items { get; init; } = new() { ["healing"] = 2 };

    /// <summary>Gets the level of each upgrade, and of whatever else is counted by name.</summary>
    public Dictionary<string, int> Upgrades { get; init; } = new();

    /// <summary>Gets the potions whose recipes have been discovered.</summary>
    public List<string> Discovered { get; init; } = [];

    /// <summary>Gets the quests under way, each with what has been counted towards it.</summary>
    public Dictionary<string, int> Quests { get; init; } = new();

    /// <summary>Gets the quests finished.</summary>
    public List<string> Completed { get; init; } = [];

    /// <summary>Gets all the experience ever earned.</summary>
    public int Experience { get; init; }

    /// <summary>Gets how many coins are carried.</summary>
    public int Coins { get; init; }

    /// <summary>Gets the treasure chests emptied.</summary>
    public List<string> Looted { get; init; } = [];

    /// <summary>Gets the charms worn, the longest worn first.</summary>
    public List<string> Worn { get; init; } = [];

    /// <summary>Gets the gear equipped, or null when nothing has ever been.</summary>
    public Loadout? Equipped { get; init; }

    /// <summary>Gets the traits trained, in the order they were.</summary>
    public List<string> Traits { get; init; } = [];

    /// <summary>Gets the traits discovered.</summary>
    public List<string> Learned { get; init; } = [];

    /// <summary>Gets the places visited.</summary>
    public List<string> Visited { get; init; } = [];

    /// <summary>Gets the areas on the map.</summary>
    public List<string> Revealed { get; init; } = [];

    /// <summary>Gets what is growing in each garden bed that is not bare.</summary>
    public Dictionary<string, Planting> Garden { get; init; } = new();

    /// <summary>Gets the item kept at hand.</summary>
    public string Selected { get; init; } = "healing";
}
