namespace Markwardt.PixelSidescroller;

/// <summary>Something in flight.</summary>
internal sealed partial class Projectile : Node2D
{
    /// <summary>Gets or sets what it is.</summary>
    public ProjectileKind Kind { get; set; }

    /// <summary>Gets or sets its velocity in pixels per second.</summary>
    public Vector2 Velocity { get; set; }

    /// <summary>Gets or sets its downward acceleration.</summary>
    public float Fall { get; set; }

    /// <summary>
    /// Gets or sets a picture, pointing right, to draw turned along the flight. It is drawn here rather than by a
    /// rotated sprite, which would turn on the screen's finer pixels instead of the art's.
    /// </summary>
    public Image? Shaft { get; set; }

    /// <summary>Gets or sets the damage it does.</summary>
    public float Damage { get; set; }

    /// <summary>Gets or sets its number, which tells it from others in the air.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the player who sent it, or zero for an enemy's.</summary>
    public int Shooter { get; set; }

    /// <summary>Gets or sets where its sender stood, for what is warded against the distant.</summary>
    public float Ward { get; set; }

    /// <summary>Gets or sets where it was sent from, for what is sent back.</summary>
    public Vector2 Origin { get; set; }

    /// <summary>Gets or sets how long it has flown.</summary>
    public double Age { get; set; }

    /// <summary>Gets whether it has flown too long to matter.</summary>
    public bool Spent => Age > (Kind == ProjectileKind.Shockwave ? 1.6 : 3);

    /// <summary>Flies for one step.</summary>
    /// <param name="delta">Seconds since the previous step.</param>
    public void Fly(double delta)
    {
        Age += delta;
        Velocity += new Vector2(0, Fall * (float)delta);
        Position += Velocity * (float)delta;
        if (Kind == ProjectileKind.Firebolt)
        {
            Sprite2D sprite = GetChild<Sprite2D>(0);
            sprite.Frame = (int)(Age * 14) % sprite.Hframes;
            sprite.FlipH = Velocity.X < 0;
        }
        else if (Shaft is not null || Kind is ProjectileKind.Shockwave or ProjectileKind.Seed or ProjectileKind.ReturnedSeed)
        {
            QueueRedraw();
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (Kind == ProjectileKind.Shockwave)
        {
            Wave();
            return;
        }

        if (Kind is ProjectileKind.Seed or ProjectileKind.ReturnedSeed)
        {
            Seed();
            return;
        }

        if (Shaft is null)
        {
            return;
        }

        float angle = Velocity.Angle();
        Vector2 half = new(Shaft.GetWidth() / 2f, Shaft.GetHeight() / 2f);
        int reach = Mathf.CeilToInt(half.Length());
        Rect2I art = new(Vector2I.Zero, Shaft.GetSize());
        for (int y = -reach; y < reach; y++)
        {
            for (int x = -reach; x < reach; x++)
            {
                Vector2I source = (Vector2I)(new Vector2(x + 0.5f, y + 0.5f).Rotated(-angle) + half).Floor();
                if (art.HasPoint(source) && Shaft.GetPixelv(source) is { A: > 0 } color)
                {
                    DrawRect(new Rect2(x, y, 1, 1), color);
                }
            }
        }
    }

    // A husk with a pale heart that tumbles from side to side; a returned one trails light.
    private void Seed()
    {
        Color husk = new(0.28f, 0.15f, 0.06f);
        Color shell = new(0.66f, 0.45f, 0.18f);
        Color heart = Kind == ProjectileKind.ReturnedSeed ? new Color(1, 0.95f, 0.55f) : new Color(0.62f, 0.82f, 0.32f);
        DrawRect(new Rect2(-2, -3, 4, 6), husk);
        DrawRect(new Rect2(-3, -2, 6, 4), husk);
        DrawRect(new Rect2(-2, -2, 4, 4), shell);
        DrawRect((int)(Age * 12) % 2 == 0 ? new Rect2(-1, -2, 2, 2) : new Rect2(0, 0, 2, 2), heart);
        if (Kind == ProjectileKind.ReturnedSeed)
        {
            Vector2 back = (-Velocity.Normalized() * 6).Round();
            DrawRect(new Rect2(back.X - 1, back.Y - 1, 2, 2), heart);
            DrawRect(new Rect2((back.X * 2) - 1, (back.Y * 2) - 1, 1, 1), heart);
        }
    }

    // Flickering tongues, tallest at the front, drawn in whole pixels with the position on the ground.
    private void Wave()
    {
        float ahead = Math.Sign(Velocity.X);
        int flicker = (int)(Age * 20);
        for (int i = 0; i < 7; i++)
        {
            float x = (6 - (i * 3)) * ahead;
            int height = Math.Max(14 - (i * 2) + (((i * 5) + (flicker * 3)) % 5) - 2, 3);
            DrawRect(new Rect2(x - 1, -height, 3, height), new Color(0.1f, 0.55f, 0.5f, 0.85f));
            DrawRect(new Rect2(x, 1 - height, 1, Math.Max(height - 3, 1)), new Color(0.65f, 1, 0.9f));
        }

        DrawRect(new Rect2(-14, -2, 24, 2), new Color(0.3f, 0.85f, 0.75f));
    }
}
