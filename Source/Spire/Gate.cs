namespace Markwardt.PixelSidescroller;

/// <summary>
/// A portcullis, shut until something of its <see cref="Link"/> raises it. It never comes down on anyone standing
/// under it. Placed at the middle of its foot.
/// </summary>
internal sealed partial class Gate : Node2D
{
    private readonly float half = 8;
    private readonly float speed = 220;
    private readonly float passable = 0.75f;
    private readonly float showing = 14;
    private float lift;

    /// <summary>Gets or sets what raises it.</summary>
    [Export]
    public string Link { get; set; } = string.Empty;

    /// <summary>Gets or sets which chamber of the Old Workings it seals until cleared; 0 for one its link works.</summary>
    [Export]
    public int Seals { get; set; }

    /// <summary>Gets or sets how tall it stands when shut, in pixels.</summary>
    [Export]
    public int Height { get; set; } = 160;

    /// <summary>Gets how far it has risen, from 0 shut to 1 clear.</summary>
    public float Raised => Travel > 0 ? lift / Travel : 1;

    // Its teeth stay in sight overhead, to show where it hangs.
    private float Travel => Math.Max(Height - showing, 0);

    /// <summary>Gets whether it bars the way.</summary>
    public bool Bars => Raised < passable;

    /// <summary>Gets the space it fills when shut.</summary>
    public Rect2 Frame => new(Position.X - half, Position.Y - Height, half * 2, Height);

    /// <inheritdoc />
    public override void _Ready()
        => Picture();

    /// <summary>Moves it toward where it is wanted.</summary>
    /// <param name="open">Whether it is wanted open.</param>
    /// <param name="obstructed">Whether someone is under it.</param>
    /// <param name="delta">Seconds since the previous update.</param>
    /// <returns>Whether it has just started or stopped barring the way.</returns>
    public bool Advance(bool open, bool obstructed, double delta)
    {
        bool barred = Bars;
        if (open || !obstructed)
        {
            lift = Mathf.MoveToward(lift, open ? Travel : 0, speed * (float)delta);
            Picture();
        }

        return Bars != barred;
    }

    /// <summary>Puts it up or down at once.</summary>
    /// <param name="open">Whether it is up.</param>
    public void Restore(bool open = false)
    {
        lift = open ? Travel : 0;
        Picture();
    }

    // It runs up into the stone overhead: the top stays where it is and the foot of the picture is what moves.
    private void Picture()
    {
        if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D sprite)
        {
            int up = (int)lift;
            sprite.RegionRect = new Rect2(0, up, sprite.Texture.GetWidth(), Math.Max(Height - up, 0));
        }

        // Asked in the middle of a physics step, the shape may only be switched once it is over.
        GetNodeOrNull<CollisionShape2D>("Body/Shape")?.SetDeferred(CollisionShape2D.PropertyName.Disabled, !Bars);
    }
}
