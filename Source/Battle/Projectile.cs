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

    /// <summary>Gets or sets the damage it does.</summary>
    public float Damage { get; set; }

    /// <summary>Gets or sets how long it has flown.</summary>
    public double Age { get; set; }

    /// <summary>Gets whether it has flown too long to matter.</summary>
    public bool Spent => Age > 3;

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
        else if (Kind is ProjectileKind.Arrow or ProjectileKind.EnemyArrow)
        {
            Rotation = Velocity.Angle();
        }
    }
}
