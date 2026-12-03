namespace Markwardt.PixelSidescroller;

/// <summary>What became of a blow aimed at the player.</summary>
internal enum HitOutcome
{
    /// <summary>The player could not be hurt just then.</summary>
    Ignored,

    /// <summary>Turned aside by a perfectly timed block.</summary>
    Parried,

    /// <summary>Taken on the guard.</summary>
    Blocked,

    /// <summary>Broke through the guard.</summary>
    GuardBroken,

    /// <summary>Landed.</summary>
    Hurt,

    /// <summary>Landed and defeated the player.</summary>
    Died,

    /// <summary>Would have defeated the player, who stood anyway.</summary>
    Rallied,
}
