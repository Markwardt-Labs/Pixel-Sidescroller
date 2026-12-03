namespace Markwardt.PixelSidescroller;

/// <summary>The lasting effects now on the player.</summary>
internal interface IBuffs
{
    /// <summary>Gets the seconds an effect has left.</summary>
    /// <param name="buff">The effect.</param>
    /// <returns>The time, or 0 when not in effect.</returns>
    double Remaining(Buff buff);

    /// <summary>Starts an effect, or renews it.</summary>
    /// <param name="buff">The effect.</param>
    /// <param name="seconds">For how long.</param>
    void Apply(Buff buff, double seconds);

    /// <summary>Ends one effect.</summary>
    /// <param name="buff">The effect.</param>
    void End(Buff buff);

    /// <summary>Counts effects down.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    void Tick(double delta);

    /// <summary>Ends every effect.</summary>
    void Clear();
}

/// <inheritdoc cref="IBuffs" />
internal sealed class Buffs : IBuffs
{
    private readonly Dictionary<Buff, double> left = new();

    /// <inheritdoc />
    public double Remaining(Buff buff) => left.GetValueOrDefault(buff);

    /// <inheritdoc />
    public void Apply(Buff buff, double seconds) => left[buff] = Math.Max(Remaining(buff), seconds);

    /// <inheritdoc />
    public void End(Buff buff) => left.Remove(buff);

    /// <inheritdoc />
    public void Tick(double delta)
    {
        foreach (Buff buff in left.Keys.ToList())
        {
            left[buff] = Math.Max(left[buff] - delta, 0);
        }
    }

    /// <inheritdoc />
    public void Clear() => left.Clear();
}
