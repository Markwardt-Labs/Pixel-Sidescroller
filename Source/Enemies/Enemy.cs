namespace Markwardt.PixelSidescroller;

/// <summary>An enemy in a level: shows what its <see cref="IEnemyBrain"/> does.</summary>
internal sealed partial class Enemy : Node2D
{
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
            DrawRect(new Rect2(-13, top, 26, 4), new Color(0.09f, 0.07f, 0.09f));
            DrawRect(new Rect2(-12, top + 1, Mathf.Ceil(24 * Brain.Health / Brain.Stats.Health), 2), new Color(0.86f, 0.24f, 0.22f));
        }

        if (Brain.State == EnemyState.Alert || Brain.State == EnemyState.WindUp)
        {
            Mark(new Vector2(-1, top - 12), Brain.State == EnemyState.WindUp ? new Color(1, 0.35f, 0.25f) : new Color(1, 0.8f, 0.3f));
        }
        else if (Brain.Awareness > 0.05f)
        {
            // A gauge that fills as the player is noticed.
            DrawRect(new Rect2(-5, top - 11, 10, 9), new Color(0.09f, 0.07f, 0.09f));
            float filled = Mathf.Ceil(7 * Brain.Awareness);
            DrawRect(new Rect2(-4, top - 3 - filled, 8, filled), new Color(1, 0.9f, 0.5f));
        }

        if (Marked)
        {
            Vector2 at = new(-40, top - 16);
            DrawStringOutline(ThemeDB.FallbackFont, at, "L: Execute", HorizontalAlignment.Center, 80, 10, 4, new Color(0.09f, 0.07f, 0.09f));
            DrawString(ThemeDB.FallbackFont, at, "L: Execute", HorizontalAlignment.Center, 80, 10, new Color(1, 0.75f, 0.7f));
        }
    }

    private void Mark(Vector2 at, Color color)
    {
        DrawRect(new Rect2(at - new Vector2(1, 1), new Vector2(4, 12)), new Color(0.09f, 0.07f, 0.09f));
        DrawRect(new Rect2(at, new Vector2(2, 6)), color);
        DrawRect(new Rect2(at + new Vector2(0, 8), new Vector2(2, 2)), color);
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
