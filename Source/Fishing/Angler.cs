namespace Markwardt.PixelSidescroller;

/// <summary>The rules of fishing: when the line is nibbled and bitten, and what comes up.</summary>
internal interface IAngler
{
    /// <summary>Gets what the line is doing.</summary>
    AnglerState State { get; }

    /// <summary>Puts the line out.</summary>
    /// <param name="waters">What is being fished.</param>
    /// <param name="rain">Whether rain is falling on it, which brings bites sooner and eels up.</param>
    void Cast(Waters waters, bool rain);

    /// <summary>Advances time.</summary>
    /// <param name="delta">Seconds since the previous step.</param>
    /// <param name="pulled">Whether the line was pulled in this step.</param>
    /// <returns>What came of it; a catch ends with no line out, anything else leaves it there.</returns>
    FishingStep Step(double delta, bool pulled);

    /// <summary>Takes the line in.</summary>
    void Stop();
}

/// <inheritdoc cref="IAngler" />
internal sealed class Angler : IAngler
{
    private readonly double biteTime = 0.7;
    private readonly double nibbleTime = 0.22;
    private Waters waters;
    private bool rain;
    private double left;
    private int nibbles;

    /// <summary>Gets or sets where the chances come from, each from 0 up to 1.</summary>
    public Func<double> Roll { get; set; } = Random.Shared.NextDouble;

    /// <inheritdoc />
    public AnglerState State { get; private set; }

    /// <inheritdoc />
    public void Cast(Waters waters, bool rain)
    {
        this.waters = waters;
        this.rain = rain;
        Settle();
    }

    /// <inheritdoc />
    public FishingStep Step(double delta, bool pulled)
    {
        if (State == AnglerState.Idle)
        {
            return default;
        }

        if (pulled)
        {
            if (State == AnglerState.Bite)
            {
                State = AnglerState.Idle;
                return new FishingStep(FishingOutcome.Caught, Pick());
            }

            Settle();
            return new FishingStep(FishingOutcome.Scared);
        }

        left -= delta;
        if (left > 0)
        {
            return default;
        }

        switch (State)
        {
            case AnglerState.Waiting when nibbles > 0:
                nibbles--;
                State = AnglerState.Nibble;
                left = nibbleTime;
                break;
            case AnglerState.Waiting:
                State = AnglerState.Bite;
                left = biteTime;
                break;
            case AnglerState.Nibble:
                State = AnglerState.Waiting;
                left = 0.5 + Roll();
                break;
            default:
                Settle();
                return new FishingStep(FishingOutcome.Escaped);
        }

        return default;
    }

    /// <inheritdoc />
    public void Stop() => State = AnglerState.Idle;

    private void Settle()
    {
        State = AnglerState.Waiting;
        left = (1.2 + (Roll() * 3)) * (rain ? 0.5 : 1);
        nibbles = (int)(Roll() * 3);
    }

    private string Pick()
    {
        List<(string Item, double Weight)> lives = waters switch
        {
            Waters.Cave => [("glowfin", 65), ("minnow", 25), ("boot", 10)],
            Waters.Ice => [("char", 60), ("minnow", 28), ("boot", 12)],
            Waters.Mire => [("mudeel", 56), ("minnow", 22), ("boot", 22)],
            _ => [("minnow", 50), ("trout", 33), ("boot", 12), ("goldscale", 5)],
        };
        if (rain && waters == Waters.River)
        {
            lives.Add(("eel", 35));
        }

        double at = Roll() * lives.Sum(entry => entry.Weight);
        foreach ((string item, double weight) in lives)
        {
            at -= weight;
            if (at < 0)
            {
                return item;
            }
        }

        return lives[^1].Item;
    }
}
