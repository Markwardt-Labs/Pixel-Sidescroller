namespace Markwardt.PixelSidescroller;

/// <summary>Times a fade to black and back, during which the location is swapped.</summary>
internal interface IFade
{
    /// <summary>Gets whether a fade is under way.</summary>
    bool Running { get; }

    /// <summary>Gets how black the screen is, from 0 to 1.</summary>
    float Opacity { get; }

    /// <summary>Begins a fade.</summary>
    void Start();

    /// <summary>Advances the fade.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    /// <returns>True on the one update where the screen has just turned fully black.</returns>
    bool Advance(double delta);
}

/// <inheritdoc cref="IFade" />
[Transient]
internal sealed class Fade : IFade
{
    private readonly double half = 0.2;
    private double elapsed;
    private bool dark;

    /// <inheritdoc />
    public bool Running { get; private set; }

    /// <inheritdoc />
    public float Opacity => Running ? (float)Math.Clamp(1 - (Math.Abs(elapsed - half) / half), 0, 1) : 0;

    /// <inheritdoc />
    public void Start()
    {
        elapsed = 0;
        dark = false;
        Running = true;
    }

    /// <inheritdoc />
    public bool Advance(double delta)
    {
        if (!Running)
        {
            return false;
        }

        elapsed += delta;
        if (!dark && elapsed >= half)
        {
            elapsed = half;
            dark = true;
            return true;
        }

        Running = elapsed < half * 2;
        return false;
    }
}
