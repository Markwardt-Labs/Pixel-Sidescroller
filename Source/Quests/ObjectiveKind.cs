namespace Markwardt.PixelSidescroller;

/// <summary>What a quest asks for.</summary>
internal enum ObjectiveKind
{
    /// <summary>Bring items, which are handed over.</summary>
    Collect,

    /// <summary>Bring down enemies of a kind while the quest is under way.</summary>
    Defeat,

    /// <summary>Go and talk to someone.</summary>
    Visit,

    /// <summary>Clear so many chambers of the Old Workings in one trip, while the quest is under way.</summary>
    Delve,
}
