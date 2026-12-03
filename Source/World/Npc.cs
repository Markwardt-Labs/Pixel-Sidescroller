namespace Markwardt.PixelSidescroller;

/// <summary>An animated villager or animal, either standing in place or walking a patrol.</summary>
internal sealed partial class Npc : Node2D
{
    private Sprite2D sprite = null!;
    private Vector2 origin;
    private double elapsed;

    /// <summary>Gets or sets how fast the sheet's frames play.</summary>
    [Export]
    public float FramesPerSecond { get; set; } = 5;

    /// <summary>Gets or sets how far the character walks to the right of where it starts; zero stands still.</summary>
    [Export]
    public float PatrolDistance { get; set; }

    /// <summary>Gets or sets the walking speed in pixels per second.</summary>
    [Export]
    public float PatrolSpeed { get; set; } = 26;

    /// <summary>Gets or sets whether the frames keep playing while a patrol rests, as for a hovering bat.</summary>
    [Export]
    public bool AnimatesWhileResting { get; set; }

    /// <summary>Gets or sets the walking rules.</summary>
    [Inject]
    public IPatrol? Patrol { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        sprite = GetNode<Sprite2D>("Sprite");
        origin = Position;
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        bool animating = true;
        if (PatrolDistance > 0 && Patrol is not null)
        {
            PatrolStep step = Patrol.Advance(PatrolDistance, PatrolSpeed, delta);
            Position = origin + new Vector2(step.Offset, 0);
            sprite.FlipH = !step.FacingRight;
            animating = step.Walking || AnimatesWhileResting;
        }

        elapsed = animating ? elapsed + delta : 0;
        sprite.Frame = (int)(elapsed * FramesPerSecond) % sprite.Hframes;
    }
}
