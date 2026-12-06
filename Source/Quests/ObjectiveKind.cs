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

    /// <summary>Done once the flags named in the target, a comma-separated list, are set: as many as the count.</summary>
    Flag,

    /// <summary>Done once the place named in the target has been reached.</summary>
    Arrive,
}
