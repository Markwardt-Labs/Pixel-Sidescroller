namespace Markwardt.PixelSidescroller;

/// <summary>
/// A spike of rock hanging loose from a roof. Placed at the underside of the rock, it trembles when walked under
/// and then falls; struck, it falls at once. Another grows in its place in time.
/// </summary>
internal sealed partial class Dripstone : Node2D
{
    private readonly double trembleTime = 0.45;
    private readonly double regrowTime = 25;
    private readonly float gravity = 900;
    private readonly float firstSpeed = 60;
    private readonly float length = 26;
    private double timer;
    private double shaking;
    private float speed;

    /// <summary>Gets what it is doing.</summary>
    public DripState State { get; private set; }

    /// <summary>Gets how far it has fallen.</summary>
    public float Drop { get; private set; }

    /// <summary>Gets whether it is still up, where something can knock it down.</summary>
    public bool Up => State is DripState.Hanging or DripState.Loose;

    /// <summary>Gets the space it fills.</summary>
    public Rect2 Body => new(Position.X - 6, Position.Y + Drop, 12, length);

    /// <summary>Gets its lowest point.</summary>
    public Vector2 Tip => Position + new Vector2(0, Drop + length);

    /// <summary>Gets the space that hurts what it falls on.</summary>
    public Rect2 Point => new(Position.X - 5, Position.Y + Drop + length - 12, 10, 12);

    /// <inheritdoc />
    public override void _Ready()
        => Picture();

    /// <summary>Sets it trembling.</summary>
    /// <returns>Whether it was hanging.</returns>
    public bool Loosen()
    {
        if (State != DripState.Hanging)
        {
            return false;
        }

        State = DripState.Loose;
        timer = trembleTime;
        Picture();
        return true;
    }

    /// <summary>Brings it away from the roof at once, if it is still up.</summary>
    public void Fall()
    {
        if (!Up)
        {
            return;
        }

        State = DripState.Falling;
        speed = firstSpeed;
        Picture();
    }

    /// <summary>Breaks it where it is.</summary>
    public void Shatter()
    {
        State = DripState.Gone;
        timer = regrowTime;
        Drop = 0;
        speed = 0;
        Picture();
    }

    /// <summary>Hangs a whole one in its place.</summary>
    public void Restore()
    {
        State = DripState.Hanging;
        timer = 0;
        Drop = 0;
        speed = 0;
        Picture();
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    public void Advance(double delta)
    {
        switch (State)
        {
            case DripState.Loose:
                timer -= delta;
                shaking += delta;
                if (timer <= 0)
                {
                    Fall();
                    return;
                }

                break;
            case DripState.Falling:
                speed += gravity * (float)delta;
                Drop += speed * (float)delta;
                break;
            case DripState.Gone:
                timer -= delta;
                if (timer <= 0)
                {
                    Restore();
                }

                return;
            default:
                return;
        }

        Picture();
    }

    /// <summary>Shows it as the simulating player reports it.</summary>
    /// <param name="state">What it is doing.</param>
    /// <param name="drop">How far it has fallen.</param>
    /// <param name="delta">Seconds since the previous report.</param>
    public void Reflect(DripState state, float drop, double delta)
    {
        if (!Enum.IsDefined(state) || !float.IsFinite(drop))
        {
            return;
        }

        // Should this machine take over, what is under way carries on rather than ending at once.
        if (state != State)
        {
            timer = state == DripState.Loose ? trembleTime : regrowTime;
            speed = firstSpeed;
        }

        State = state;
        Drop = Math.Clamp(drop, 0, 2000);
        shaking += delta;
        Picture();
    }

    // A tremble is a pixel to either side, whole so that the art stays on the grid.
    private void Picture()
    {
        if (GetNodeOrNull<Sprite2D>("Sprite") is not Sprite2D sprite)
        {
            return;
        }

        sprite.Visible = State != DripState.Gone;
        float jitter = State != DripState.Loose ? 0 : (int)(shaking * 24) % 2 == 0 ? 1 : -1;
        Vector2 at = new(jitter, Drop);
        bool jumped = Math.Abs(sprite.Position.Y - at.Y) > 40 || State == DripState.Loose;
        sprite.Position = at;
        if (jumped)
        {
            sprite.ResetPhysicsInterpolation();
        }
    }
}
