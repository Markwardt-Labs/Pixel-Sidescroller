namespace Markwardt.PixelSidescroller;

/// <summary>
/// A crack in the burnt ground that rests, spits and then throws up a column of flame in an unchanging round. Every vent
/// in a level keeps the same time as its spikes, each starting its round a little apart from the others.
/// </summary>
internal sealed partial class FlameVent : Node2D
{
    private readonly double restTime = 2.2;
    private readonly double warnTime = 0.8;
    private readonly double burnTime = 1.1;
    private readonly double flickerRate = 12;

    /// <summary>Gets or sets how far through its round it starts, in seconds.</summary>
    [Export]
    public double Delay { get; set; }

    /// <summary>Gets how long one round takes.</summary>
    public double Period => restTime + warnTime + burnTime;

    /// <summary>Gets what it is doing.</summary>
    public FlameState State { get; private set; }

    /// <summary>Gets the space the column of flame fills while it burns.</summary>
    public Rect2 Column => new(Position.X - 9, Position.Y - 50, 18, 50);

    /// <summary>Gets which round it is on.</summary>
    /// <param name="clock">The level's time in seconds.</param>
    /// <returns>The count of rounds, by which one eruption is told from the next.</returns>
    public int Round(double clock) => (int)Math.Floor((clock + Delay) / Period);

    /// <summary>Gets what it is doing at a time.</summary>
    /// <param name="clock">The level's time in seconds.</param>
    /// <returns>The state.</returns>
    public FlameState At(double clock)
    {
        double into = Into(clock);
        return into < restTime ? FlameState.Resting : into < restTime + warnTime ? FlameState.Spitting : FlameState.Burning;
    }

    /// <summary>Brings it to a time.</summary>
    /// <param name="clock">The level's time in seconds.</param>
    /// <returns>Whether it has just gone up.</returns>
    public bool Keep(double clock)
    {
        FlameState now = At(clock);
        bool rose = now == FlameState.Burning && State != FlameState.Burning;
        State = now;
        if (GetNodeOrNull<Sprite2D>("Flame") is Sprite2D flame)
        {
            // The first four frames are the column; the last two the sputter that comes before it.
            int beat = (int)(Into(clock) * flickerRate);
            flame.Visible = now != FlameState.Resting;
            flame.Frame = now == FlameState.Burning ? beat % 4 : 4 + (beat % 2);
        }

        return rose;
    }

    private double Into(double clock) => clock + Delay - (Round(clock) * Period);
}
