namespace Markwardt.PixelSidescroller;

/// <summary>The cold of the high country working into the player, and what holds it off.</summary>
internal interface IExposure
{
    /// <summary>Gets how far the cold has got in, from 0 when warm to 1.</summary>
    float Chill { get; }

    /// <summary>
    /// Gets whether the cold has got all the way in. It stays so until the player has warmed through a good way.
    /// </summary>
    bool Frostbitten { get; }

    /// <summary>Lets the cold work, or wear off.</summary>
    /// <param name="climate">What is round the player.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    void Step(Climate climate, double delta);

    /// <summary>Adds a sudden chill, as a snowball down the neck does.</summary>
    /// <param name="amount">How much, as a share of what frostbite takes.</param>
    void Numb(float amount);

    /// <summary>Warms right through.</summary>
    void Reset();
}

/// <inheritdoc cref="IExposure" />
internal sealed class Exposure : IExposure
{
    private readonly float freezeSeconds = 75;
    private readonly float thawSeconds = 4;
    private readonly float warmedSeconds = 12;
    private readonly float nightBite = 0.5f;
    private readonly float thawedBelow = 0.75f;
    private Climate around;

    /// <inheritdoc />
    public float Chill { get; private set; }

    /// <inheritdoc />
    public bool Frostbitten { get; private set; }

    /// <inheritdoc />
    public void Step(Climate climate, double delta)
    {
        around = climate;
        float rate = !climate.Cold || climate.ByFire || climate.Warded ? -1 / thawSeconds
            : climate.Warmed ? -1 / warmedSeconds
            : (1 + climate.Storm) * (1 + (nightBite * climate.Night)) * Math.Max(1 - climate.Insulation, 0) / freezeSeconds;
        Set(Chill + (rate * (float)delta));
    }

    /// <inheritdoc />
    public void Numb(float amount)
    {
        if (!around.Warded)
        {
            // A draught in the belly takes the edge off.
            Set(Chill + (amount * (around.Warmed ? 0.5f : 1) * Math.Max(1 - around.Insulation, 0)));
        }
    }

    /// <inheritdoc />
    public void Reset()
    {
        Chill = 0;
        Frostbitten = false;
    }

    private void Set(float chill)
    {
        Chill = Math.Clamp(chill, 0, 1);
        Frostbitten = Chill >= 1 || (Frostbitten && Chill >= thawedBelow);
    }
}
