namespace Markwardt.PixelSidescroller;

/// <summary>A pot that breaks at a blow, spilling what is in it, and is stood up again in time.</summary>
internal sealed partial class Urn : Node2D
{
    private readonly double mendTime = 180;
    private double mending;

    /// <summary>Gets or sets the coins inside.</summary>
    [Export]
    public int Coins { get; set; }

    /// <summary>Gets or sets the item inside; empty for none.</summary>
    [Export]
    public string Item { get; set; } = string.Empty;

    /// <summary>Gets or sets how many of the item are inside.</summary>
    [Export]
    public int Amount { get; set; }

    /// <summary>Gets or sets which pot it is: 0 for the tall urn, 1 for the squat jar.</summary>
    [Export]
    public int Look { get; set; }

    /// <summary>Gets whether it still stands.</summary>
    public bool Whole => mending <= 0;

    /// <summary>Gets the seconds until it stands again.</summary>
    public double Remaining => Math.Max(mending, 0);

    /// <summary>Gets the space it fills while whole, which is what a blow has to reach.</summary>
    public Rect2 Body => Look == 0 ? new Rect2(Position.X - 8, Position.Y - 21, 16, 21) : new Rect2(Position.X - 9, Position.Y - 16, 18, 16);

    /// <summary>
    /// Gets what a shot has to meet, which reaches above the pot, since arrows and bolts leave the hand higher than
    /// its rim.
    /// </summary>
    public Rect2 Mark => new(Body.Position.X, Position.Y - 34, Body.Size.X, 34);

    /// <summary>Gets the color its shards fly in.</summary>
    public Color Clay => Look == 0 ? new Color(0.69f, 0.4f, 0.19f) : new Color(0.3f, 0.5f, 0.64f);

    /// <inheritdoc />
    public override void _Ready()
        => Picture();

    /// <summary>Breaks it.</summary>
    /// <returns>Whether it was whole.</returns>
    public bool Smash()
    {
        if (!Whole)
        {
            return false;
        }

        mending = mendTime;
        Picture();
        return true;
    }

    /// <summary>Marks it broken elsewhere.</summary>
    /// <param name="seconds">How long until it stands again.</param>
    public void Wither(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0)
        {
            return;
        }

        mending = Math.Min(seconds, mendTime);
        Picture();
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    public void Mend(double delta)
    {
        if (Whole)
        {
            return;
        }

        mending -= delta;
        if (Whole)
        {
            Picture();
        }
    }

    // The sheet holds each pot followed by its shards.
    private void Picture()
    {
        if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D sprite)
        {
            sprite.Frame = (Look * 2) + (Whole ? 0 : 1);
        }
    }
}
