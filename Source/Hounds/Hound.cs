namespace Markwardt.PixelSidescroller;

/// <summary>A dog at someone's heels, which can be sent ahead to a spot it has smelled out.</summary>
internal sealed partial class Hound : Node2D
{
    private readonly int walkRow = 0;
    private readonly int idleRow = 1;
    private readonly double walkRate = 11;
    private readonly double wagRate = 9;
    private readonly float nosing = 150;
    private readonly float noseAhead = 16;
    private readonly float leap = 64;
    private Sprite2D? sprite;
    private double clock;
    private double still;
    private bool sought;

    /// <summary>Gets or sets how the hound follows.</summary>
    [Inject]
    public ITrail? Trail { get; set; }

    /// <summary>Gets or sets the hound's art, loaded when no sheet has been handed over.</summary>
    [Inject(HoundKeys.Biscuit)]
    public IAsset<Texture2D>? Art { get; set; }

    /// <summary>Gets or sets its sheet: a row of walking over a row of standing.</summary>
    public Texture2D? Sheet { get; set; }

    /// <summary>Gets the sheet it is drawn from, once there is one.</summary>
    public Texture2D? Texture => sprite?.Texture;

    /// <summary>Gets whether it has reached the spot it was last sent to.</summary>
    public bool Arrived { get; private set; }

    /// <inheritdoc />
    public override async void _Ready()
    {
        sprite = this.Add(new Sprite2D { Name = "Sprite", Centered = false, Offset = new Vector2(-20, -32), Hframes = 6, Vframes = 2, Texture = Sheet });
        if (Sheet is null && Art is not null)
        {
            Texture2D loaded = await Art.Load();
            if (IsInstanceValid(this))
            {
                sprite.Texture = loaded;
            }
        }
    }

    /// <summary>Puts it somewhere at once, as on arriving in a place.</summary>
    /// <param name="at">Where its owner is.</param>
    public void Place(Vector2 at)
    {
        Trail?.Reset(at);
        Position = at;
        sought = false;
        Arrived = false;
        if (IsInsideTree())
        {
            ResetPhysicsInterpolation();
        }
    }

    /// <summary>Comes along behind its owner for one step.</summary>
    /// <param name="owner">Where they are.</param>
    /// <param name="grounded">Whether they stand on something.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    public void Follow(Vector2 owner, bool grounded, double delta)
    {
        if (Trail is null)
        {
            return;
        }

        if (sought)
        {
            Trail.Rejoin(Position, owner);
            sought = false;
        }

        Arrived = false;
        Trail.Follow(owner, grounded, delta);
        Go(Trail.At, owner.X, delta);
    }

    /// <summary>Goes to put its nose to a spot for one step, whatever its owner is doing.</summary>
    /// <param name="spot">The spot.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    public void Seek(Vector2 spot, double delta)
    {
        sought = true;

        // It stops with its nose over the spot, on whichever side it came from.
        float side = Math.Sign(Position.X - spot.X);
        Vector2 stand = spot + new Vector2((side == 0 ? -1 : side) * noseAhead, 0);
        Go(Position.MoveToward(stand, nosing * (float)delta), spot.X, delta);
        Arrived = Position.DistanceTo(stand) < 1;
    }

    // Faces the way it moves, and when it stops, whatever it has its mind on.
    private void Go(Vector2 to, float interest, double delta)
    {
        if (sprite is null)
        {
            Position = to;
            return;
        }

        Vector2 moved = to - Position;

        // Too far for one step: it was put there.
        if (moved.Length() > leap)
        {
            Position = to;
            ResetPhysicsInterpolation();
            return;
        }

        Position = to;
        bool walking = moved.Length() > 0.2f;
        still = walking ? 0 : still + delta;
        clock += delta;
        if (Math.Abs(moved.X) > 0.2f)
        {
            sprite.FlipH = moved.X < 0;
        }
        else if (still > 0.2 && Math.Abs(interest - to.X) > 8)
        {
            sprite.FlipH = interest < to.X;
        }

        // A moment's halt between two steps is not worth changing the pose for.
        bool idle = still > 0.1;
        sprite.Frame = ((idle ? idleRow : walkRow) * sprite.Hframes) + ((int)(clock * (idle ? wagRate : walkRate)) % sprite.Hframes);
    }
}
