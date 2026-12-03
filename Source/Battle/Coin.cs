namespace Markwardt.PixelSidescroller;

/// <summary>A coin thrown out, which bounces, lies a moment and then flies to whoever is near enough.</summary>
internal sealed partial class Coin : Sprite2D
{
    private readonly float gravity = 700;
    private readonly double settle = 0.45;
    private readonly double patience = 4;
    private float pull;

    /// <summary>Gets or sets how close the one collecting has to be for it to fly to them.</summary>
    public float Reach { get; set; } = 72;

    /// <summary>Gets or sets its velocity in pixels per second.</summary>
    public Vector2 Velocity { get; set; }

    /// <summary>Gets or sets how many coins it stands for.</summary>
    public int Value { get; set; }

    /// <summary>Gets or sets the frame its spin starts on, so that a heap does not turn as one.</summary>
    public int Phase { get; set; }

    /// <summary>Gets how long it has been out.</summary>
    public double Age { get; private set; }

    /// <summary>Moves for one step.</summary>
    /// <param name="delta">Seconds since the previous step.</param>
    /// <param name="solid">Whether a point is inside the ground.</param>
    /// <param name="collector">Where the one collecting is.</param>
    /// <returns>Whether it has been collected.</returns>
    public bool Fly(double delta, Func<Vector2, bool> solid, Vector2 collector)
    {
        Age += delta;
        Frame = ((int)(Age * 11) + Phase) % Hframes;
        Vector2 toward = collector - Position;

        // One that nobody comes for goes to them in the end, so that none is lost down a pit.
        if (Age > settle && (pull > 0 || toward.Length() < Reach || Age > patience))
        {
            pull = Math.Min(pull + (900 * (float)delta), 440);
            float stride = pull * (float)delta;
            if (toward.Length() <= stride + 6)
            {
                return true;
            }

            Position += toward.Normalized() * stride;
            return false;
        }

        Velocity += new Vector2(0, gravity * (float)delta);
        Vector2 next = Position + (Velocity * (float)delta);
        Vector2 foot = new(0, 3);
        if (solid(new Vector2(next.X, Position.Y) + foot))
        {
            Velocity = new Vector2(-Velocity.X * 0.5f, Velocity.Y);
            next.X = Position.X;
        }

        if (solid(next + foot))
        {
            Velocity = Velocity.Y > 60 ? new Vector2(Velocity.X * 0.6f, -Velocity.Y * 0.4f) : Vector2.Zero;
            next.Y = Position.Y;
        }

        Position = next;
        return false;
    }
}
