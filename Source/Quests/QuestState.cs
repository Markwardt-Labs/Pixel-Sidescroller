namespace Markwardt.PixelSidescroller;

/// <summary>How far a quest has got.</summary>
internal enum QuestState
{
    /// <summary>Not on offer yet, because another quest comes first; also no quest at all.</summary>
    Locked,

    /// <summary>Its giver will ask for it.</summary>
    Offered,

    /// <summary>Taken on and not yet done.</summary>
    Active,

    /// <summary>Done and waiting to be reported.</summary>
    Ready,

    /// <summary>Reported and rewarded.</summary>
    Done,
}
