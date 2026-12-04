namespace Markwardt.PixelSidescroller;

/// <summary>How far a trial in the pit has got.</summary>
internal enum TrialStage
{
    /// <summary>No trial is on.</summary>
    Idle,

    /// <summary>A breath is being drawn before the next wave.</summary>
    Gathering,

    /// <summary>A wave is out.</summary>
    Fighting,

    /// <summary>Every wave has fallen.</summary>
    Won,
}
