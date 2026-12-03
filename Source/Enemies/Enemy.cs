namespace Markwardt.PixelSidescroller;

/// <summary>An enemy in a level: shows what its <see cref="IEnemyBrain"/> does.</summary>
internal sealed partial class Enemy : Node2D
{
    private readonly StyleBoxFlat face = new() { AntiAliasingSize = 0.35f };
    private Sprite2D sprite = null!;
    private IEnemyBrain? begun;
    private Vector2 post;
    private double flash;

    /// <summary>Gets or sets what sort of enemy this is.</summary>
    [Export]
    public EnemyKind Kind { get; set; }

    /// <summary>Gets or sets how far it walks either side of where it is placed.</summary>
    [Export]
    public float PatrolRange { get; set; }

    /// <summary>Gets or sets whether it starts facing left.</summary>
    [Export]
    public bool FacesLeft { get; set; }

    /// <summary>Gets or sets its wits.</summary>
    [Inject]
    public IEnemyBrain? Brain { get; set; }

    /// <summary>Gets or sets whether the player could execute it now, which is shown over it.</summary>
    public bool Marked { get; set; }

    /// <summary>Gets the space it can be hit in.</summary>
    public Rect2 Body
    {
        get
        {
            Vector2 size = Kind == EnemyKind.Brute ? new Vector2(34, 60) : new Vector2(20, 48);
            return new Rect2(Position.X - (size.X / 2), Position.Y - size.Y, size.X, size.Y);
        }
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        sprite = GetNode<Sprite2D>("Sprite");
        post = Position;
    }

    /// <summary>Puts it back at its post, unhurt and unaware.</summary>
    /// <param name="level">The level it stands in, which bounds where it can walk.</param>
    public void Revive(Level level)
    {
        if (Brain is null)
        {
            return;
        }

        Vector2 home = IsNodeReady() ? post : Position;
        (float minimum, float maximum) = level.GroundSpan(home);
        Brain.Begin(Kind, home.X, PatrolRange, minimum, maximum, !FacesLeft);
        begun = Brain;
        Position = home;
        Marked = false;
        flash = 0;
        if (IsNodeReady())
        {
            ResetPhysicsInterpolation();
            Show(new EnemyStep(home.X, !FacesLeft, 0, 0));
        }
    }

    /// <summary>Gets whether it has been put at its post with the wits it has now.</summary>
    public bool Started => Brain is not null && ReferenceEquals(begun, Brain);

    /// <summary>Lets it act for one step.</summary>
    /// <param name="view">What it knows.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    /// <returns>What it did.</returns>
    public EnemyStep Advance(EnemyView view, double delta)
    {
        flash = Math.Max(flash - delta, 0);
        EnemyStep step = Brain!.Step(view, delta);
        Show(step);
        return step;
    }

    /// <summary>Takes a blow.</summary>
    /// <param name="hit">The blow.</param>
    /// <returns>Whether it died of it.</returns>
    public bool Take(Hit hit)
    {
        flash = 0.1;
        bool died = Brain!.Take(hit);
        Position = new Vector2(Kind == EnemyKind.Dummy ? Position.X : Brain.X, Position.Y);
        QueueRedraw();
        return died;
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (Brain is null || !Brain.Alive || Kind == EnemyKind.Dummy)
        {
            return;
        }

        float top = -Body.Size.Y - 8;
        if (Brain.Health < Brain.Stats.Health)
        {
            Box(new Rect2(-14, top, 28, 4), new Color(0.05f, 0.03f, 0.07f, 0.92f), 2);
            Box(new Rect2(-13, top + 0.67f, 26 * Brain.Health / Brain.Stats.Health, 2.67f), Tone("health"), 1);
        }

        if (Brain.State == EnemyState.Alert || Brain.State == EnemyState.WindUp)
        {
            Mark(new Vector2(0, top - 12), Tone(Brain.State == EnemyState.WindUp ? "bad" : "gold"));
        }
        else if (Brain.Awareness > 0.05f)
        {
            // A ring that closes as the player is noticed.
            Vector2 center = new(0, top - 8);
            Box(new Rect2(center - new Vector2(7, 7), new Vector2(14, 14)), new Color(0.05f, 0.03f, 0.07f, 0.9f), 7);
            DrawArc(center, 5, -Mathf.Pi / 2, (-Mathf.Pi / 2) + (Mathf.Tau * Brain.Awareness), 24, Tone("gold"), 1.5f, true);
            DrawString(ThemeDB.GetProjectTheme().GetFont("font", "Strong"), center + new Vector2(-4, 2.8f), "?", HorizontalAlignment.Center, 8, 8, Tone("ink"));
        }

        if (Marked)
        {
            Font font = ThemeDB.GetProjectTheme().GetFont("font", "Strong");
            Box(new Rect2(-24, top - 26, 48, 12), new Color(0.05f, 0.03f, 0.07f, 0.9f), 6);
            Box(new Rect2(-21, top - 24, 8, 8), Tone("ink"), 2);
            DrawString(font, new Vector2(-21, top - 17.5f), "L", HorizontalAlignment.Center, 8, 7, Tone("night"));
            DrawString(font, new Vector2(-11, top - 17), "Execute", HorizontalAlignment.Left, 34, 8, new Color(1, 0.75f, 0.7f));
        }
    }

    private Color Tone(string name) => ThemeDB.GetProjectTheme().GetColor(name, "Palette");

    private void Box(Rect2 area, Color color, int radius)
    {
        face.BgColor = color;
        face.SetCornerRadiusAll(radius);
        DrawStyleBox(face, area);
    }

    private void Mark(Vector2 at, Color color)
    {
        Box(new Rect2(at - new Vector2(4, 1), new Vector2(8, 12)), new Color(0.05f, 0.03f, 0.07f, 0.9f), 4);
        Box(new Rect2(at + new Vector2(-1, 1), new Vector2(2, 5.5f)), color, 1);
        Box(new Rect2(at + new Vector2(-1, 7.5f), new Vector2(2, 2)), color, 1);
    }

    private void Show(EnemyStep step)
    {
        if (Kind == EnemyKind.Dummy)
        {
            sprite.Position = new Vector2(step.Column == 0 ? 0 : step.Column == 1 ? -2 : 2, 0);
        }
        else
        {
            Position = new Vector2(step.X, Position.Y);
            sprite.FlipH = !step.FacingRight;
            sprite.Frame = (step.Row * sprite.Hframes) + step.Column;
        }

        Color tint = Brain?.State == EnemyState.Frozen ? new Color(0.55f, 0.85f, 1.5f) : Colors.White;
        sprite.Modulate = flash > 0 ? new Color(2.2f, 2.2f, 2.2f) : tint;
        QueueRedraw();
    }
}
