namespace Markwardt.PixelSidescroller;

/// <summary>
/// A vent in the mire that breathes out marsh gas by turns. Breathing it for long poisons, and any flame sets the
/// cloud off, after which the vent is spent for a while.
/// </summary>
internal sealed partial class GasVent : Node2D
{
    private readonly double restTime = 3.5;
    private readonly double gatheredTime = 4.5;
    private readonly double spentTime = 14;
    private readonly double warning = 0.9;
    private readonly double thickening = 0.35;
    private double timer;
    private double age;

    /// <summary>Gets or sets how long after the rest it first gathers, so that neighbouring vents do not breathe as one.</summary>
    [Export]
    public double Delay { get; set; }

    /// <summary>Gets what it is doing.</summary>
    public VentState State { get; private set; }

    /// <summary>Gets the seconds left of that.</summary>
    public double Remaining => Math.Max(timer, 0);

    /// <summary>Gets the space the cloud fills while it is gathered.</summary>
    public Rect2 Cloud => new(Position.X - 22, Position.Y - 38, 44, 38);

    /// <summary>Gets the middle of the cloud, where it goes up from.</summary>
    public Vector2 Heart => Position + new Vector2(0, -18);

    /// <inheritdoc />
    public override void _Ready()
        => Restore();

    /// <summary>Quiets it, to begin its turns over.</summary>
    public void Restore()
    {
        State = VentState.Resting;
        timer = restTime + Delay;
        Picture();
    }

    /// <summary>Sets the cloud alight.</summary>
    /// <returns>Whether there was a cloud to catch.</returns>
    public bool Ignite()
    {
        if (State != VentState.Gathered)
        {
            return false;
        }

        State = VentState.Spent;
        timer = spentTime;
        Picture();
        return true;
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    public void Advance(double delta)
    {
        age += delta;
        timer -= delta;
        if (timer <= 0)
        {
            (State, timer) = State == VentState.Resting ? (VentState.Gathered, gatheredTime) : (VentState.Resting, restTime);
        }

        Picture();
    }

    /// <summary>Shows it as the simulating player reports it.</summary>
    /// <param name="state">What it is doing.</param>
    /// <param name="remaining">The seconds left of that.</param>
    /// <param name="delta">Seconds since the previous report.</param>
    public void Reflect(VentState state, double remaining, double delta)
    {
        if (!Enum.IsDefined(state) || !double.IsFinite(remaining))
        {
            return;
        }

        State = state;
        timer = Math.Clamp(remaining, 0, spentTime);
        age += delta;
        Picture();
    }

    // A thin wisp warns of what is coming before there is enough of it to harm.
    private void Picture()
    {
        if (GetNodeOrNull<Sprite2D>("Cloud") is not Sprite2D cloud)
        {
            return;
        }

        bool gathered = State == VentState.Gathered;
        cloud.Visible = gathered || (State == VentState.Resting && timer < warning);
        cloud.Frame = (int)(age * 6) % cloud.Hframes;
        float thickness = gathered ? (float)Math.Clamp((gatheredTime - timer) / thickening, 0.6, 1) : 0.35f;
        cloud.Modulate = new Color(1, 1, 1, thickness);
    }
}
