namespace Markwardt.PixelSidescroller;

/// <summary>
/// Spikes set in a floor, which sink, show their points and drive up in an unchanging round. Every set in a level
/// keeps the same time, each starting its round a little apart from the others.
/// </summary>
internal sealed partial class Spikes : Node2D
{
    private readonly double downTime = 1.5;
    private readonly double warnTime = 0.5;
    private readonly double upTime = 0.8;

    /// <summary>Gets or sets how far through its round it starts, in seconds.</summary>
    [Export]
    public double Delay { get; set; }

    /// <summary>Gets how long one round takes.</summary>
    public double Period => downTime + warnTime + upTime;

    /// <summary>Gets what it is doing.</summary>
    public SpikeState State { get; private set; }

    /// <summary>Gets the space the raised spikes fill.</summary>
    public Rect2 Teeth => new(Position.X - 14, Position.Y - 12, 28, 12);

    /// <summary>Gets which round it is on.</summary>
    /// <param name="clock">The level's time in seconds.</param>
    /// <returns>The count of rounds, by which one rise is told from the next.</returns>
    public int Round(double clock) => (int)Math.Floor((clock + Delay) / Period);

    /// <summary>Gets what it is doing at a time.</summary>
    /// <param name="clock">The level's time in seconds.</param>
    /// <returns>The state.</returns>
    public SpikeState At(double clock)
    {
        double into = clock + Delay - (Round(clock) * Period);
        return into < downTime ? SpikeState.Down : into < downTime + warnTime ? SpikeState.Warning : SpikeState.Up;
    }

    /// <summary>Brings it to a time.</summary>
    /// <param name="clock">The level's time in seconds.</param>
    /// <returns>Whether it has just driven up.</returns>
    public bool Keep(double clock)
    {
        SpikeState now = At(clock);
        bool rose = now == SpikeState.Up && State != SpikeState.Up;
        State = now;
        if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D sprite)
        {
            sprite.Frame = (int)now;
        }

        return rose;
    }
}
