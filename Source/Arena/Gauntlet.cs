namespace Markwardt.PixelSidescroller;

/// <summary>The rules of a trial: waves come one at a time, with a breath between.</summary>
internal interface IGauntlet
{
    /// <summary>Gets where the trial stands.</summary>
    TrialState State { get; }

    /// <summary>Starts a trial.</summary>
    /// <param name="tier">Which one, from 1.</param>
    /// <param name="waves">How many waves it has.</param>
    void Begin(int tier, int waves);

    /// <summary>Lets time pass.</summary>
    /// <param name="cleared">Whether everything in the current wave has fallen.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    /// <returns>Whether the stage changed, which is when a wave is to be let out or the trial is won.</returns>
    bool Step(bool cleared, double delta);

    /// <summary>Takes on a trial as another machine reports it.</summary>
    /// <param name="state">The report.</param>
    void Adopt(TrialState state);

    /// <summary>Calls the trial off.</summary>
    void Reset();
}

/// <inheritdoc cref="IGauntlet" />
internal sealed class Gauntlet : IGauntlet
{
    private readonly double opening = 2;
    private readonly double breather = 3;
    private double wait;

    /// <inheritdoc />
    public TrialState State { get; private set; }

    /// <inheritdoc />
    public void Begin(int tier, int waves)
    {
        if (tier <= 0 || waves <= 0)
        {
            return;
        }

        State = new TrialState(tier, 0, waves, TrialStage.Gathering, 0);
        wait = opening;
    }

    /// <inheritdoc />
    public bool Step(bool cleared, double delta)
    {
        if (!State.Running)
        {
            return false;
        }

        State = State with { Seconds = State.Seconds + delta };
        if (State.Stage == TrialStage.Gathering)
        {
            wait -= delta;
            if (wait > 0)
            {
                return false;
            }

            State = State with { Stage = TrialStage.Fighting, Wave = State.Wave + 1 };
            return true;
        }

        if (!cleared)
        {
            return false;
        }

        wait = breather;
        State = State with { Stage = State.Wave >= State.Waves ? TrialStage.Won : TrialStage.Gathering };
        return true;
    }

    /// <inheritdoc />
    public void Adopt(TrialState state)
    {
        if (state.Stage != State.Stage)
        {
            wait = breather;
        }

        State = state;
    }

    /// <inheritdoc />
    public void Reset()
    {
        State = default;
        wait = 0;
    }
}
