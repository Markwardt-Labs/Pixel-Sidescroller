namespace Markwardt.PixelSidescroller;

/// <summary>
/// How long each part of one blow of a combo lasts, in seconds before the weapon's pace. The move set and the
/// animator both read it, so the blow lands on the frame that shows it.
/// </summary>
internal sealed record SwingBeats
{
    /// <summary>Gets the beats of the cut, the rising back cut and the finisher, in that order.</summary>
    public static IReadOnlyList<SwingBeats> Combo { get; } =
    [
        new() { Raise = 0.08, Hold = 0.16, Smear = 0.08, Follow = 0.16, Recover = 0.12 },
        new() { Raise = 0, Hold = 0.16, Smear = 0.08, Follow = 0.16, Recover = 0.12 },
        new() { Raise = 0.08, Hold = 0.24, Smear = 0.08, Follow = 0.24, Recover = 0.16 },
    ];

    /// <summary>Gets the time taken to bring the weapon up.</summary>
    public required double Raise { get; init; }

    /// <summary>Gets the time the weapon is held wound up.</summary>
    public required double Hold { get; init; }

    /// <summary>Gets the time the blow itself is shown, which starts as it lands.</summary>
    public required double Smear { get; init; }

    /// <summary>Gets the time the follow-through is held.</summary>
    public required double Follow { get; init; }

    /// <summary>Gets the time taken to return to the ready, which a queued blow cuts short.</summary>
    public required double Recover { get; init; }

    /// <summary>Gets the length of the whole blow.</summary>
    public double Length => Raise + Hold + Smear + Follow + Recover;

    /// <summary>Gets how far through the blow it lands, from 0 to 1.</summary>
    public double Impact => (Raise + Hold) / Length;

    /// <summary>Gets how far through the blow the recovery starts, from 0 to 1.</summary>
    public double Settle => (Length - Recover) / Length;

    /// <summary>Tells which part of the blow is under way.</summary>
    /// <param name="progress">How far through the blow, from 0 to 1.</param>
    /// <returns>0 raise, 1 hold, 2 smear, 3 follow-through or 4 recover.</returns>
    public int Beat(float progress)
    {
        double time = progress * Length;
        if (time < Raise)
        {
            return 0;
        }

        if (progress < (float)Impact)
        {
            return 1;
        }

        if (time < Raise + Hold + Smear)
        {
            return 2;
        }

        return progress < (float)Settle ? 3 : 4;
    }
}
