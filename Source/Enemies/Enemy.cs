namespace Markwardt.PixelSidescroller;

/// <summary>An enemy in a level: shows what its <see cref="IEnemyBrain"/> does.</summary>
internal sealed partial class Enemy : Node2D
{
    private readonly StyleBoxFlat face = new() { AntiAliasingSize = 0.35f };
    private Sprite2D sprite = null!;
    private IEnemyBrain? begun;
    private Vector2 post;
    private readonly float hanging = 96;
    private readonly Color silk = new(0.85f, 0.88f, 0.92f, 0.7f);
    private double flash;
    private Webbing? webbing;
    private Blaze? blaze;
    private Casing? casing;
    private Drench? drench;
    private Texture2D? flameArt;
    private Texture2D? iceArt;
    private float overhead;
    private double crowned;
    private QuestBadge? badge;
    private bool sought;

    /// <summary>Gets or sets what sort of enemy this is.</summary>
    [Export]
    public EnemyKind Kind { get; set; }

    /// <summary>Gets or sets how far it walks either side of where it is placed.</summary>
    [Export]
    public float PatrolRange { get; set; }

    /// <summary>Gets or sets whether it starts facing left.</summary>
    [Export]
    public bool FacesLeft { get; set; }

    /// <summary>Gets or sets whether it stays out of sight until something calls it.</summary>
    [Export]
    public bool Dormant { get; set; }

    /// <summary>
    /// Gets or sets whether it lies in wait: dormant until someone walks in among it and those with it, rather than
    /// until a boss calls.
    /// </summary>
    [Export]
    public bool Ambush { get; set; }

    /// <summary>Gets or sets which of the pit's trials it fights in; 0 for none.</summary>
    [Export]
    public int Trial { get; set; }

    /// <summary>Gets or sets which wave of its trial it comes out with, from 1.</summary>
    [Export]
    public int Wave { get; set; }

    /// <summary>Gets or sets which chamber of the Old Workings it holds, from 1; 0 for none.</summary>
    [Export]
    public int Chamber { get; set; }

    /// <summary>Gets or sets which of its chamber's companies it belongs to, only one of which comes out on a visit.</summary>
    [Export]
    public int Pack { get; set; }

    /// <summary>Gets or sets the story conditions, separated by semicolons, under which a dormant one wakes and hunts.</summary>
    [Export]
    public string Awakens { get; set; } = string.Empty;

    /// <summary>Gets the conditions of <see cref="Awakens" />.</summary>
    public IReadOnlyList<string> Conditions => Awakens.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Gets or sets the story flag its fall sets.</summary>
    [Export]
    public string Marks { get; set; } = string.Empty;

    /// <summary>Gets or sets what a boss is called, where it is not what its kind is usually called.</summary>
    [Export]
    public string Called { get; set; } = string.Empty;

    /// <summary>Gets or sets whether it is only about after dark.</summary>
    [Export]
    public bool Nocturnal { get; set; }

    /// <summary>Gets or sets the x west of which blows cannot reach it; 0 for none.</summary>
    [Export]
    public float WardedWestOf { get; set; }

    /// <summary>Gets or sets the x east of which blows cannot reach it; 0 for none.</summary>
    [Export]
    public float WardedEastOf { get; set; }

    /// <summary>Gets whether it is still waiting to be called, and so takes no part.</summary>
    public bool Sleeping { get; private set; }

    /// <summary>Gets or sets its wits.</summary>
    [Inject]
    public IEnemyBrain? Brain { get; set; }

    /// <summary>Gets or sets the picture of the flames on one that is alight.</summary>
    [Inject(EffectKeys.Flames)]
    public IAsset<Texture2D>? FlameArt { get; set; }

    /// <summary>Gets or sets the picture of the ice on one that is frozen.</summary>
    [Inject(EffectKeys.Ice)]
    public IAsset<Texture2D>? IceArt { get; set; }

    /// <summary>Gets or sets whether the player could execute it now, which is shown over it.</summary>
    public bool Marked { get; set; }

    /// <summary>
    /// Gets or sets whether a quest under way wants this one brought down, which an exclamation mark over it says.
    /// Nothing else about an enemy is said with one.
    /// </summary>
    public bool Sought
    {
        get => sought;
        set
        {
            sought = value;
            Pin();
        }
    }

    /// <summary>Gets how far its feet reach to either side, which is how near it may come to a step or a drop.</summary>
    public float Footing
        => Kind switch
        {
            EnemyKind.Gulper => 44,
            EnemyKind.SlimeQueen => 34,
            EnemyKind.Brute or EnemyKind.BarrowKing or EnemyKind.Golem or EnemyKind.Troll or EnemyKind.Warden or EnemyKind.Colossus => 22,
            EnemyKind.FrostWolf or EnemyKind.CinderHound => 30,
            EnemyKind.Shellback or EnemyKind.Spider or EnemyKind.Toad => 20,
            EnemyKind.Mimic => 19,
            EnemyKind.Slime or EnemyKind.EmberSlime => 18,
            EnemyKind.Skeleton or EnemyKind.Bandit or EnemyKind.Shieldbearer or EnemyKind.Drowned => 15,
            EnemyKind.Imp or EnemyKind.Sapper or EnemyKind.PyreImp => 14,
            _ => 12,
        };

    /// <summary>Gets what a boss is called; empty for the rest.</summary>
    public string Title
        => Called.Length > 0 ? Called : Kind switch
        {
            EnemyKind.BarrowKing => "The Barrow King",
            EnemyKind.SlimeQueen => "The Slime Queen",
            EnemyKind.Troll => "The Rime Troll",
            EnemyKind.Gulper => "Old Gulper",
            EnemyKind.Warden => "The Brass Warden",
            EnemyKind.Colossus => "The Slag Colossus",
            _ => string.Empty,
        };

    /// <summary>Gets the color a champion's mark is in.</summary>
    public Color Livery
        => Brain?.Champion switch
        {
            Champion.Hulking => new Color(1, 0.6f, 0.24f),
            Champion.Frenzied => new Color(1, 0.36f, 0.32f),
            Champion.Leeching => new Color(0.76f, 0.5f, 1),
            Champion.Volatile => new Color(1, 0.9f, 0.3f),
            _ => Colors.White,
        };

    /// <summary>Gets the space it can be hit in.</summary>
    public Rect2 Body
    {
        get
        {
            // A flyer's art ends above its position, which is where it would lie.
            (Vector2 size, float lift) = Kind switch
            {
                EnemyKind.Brute => (new Vector2(34, 60), 0f),
                EnemyKind.BarrowKing => (new Vector2(36, 68), 0f),
                EnemyKind.SlimeQueen => (new Vector2(60, 48), 0f),
                EnemyKind.Bat => (new Vector2(24, 24), 6f),
                EnemyKind.Wisp => (new Vector2(22, 24), 6f),

                // A little taller than it is drawn, so that arrows and bolts leaving the hand do not pass over it.
                EnemyKind.Slime or EnemyKind.EmberSlime => (new Vector2(28, 32), 0f),
                EnemyKind.Briar => (new Vector2(28, 44), 0f),
                EnemyKind.Shellback => (new Vector2(36, 32), 0f),
                EnemyKind.Mimic => (new Vector2(36, 36), 0f),
                EnemyKind.Spider => (new Vector2(30, 24), 0f),
                EnemyKind.Golem or EnemyKind.Warden or EnemyKind.Colossus => (new Vector2(36, 64), 0f),
                EnemyKind.Troll => (new Vector2(34, 60), 0f),
                EnemyKind.FrostWolf or EnemyKind.CinderHound => (new Vector2(46, 38), 0f),
                EnemyKind.Imp or EnemyKind.Sapper or EnemyKind.PyreImp => (new Vector2(22, 32), 0f),
                EnemyKind.Toad => (new Vector2(34, 30), 0f),
                EnemyKind.Gulper => (new Vector2(68, 58), 0f),

                // Under the surface only the crown of its skull can be struck.
                EnemyKind.Drowned when Brain?.Disguised == true => (new Vector2(20, 16), 0f),
                _ => (new Vector2(20, 48), 0f),
            };
            return new Rect2(Position.X - (size.X / 2), Position.Y - size.Y - lift, size.X, size.Y);
        }
    }

    /// <inheritdoc />
    public override async void _Ready()
    {
        sprite = GetNode<Sprite2D>("Sprite");
        post = Position;
        if (FlameArt is not null)
        {
            flameArt = await FlameArt.Load();
        }

        if (IceArt is not null)
        {
            iceArt = await IceArt.Load();
        }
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
        (float minimum, float maximum) = level.GroundSpan(home, Footing);
        // One that hangs waits well within sight, on a thread from whatever is overhead.
        overhead = Kind == EnemyKind.Spider ? level.Clearance(home) : 0;
        float perch = Math.Clamp(overhead - Body.Size.Y - 8, 0, hanging);
        Brain.Begin(Kind, home.X, PatrolRange, minimum, maximum, !FacesLeft, perch);
        begun = Brain;
        // Before it is ready the position is still to be taken as its post, so it is left on the ground.
        Position = IsNodeReady() ? home - new Vector2(0, Brain.Height) : home;
        Marked = false;
        flash = 0;
        Sleeping = Dormant || Nocturnal;
        Visible = !Sleeping;
        if (IsNodeReady())
        {
            Show(new EnemyStep(home.X, !FacesLeft, 0, 0, Height: Brain.Height));
            ResetPhysicsInterpolation();
        }
    }

    /// <summary>Brings out a dormant one, already hunting.</summary>
    /// <param name="x">Where the player is.</param>
    public void Wake(float x)
    {
        if (Sleeping && Brain is not null)
        {
            Sleeping = false;
            Visible = true;
            Brain.Rouse(x);
        }
    }

    /// <summary>Brings out a nocturnal one, unhurt and at its post, as night falls.</summary>
    /// <param name="level">The level it stands in.</param>
    public void Emerge(Level level)
    {
        Revive(level);
        Sleeping = false;
        Visible = true;
    }

    /// <summary>
    /// Lays one out as having fallen before this visit, with nothing given for it. For the chambers of a trip taken up
    /// part way.
    /// </summary>
    public void Fallen()
        => Brain?.Adopt(EnemyState.Dead, 0, Position.X, !FacesLeft, 0, 0);

    /// <summary>Takes a nocturnal one away again, as day breaks.</summary>
    public void Vanish()
    {
        Sleeping = true;
        Visible = false;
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
        crowned += delta;
        EnemyStep step = Brain!.Step(view, delta);
        Show(step);
        return step;
    }

    /// <summary>Gets whether blows from somewhere cannot reach it, because it cannot get there to answer them.</summary>
    /// <param name="from">The x the blow comes from.</param>
    /// <returns>Whether it is warded against them.</returns>
    public bool Warded(float from) => from < WardedWestOf || (WardedEastOf > 0 && from > WardedEastOf);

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

    /// <summary>Gets how it stands, for those mirroring its level.</summary>
    /// <param name="index">Its place among the level's enemies.</param>
    /// <returns>The report.</returns>
    public EnemyUpdate Capture(int index)
        => new()
        {
            Index = index,
            X = Position.X,
            Y = Position.Y,
            FacingRight = Brain!.FacingRight,
            Frame = sprite.Frame,
            State = (int)Brain.State,
            Health = Brain.Health,
            Height = Brain.Height,
            Awareness = Brain.Awareness,
            Sleeping = Sleeping,
            Sway = sprite.Position.X,
            Flashing = flash > 0,
            Alight = Brain.Alight,
            Chilled = Brain.Chilled,
            Wet = Brain.Wet,
            Bared = Brain.Bared,
            Champion = (int)Brain.Champion,
        };

    /// <summary>Shows itself as another machine reports it.</summary>
    /// <param name="update">The report.</param>
    public void Reflect(EnemyUpdate update)
    {
        if (!Started || !IsNodeReady() || !Enum.IsDefined((EnemyState)update.State)
            || !float.IsFinite(update.X + update.Y + update.Health + update.Height + update.Awareness + update.Sway))
        {
            return;
        }

        if (Enum.IsDefined((Champion)update.Champion))
        {
            Brain!.Crown((Champion)update.Champion);
        }

        crowned += 0.05;
        Brain!.Adopt((EnemyState)update.State, update.Health, update.X, update.FacingRight, update.Height, update.Awareness, update.Alight, update.Chilled, update.Wet, update.Bared);
        Position = new Vector2(update.X, update.Y);
        sprite.Position = new Vector2(update.Sway, 0);
        sprite.FlipH = Kind != EnemyKind.Dummy && !update.FacingRight;
        sprite.Frame = Math.Clamp(update.Frame, 0, (sprite.Hframes * sprite.Vframes) - 1);
        Sleeping = update.Sleeping;
        Visible = !Sleeping;
        Douse();
        sprite.Modulate = update.Flashing ? new Color(2.2f, 2.2f, 2.2f) : Tint();
        Wrap();
        Pin();
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        // The thread runs from what is overhead down into its back, behind it.
        if (Brain is { Alive: true, Stats.Hangs: true, Height: > 0 } && overhead > 0)
        {
            float rock = Brain.Height - overhead;
            DrawRect(new Rect2(0, rock, 1, Math.Max(-rock - 14, 0)), silk);
        }

        // Nothing over a disguised one may give it away.
        if (Brain is null || !Brain.Alive || Brain.Disguised || Kind == EnemyKind.Dummy)
        {
            return;
        }

        float top = Body.Position.Y - Position.Y - 8;
        if (Brain.Champion != Champion.None)
        {
            Aura();
            Herald(top - Taken);
        }

        // A boss has its bar across the top of the screen instead.
        if (Hurt)
        {
            Box(new Rect2(-14, top, 28, 4), new Color(0.05f, 0.03f, 0.07f, 0.92f), 2);
            Box(new Rect2(-13, top + 0.67f, 26 * Brain.Health / Brain.Stats.Health, 2.67f), Tone("health"), 1);
        }

        if (Hunting)
        {
            Eye(new Vector2(0, top - 8), Tone(Brain.State is EnemyState.WindUp or EnemyState.Swoop ? "bad" : "gold"));
        }
        else if (Noticing)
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
            DrawString(font, new Vector2(-21, top - 17.5f), "Q", HorizontalAlignment.Center, 8, 7, Tone("night"));
            DrawString(font, new Vector2(-11, top - 17), "Execute", HorizontalAlignment.Left, 34, 8, new Color(1, 0.75f, 0.7f));
        }
    }

    private bool Hurt => Brain is { Stats.Boss: false } && Brain.Health < Brain.Stats.Health;

    private bool Hunting => Brain?.State is EnemyState.Alert or EnemyState.WindUp or EnemyState.Swoop or EnemyState.Recover;

    private bool Noticing => Brain is { State: EnemyState.Patrol or EnemyState.Suspicious, Awareness: > 0.05f };

    // The quest's mark sits above whatever else is over it at the moment. Like those it lies under the player.
    private void Pin()
    {
        bool shows = sought && Brain is { Alive: true, Disguised: false } && Kind != EnemyKind.Dummy;
        if (badge is null && shows && IsNodeReady())
        {
            badge = new QuestBadge { Name = "Badge" };
            AddChild(badge);
        }

        if (badge is null)
        {
            return;
        }

        float taken = Taken + (Brain?.Champion is null or Champion.None ? 0 : 11);
        badge.Objective = shows;
        badge.Position = new Vector2(0, Body.Position.Y - Position.Y - 8 - taken);

        // It has to be read, so the dark of night does not take it.
        badge.Modulate = SelfModulate;
    }

    // How much room what is over its head takes up already.
    private int Taken => Marked ? 28 : Hunting || Noticing ? 17 : Hurt ? 2 : 0;

    // Motes of its color rise about a champion, behind its picture, in whole art pixels.
    private void Aura()
    {
        Rect2 body = Body;
        float wide = body.Size.X + 14;
        float tall = body.Size.Y + 6;
        float foot = body.End.Y - Position.Y;
        for (int i = 0; i < 9; i++)
        {
            float climbed = (float)(((crowned * (14 + (i % 3 * 5))) + (i * 17)) % tall);
            float x = Mathf.Round(((i * 23 % 17) / 16f * wide) - (wide / 2));
            float y = Mathf.Round(foot - climbed);
            float fade = 1 - (climbed / tall);
            DrawRect(new Rect2(x - 1, y - 1, 3, 3), new Color(Livery, 0.6f * fade));
            DrawRect(new Rect2(x, y - 1, 1, i % 2 == 0 ? 3 : 2), new Color(Livery.Lightened(0.35f), 0.75f + (0.25f * fade)));
        }
    }

    // A small crown and the word for what it is.
    private void Herald(float above)
    {
        Font font = ThemeDB.GetProjectTheme().GetFont("font", "Strong");
        string word = Brain!.Champion.ToString().ToUpperInvariant();
        float width = Mathf.Ceil(font.GetStringSize(word, HorizontalAlignment.Left, -1, 7).X);
        float left = -Mathf.Round((width + 11) / 2);
        Color rim = new(0.07f, 0.04f, 0.08f);
        float y = above - 9;
        DrawRect(new Rect2(left - 1, y, 11, 8), rim);
        DrawRect(new Rect2(left, y + 4, 9, 3), Livery);
        foreach (int point in new[] { 0, 4, 8 })
        {
            DrawRect(new Rect2(left + point, y + (point == 4 ? 1 : 2), 1, 3), Livery);
        }

        DrawRect(new Rect2(left, y + 6, 9, 1), Livery.Darkened(0.35f));
        DrawStringOutline(font, new Vector2(left + 12, y + 7), word, HorizontalAlignment.Left, -1, 7, 3, rim);
        DrawString(font, new Vector2(left + 12, y + 7), word, HorizontalAlignment.Left, -1, 7, Livery);
    }

    // The light of one that carries its own goes out with it.
    private void Douse()
    {
        if (GetNodeOrNull<Glow>("Glow") is Glow glow)
        {
            glow.Visible = Brain?.Alive != false;
        }
    }

    private Color Tint()
        => Brain?.State == EnemyState.Frozen ? new Color(0.55f, 0.85f, 1.5f)
            : Brain?.Chilled == true ? new Color(0.78f, 0.92f, 1.25f)
            : Brain?.Wet == true ? new Color(0.8f, 0.88f, 1.05f)
            // A cooled ember has gone dull.
            : Kind == EnemyKind.EmberSlime && Brain?.Alive == true && !Brain.Alight ? new Color(0.6f, 0.55f, 0.6f)
            // Its ice melted off, a troll shows raw.
            : Kind == EnemyKind.Troll && Brain?.Bared == true ? new Color(1.25f, 0.82f, 0.78f)
            // Cooled, the slag goes dark and dull.
            : Kind == EnemyKind.Colossus && Brain is { Alive: true, Bared: true } ? new Color(0.58f, 0.66f, 0.86f)
            // A champion wears a breath of its own color.
            : Brain is { Alive: true, Champion: not Champion.None } ? Colors.White.Lerp(Livery, 0.3f)
            : Colors.White;

    // Web wound over one held fast, flames on one alight and ice about one frozen.
    private void Wrap()
    {
        bool alight = Brain?.Alight == true;
        if (alight && blaze is null && flameArt is not null)
        {
            blaze = new Blaze { Name = "Blaze", Art = flameArt, Size = (Vector2I)Body.Size };
            AddChild(blaze);
        }

        if (blaze is not null)
        {
            blaze.Visible = alight;

            // Fire is its own light, so the dark of night does not take it.
            blaze.Modulate = SelfModulate;
        }

        bool frozen = Brain?.State == EnemyState.Frozen;
        if (frozen && casing is null && iceArt is not null)
        {
            casing = new Casing { Name = "Casing", Art = iceArt, Size = (Vector2I)Body.Size };
            AddChild(casing);
        }

        if (casing is not null)
        {
            casing.Visible = frozen;
        }

        bool wet = Brain?.Wet == true;
        if (wet && drench is null)
        {
            drench = new Drench { Name = "Drench", Size = (Vector2I)Body.Size };
            AddChild(drench);
        }

        if (drench is not null)
        {
            drench.Visible = wet;
        }

        bool held = Brain?.State == EnemyState.Snared;
        if (held && webbing is null)
        {
            webbing = new Webbing { Name = "Webbing", Size = (Vector2I)Body.Size };
            AddChild(webbing);
        }

        if (webbing is not null)
        {
            webbing.Visible = held;
        }
    }

    private Color Tone(string name) => ThemeDB.GetProjectTheme().GetColor(name, "Palette");

    private void Box(Rect2 area, Color color, int radius)
    {
        face.BgColor = color;
        face.SetCornerRadiusAll(radius);
        DrawStyleBox(face, area);
    }

    // It has seen you. Drawn as an eye, so that an exclamation mark is left to quests.
    private void Eye(Vector2 center, Color color)
    {
        Box(new Rect2(center - new Vector2(7, 7), new Vector2(14, 14)), new Color(0.05f, 0.03f, 0.07f, 0.92f), 7);
        DrawColoredPolygon(
            [
                center + new Vector2(-5.5f, 0), center + new Vector2(-3, -2.5f), center + new Vector2(0, -3.5f), center + new Vector2(3, -2.5f),
                center + new Vector2(5.5f, 0), center + new Vector2(3, 2.5f), center + new Vector2(0, 3.5f), center + new Vector2(-3, 2.5f),
            ],
            color);
        DrawCircle(center, 1.8f, new Color(0.05f, 0.03f, 0.07f), true, -1, true);
    }

    private void Show(EnemyStep step)
    {
        if (Kind == EnemyKind.Dummy)
        {
            sprite.Position = new Vector2(step.Column == 0 ? 0 : step.Column == 1 ? -2 : 2, 0);
        }
        else
        {
            Position = new Vector2(step.X, IsNodeReady() && (Brain?.Stats.Flies == true || Brain?.Stats.Hangs == true) ? post.Y - step.Height : Position.Y);
            sprite.FlipH = !step.FacingRight;
            sprite.Frame = (step.Row * sprite.Hframes) + step.Column;
        }

        sprite.Modulate = flash > 0 ? new Color(2.2f, 2.2f, 2.2f) : Tint();
        Douse();
        Wrap();
        Pin();
        QueueRedraw();
    }
}
