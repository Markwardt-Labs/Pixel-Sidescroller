namespace Markwardt.PixelSidescroller;

/// <summary>Where a trial stands.</summary>
/// <param name="Tier">Which trial it is, from 1; 0 for none.</param>
/// <param name="Wave">The wave that is out or has just fallen, from 1; 0 before the first.</param>
/// <param name="Waves">How many waves it has.</param>
/// <param name="Stage">How far it has got.</param>
/// <param name="Seconds">How long it has run.</param>
internal readonly record struct TrialState(int Tier, int Wave, int Waves, TrialStage Stage, double Seconds)
{
    /// <summary>Gets whether it is under way.</summary>
    public bool Running => Stage is TrialStage.Gathering or TrialStage.Fighting;
}
