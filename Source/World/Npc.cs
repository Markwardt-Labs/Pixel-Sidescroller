namespace Markwardt.PixelSidescroller;

/// <summary>An animated villager or animal, either standing in place or walking a patrol.</summary>
internal sealed partial class Npc : Node2D
{
    private Sprite2D sprite = null!;
    private Vector2 origin;
    private double elapsed;
    private bool attending;
    private bool facedLeft;
    private double mirrored;
    private QuestBadge? badge;
    private bool away;
    private bool overlapped;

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

    /// <summary>Gets or sets the story conditions, separated by semicolons, under which this character is here at all.</summary>
    [Export]
    public string Appears { get; set; } = string.Empty;

    /// <summary>Gets the conditions of <see cref="Appears" />, none for a character who is always here.</summary>
    public IReadOnlyList<string> Conditions => Appears.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Gets or sets whether they have gone elsewhere, and so are neither seen nor spoken to.</summary>
    public bool Away
    {
        get => away;
        set
        {
            away = value;
            Visible = !value;
        }
    }

    /// <summary>Gets or sets whether someone stands in front of them, which keeps their mark out of sight.</summary>
    public bool Overlapped
    {
        get => overlapped;
        set
        {
            overlapped = value;

            // Apart from the badge's own tint, which is how night leaves it bright.
            if (badge is not null)
            {
                badge.SelfModulate = value ? Colors.Transparent : Colors.White;
            }
        }
    }

    /// <summary>Gets or sets what quest the character has, shown over their head.</summary>
    public QuestState Marker
    {
        get => badge?.State ?? QuestState.Locked;
        set
        {
            if (value != QuestState.Locked)
            {
                Pin();
            }

            if (badge is not null)
            {
                badge.State = value;
            }
        }
    }

    /// <summary>Gets or sets whether a quest under way sends the player to them.</summary>
    public bool Sought
    {
        get => badge?.Objective ?? false;
        set
        {
            if (value)
            {
                Pin();
            }

            if (badge is not null)
            {
                badge.Objective = value;
            }
        }
    }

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
        // While another machine says where it is, it does not walk of its own accord. Talking to it still stops it.
        mirrored = Math.Max(mirrored - delta, 0);
        if (mirrored > 0 && !attending)
        {
            return;
        }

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

    /// <summary>Gets a small square of the character's sheet around their face.</summary>
    /// <returns>The picture, or null when the sheet cannot be read.</returns>
    public Texture2D? Portrait()
    {
        Image? sheet = sprite.Texture?.GetImage();
        if (sheet is null)
        {
            return null;
        }

        int side = 24;
        Vector2I cell = new(sheet.GetWidth() / sprite.Hframes, sheet.GetHeight() / sprite.Vframes);
        Image first = sheet.GetRegion(new Rect2I(Vector2I.Zero, cell));
        Rect2I used = first.GetUsedRect();

        // Centred on the topmost rows, where the head is, so that a tool held out to one side does not pull it away.
        Rect2I head = first.GetRegion(new Rect2I(0, used.Position.Y, cell.X, Math.Min(10, used.Size.Y))).GetUsedRect();
        int x = Math.Clamp(head.Position.X + (head.Size.X / 2) - (side / 2), 0, Math.Max(cell.X - side, 0));
        int y = Math.Clamp(used.Position.Y - 1, 0, Math.Max(cell.Y - side, 0));
        return new AtlasTexture { Atlas = sprite.Texture, Region = new Rect2(x, y, side, side), FilterClip = true };
    }

    /// <summary>Gets where it is, for those mirroring its level.</summary>
    /// <param name="index">Its place among the level's characters.</param>
    /// <returns>The report.</returns>
    public NpcUpdate Capture(int index) => new() { Index = index, X = Position.X, FacingRight = !sprite.FlipH, Frame = sprite.Frame };

    /// <summary>Shows itself as another machine reports it, unless it is being talked to here.</summary>
    /// <param name="update">The report.</param>
    public void Reflect(NpcUpdate update)
    {
        if (attending || !float.IsFinite(update.X))
        {
            return;
        }

        mirrored = 0.5;
        Position = new Vector2(update.X, Position.Y);
        sprite.FlipH = !update.FacingRight;
        sprite.Frame = Math.Clamp(update.Frame, 0, sprite.Hframes - 1);
        Patrol?.Resume(update.X - origin.X, update.FacingRight);
    }

    // From the feet up to the top of the first frame's art.
    // Most characters never have anything, so the mark is only made when first needed. It lies behind the player, who
    // is drawn two layers up, so that jumping past one does not put the player behind it.
    private void Pin()
    {
        if (badge is null && IsNodeReady())
        {
            badge = this.Add(new QuestBadge { Name = "Badge", Position = new Vector2(0, -HeadHeight() - 3), ZIndex = 1, Visible = false });
            Overlapped = overlapped;
        }
    }

    private float HeadHeight()
    {
        Image? sheet = sprite.Texture?.GetImage();
        if (sheet is null)
        {
            return 48;
        }

        Vector2I cell = new(sheet.GetWidth() / sprite.Hframes, sheet.GetHeight() / sprite.Vframes);
        return -(sprite.Offset.Y + sheet.GetRegion(new Rect2I(Vector2I.Zero, cell)).GetUsedRect().Position.Y);
    }

    /// <summary>Gets whether the player is close enough to talk.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether this character can be talked to from there.</returns>
    public bool Reaches(Vector2 feet) => !Away && Character.Length > 0 && Mathf.Abs(feet.X - Position.X) <= 30 && Mathf.Abs(feet.Y - Position.Y) <= 24;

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
