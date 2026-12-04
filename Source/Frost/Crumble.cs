namespace Markwardt.PixelSidescroller;

/// <summary>
/// A ledge of rotten ice that holds for a moment after being stepped on and then falls away. It forms again in time,
/// but never on top of whoever is in the way. Placed at the middle of its top.
/// </summary>
internal sealed partial class Crumble : Node2D
{
    private readonly float half = 32;
    private readonly float thickness = 10;
    private readonly double holdTime = 0.6;
    private readonly double goneTime = 4;
    private double timer;
    private double shaking;

    /// <summary>Gets what it is doing.</summary>
    public CrumbleState State { get; private set; }

    /// <summary>Gets the space it fills while it is there.</summary>
    public Rect2 Space => new(Position.X - half, Position.Y, half * 2, thickness);

    /// <inheritdoc />
    public override void _Ready()
        => Picture();

    /// <summary>Gets whether feet rest on it.</summary>
    /// <param name="feet">Where they are.</param>
    /// <returns>Whether it is bearing them.</returns>
    public bool Bears(Vector2 feet) => State != CrumbleState.Fallen && Mathf.Abs(feet.X - Position.X) <= half + 6 && Mathf.Abs(feet.Y - Position.Y) <= 4;

    /// <summary>Puts a weight on it.</summary>
    /// <returns>Whether this set it cracking.</returns>
    public bool Tread()
    {
        if (State != CrumbleState.Whole)
        {
            return false;
        }

        State = CrumbleState.Cracking;
        timer = holdTime;
        Picture();
        return true;
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    /// <param name="obstructed">Whether someone is where it would form.</param>
    /// <returns>Whether it has just fallen away.</returns>
    public bool Advance(double delta, bool obstructed = false)
    {
        if (State == CrumbleState.Whole)
        {
            return false;
        }

        timer -= delta;
        shaking += delta;
        bool fell = false;
        if (State == CrumbleState.Cracking && timer <= 0)
        {
            State = CrumbleState.Fallen;
            timer = goneTime;
            fell = true;
        }
        else if (State == CrumbleState.Fallen && timer <= 0 && !obstructed)
        {
            State = CrumbleState.Whole;
        }

        Picture();
        return fell;
    }

    /// <summary>Makes it whole again at once.</summary>
    public void Restore()
    {
        State = CrumbleState.Whole;
        timer = 0;
        shaking = 0;
        Picture();
    }

    // A tremble is a pixel to either side, whole so that the art stays on the grid.
    private void Picture()
    {
        if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D sprite)
        {
            sprite.Visible = State != CrumbleState.Fallen;
            sprite.Frame = Math.Min((int)State, sprite.Hframes - 1);
            sprite.Position = new Vector2(State != CrumbleState.Cracking ? 0 : (int)(shaking * 24) % 2 == 0 ? 1 : -1, 0);
        }

        // Asked in the middle of a physics step, the shape may only be switched once it is over.
        GetNodeOrNull<CollisionShape2D>("Body/Shape")?.SetDeferred(CollisionShape2D.PropertyName.Disabled, State == CrumbleState.Fallen);
    }
}
