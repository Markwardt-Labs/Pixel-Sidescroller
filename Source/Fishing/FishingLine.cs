namespace Markwardt.PixelSidescroller;

/// <summary>
/// Draws the rod, line and float while the player fishes, and the catch as it flies up. Everything is whole units
/// drawn in code, so that it stays as coarse as the art around it.
/// </summary>
internal sealed partial class FishingLine : Node2D
{
    private readonly double flightTime = 0.6;
    private readonly Color rodColor = new(0.55f, 0.36f, 0.18f);
    private readonly Color shadeColor = new(0.16f, 0.09f, 0.05f);
    private readonly Color lineColor = new(0.92f, 0.95f, 1, 0.85f);
    private readonly Color red = new(0.88f, 0.22f, 0.18f);
    private readonly Color white = new(0.96f, 0.96f, 0.92f);
    private readonly Color ripple = new(0.8f, 0.92f, 1, 0.8f);
    private readonly Color mark = new(1, 0.85f, 0.2f);
    private Texture2D? icons;
    private Vector2 hand;
    private Vector2 water;
    private float facing = 1;
    private AnglerState state;
    private double clock;
    private double inState;
    private double flying;
    private int caught;
    private Vector2 from;
    private Vector2 to;

    /// <summary>Gets or sets the strip of item icons.</summary>
    [Inject(ItemKeys.Icons)]
    public IAsset<Texture2D>? IconArt { get; set; }

    /// <summary>Gets whether the line is out.</summary>
    public bool Out => state != AnglerState.Idle;

    /// <summary>Gets whether a catch is still on its way to the player.</summary>
    public bool Flying => flying > 0;

    /// <summary>Gets where the float is drawn: it dips when nibbled and goes under when bitten.</summary>
    public Vector2 Bobber
        => (water + new Vector2(0, state switch
        {
            AnglerState.Nibble => 1,
            AnglerState.Bite => 3,
            _ => (int)(clock * 2) % 2 == 0 ? 0 : -1,
        })).Floor();

    /// <summary>Gets the end of the rod.</summary>
    public Vector2 Tip => hand + new Vector2(facing * (state == AnglerState.Bite ? 17 : 20), state == AnglerState.Bite ? -12 : -18);

    /// <inheritdoc />
    public override async void _Ready()
    {
        if (IconArt is not null)
        {
            icons = await IconArt.Load();
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        clock += delta;
        inState += delta;
        flying = Math.Max(flying - delta, 0);
        QueueRedraw();
    }

    /// <summary>Shows the line as it stands.</summary>
    /// <param name="hand">Where the rod is held.</param>
    /// <param name="water">Where the float rides.</param>
    /// <param name="state">What the line is doing.</param>
    public void Hold(Vector2 hand, Vector2 water, AnglerState state)
    {
        if (this.state != state)
        {
            inState = 0;
        }

        this.hand = hand.Floor();
        this.water = water.Floor();
        facing = water.X >= hand.X ? 1 : -1;
        this.state = state;
        QueueRedraw();
    }

    /// <summary>Flings a catch up out of the water.</summary>
    /// <param name="icon">Its frame in the icon strip.</param>
    /// <param name="target">Where it ends.</param>
    public void Land(int icon, Vector2 target)
    {
        caught = icon;
        from = water;
        to = target;
        flying = flightTime;
    }

    /// <summary>Takes the line in.</summary>
    public void Reel()
    {
        state = AnglerState.Idle;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (Flying && icons is not null)
        {
            float along = 1 - (float)(flying / flightTime);
            Vector2 at = from.Lerp(to, along) - new Vector2(9, 9 + (Mathf.Sin(along * Mathf.Pi) * 28));
            DrawTextureRectRegion(icons, new Rect2(at.Floor(), new Vector2(18, 18)), new Rect2(caught * 18, 0, 18, 18));
        }

        if (!Out)
        {
            return;
        }

        Vector2 butt = hand + new Vector2(facing * -4, 3);
        Stroke(butt + Vector2.Down, Tip + Vector2.Down, shadeColor);
        Stroke(butt, Tip, rodColor);

        // The line hangs slack until something takes it.
        Vector2 bobber = Bobber;
        Vector2 end = bobber + new Vector2(0, state == AnglerState.Bite ? -2 : -5);
        Vector2 slack = Tip.Lerp(end, 0.5f) + new Vector2(0, state == AnglerState.Bite ? 0 : 5);
        Stroke(Tip, slack, lineColor);
        Stroke(slack, end, lineColor);

        // Outlined, or it is lost in the foam. Under water only its top still shows.
        if (state == AnglerState.Bite)
        {
            DrawRect(new Rect2(bobber + new Vector2(-2, -2), new Vector2(5, 3)), shadeColor);
            DrawRect(new Rect2(bobber + new Vector2(-1, -1), new Vector2(3, 1)), red);
        }
        else
        {
            DrawRect(new Rect2(bobber + new Vector2(-2, -4), new Vector2(5, 5)), shadeColor);
            DrawRect(new Rect2(bobber + new Vector2(-1, -3), new Vector2(3, 2)), red);
            DrawRect(new Rect2(bobber + new Vector2(-1, -1), new Vector2(3, 1)), white);
            DrawRect(new Rect2(bobber + new Vector2(0, -5), Vector2.One), shadeColor);
        }

        if (state is AnglerState.Nibble or AnglerState.Bite)
        {
            float spread = 3 + Mathf.Floor((float)(inState * 14) % 7);
            DrawRect(new Rect2(water + new Vector2(-spread - 2, 1), new Vector2(3, 1)), ripple);
            DrawRect(new Rect2(water + new Vector2(spread, 1), new Vector2(3, 1)), ripple);
        }

        if (state == AnglerState.Bite)
        {
            // Over the float: an exclamation mark over anyone's head means a quest.
            Vector2 above = bobber + new Vector2(0, -17);
            DrawRect(new Rect2(above + new Vector2(-2, -1), new Vector2(4, 12)), shadeColor);
            DrawRect(new Rect2(above + new Vector2(-1, 0), new Vector2(2, 6)), mark);
            DrawRect(new Rect2(above + new Vector2(-1, 8), new Vector2(2, 2)), mark);
        }
    }

    private void Stroke(Vector2 start, Vector2 end, Color color)
    {
        int steps = (int)Math.Max(Math.Abs(end.X - start.X), Math.Abs(end.Y - start.Y));
        for (int step = 0; step <= steps; step++)
        {
            DrawRect(new Rect2(start.Lerp(end, steps == 0 ? 0 : (float)step / steps).Round(), Vector2.One), color);
        }
    }
}
