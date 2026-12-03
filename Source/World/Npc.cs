namespace Markwardt.PixelSidescroller;

/// <summary>An animated villager or animal, either standing in place or walking a patrol.</summary>
internal sealed partial class Npc : Node2D
{
    private Sprite2D sprite = null!;
    private Vector2 origin;
    private double elapsed;
    private bool attending;
    private bool facedLeft;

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

    /// <summary>Gets or sets who this is in the dialogue; empty cannot be talked to.</summary>
    [Export]
    public string Character { get; set; } = string.Empty;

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
        if (attending)
        {
            animating = PatrolDistance <= 0 || AnimatesWhileResting;
        }
        else if (PatrolDistance > 0 && Patrol is not null)
        {
            PatrolStep step = Patrol.Advance(PatrolDistance, PatrolSpeed, delta);
            Position = origin + new Vector2(step.Offset, 0);
            sprite.FlipH = !step.FacingRight;
            animating = step.Walking || AnimatesWhileResting;
        }

        elapsed = animating ? elapsed + delta : 0;
        sprite.Frame = (int)(elapsed * FramesPerSecond) % sprite.Hframes;
    }

    /// <summary>Gets whether the player is close enough to talk.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether this character can be talked to from there.</returns>
    public bool Reaches(Vector2 feet) => Character.Length > 0 && Mathf.Abs(feet.X - Position.X) <= 30 && Mathf.Abs(feet.Y - Position.Y) <= 24;

    /// <summary>Stops any walking and turns to someone.</summary>
    /// <param name="x">Their horizontal position.</param>
    public void Attend(float x)
    {
        if (!attending)
        {
            facedLeft = sprite.FlipH;
        }

        attending = true;
        sprite.FlipH = x < Position.X;
    }

    /// <summary>Goes back to what they were doing.</summary>
    public void Dismiss()
    {
        if (attending)
        {
            attending = false;
            sprite.FlipH = facedLeft;
        }
    }
}
