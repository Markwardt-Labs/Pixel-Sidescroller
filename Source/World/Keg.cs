namespace Markwardt.PixelSidescroller;

/// <summary>
/// A keg of blasting powder. A blow or a shot lights its fuse, and it goes up a moment later, taking whatever is
/// about with it. Another is rolled into its place in time.
/// </summary>
internal sealed partial class Keg : Node2D
{
    private readonly double fuseTime = 1.2;
    private readonly double chainTime = 0.15;
    private readonly double restockTime = 90;
    private double timer;
    private double burning;

    /// <summary>Gets what it is doing.</summary>
    public KegState State { get; private set; }

    /// <summary>Gets the seconds left of the fuse, or until another stands here.</summary>
    public double Remaining => Math.Max(timer, 0);

    /// <summary>Gets the number of the player who lit it, or 0 for nobody.</summary>
    public int Lighter { get; private set; }

    /// <summary>Gets where whoever lit it stood, by which a warded enemy judges the blast.</summary>
    public float Ward { get; private set; }

    /// <summary>Gets the space it fills while it is there, which is what a blow has to reach.</summary>
    public Rect2 Body => new(Position.X - 11, Position.Y - 28, 22, 28);

    /// <summary>
    /// Gets what a shot has to meet, which reaches above the keg, since arrows and bolts leave the hand higher than
    /// its head.
    /// </summary>
    public Rect2 Mark => new(Body.Position.X, Position.Y - 36, Body.Size.X, 36);

    /// <summary>Gets the middle of it, where it bursts from.</summary>
    public Vector2 Heart => Position + new Vector2(0, -12);

    /// <inheritdoc />
    public override void _Ready()
        => Picture();

    /// <summary>Sets the fuse burning.</summary>
    /// <param name="lighter">The number of the player who lit it, or 0 for nobody.</param>
    /// <param name="ward">Where they stood.</param>
    /// <param name="quick">Whether flame or another blast did it, which leaves hardly a moment.</param>
    /// <returns>Whether it was standing, and so has just caught.</returns>
    public bool Light(int lighter, float ward, bool quick = false)
    {
        if (State == KegState.Gone)
        {
            return false;
        }

        if (State == KegState.Lit)
        {
            if (quick)
            {
                timer = Math.Min(timer, chainTime);
            }

            return false;
        }

        State = KegState.Lit;
        timer = quick ? chainTime : fuseTime;
        burning = 0;
        Lighter = lighter;
        Ward = ward;
        Picture();
        return true;
    }

    /// <summary>Puts the fuse out.</summary>
    /// <returns>Whether it was burning.</returns>
    public bool Snuff()
    {
        if (State != KegState.Lit)
        {
            return false;
        }

        Restore();
        return true;
    }

    /// <summary>Stands a whole one in its place.</summary>
    public void Restore()
    {
        State = KegState.Standing;
        timer = 0;
        burning = 0;
        Lighter = 0;
        Picture();
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    /// <returns>Whether the fuse has just reached the powder.</returns>
    public bool Advance(double delta)
    {
        if (State == KegState.Standing)
        {
            return false;
        }

        timer -= delta;
        burning += delta;
        if (timer > 0)
        {
            Picture();
            return false;
        }

        if (State == KegState.Gone)
        {
            Restore();
            return false;
        }

        State = KegState.Gone;
        timer = restockTime;
        Picture();
        return true;
    }

    /// <summary>Shows it as the simulating player reports it.</summary>
    /// <param name="state">What it is doing.</param>
    /// <param name="remaining">The seconds left of that.</param>
    /// <param name="delta">Seconds since the previous report.</param>
    public void Reflect(KegState state, double remaining, double delta)
    {
        if (!Enum.IsDefined(state) || !double.IsFinite(remaining))
        {
            return;
        }

        State = state;
        timer = Math.Clamp(remaining, 0, restockTime);
        burning += delta;
        Picture();
    }

    // The sheet holds it standing, then the two faces of the burning fuse.
    private void Picture()
    {
        if (GetNodeOrNull<Sprite2D>("Sprite") is not Sprite2D sprite)
        {
            return;
        }

        sprite.Visible = State != KegState.Gone;
        sprite.Frame = State != KegState.Lit ? 0 : 1 + ((int)(burning * 10) % 2);
    }
}
