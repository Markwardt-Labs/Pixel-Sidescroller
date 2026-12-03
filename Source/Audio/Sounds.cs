namespace Markwardt.PixelSidescroller;

/// <summary>Where the game asks for sound effects, so that nothing that makes a noise has to know how it is played.</summary>
internal interface ISounds
{
    /// <summary>Raised when an effect is asked for.</summary>
    event Action<Sound>? Played;

    /// <summary>Asks for an effect.</summary>
    /// <param name="sound">The effect.</param>
    void Play(Sound sound);
}

/// <inheritdoc cref="ISounds" />
internal sealed class Sounds : ISounds
{
    /// <inheritdoc />
    public event Action<Sound>? Played;

    /// <inheritdoc />
    public void Play(Sound sound) => Played?.Invoke(sound);
}
