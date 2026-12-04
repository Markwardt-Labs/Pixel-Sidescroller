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
    /// Gets or sets the picture of an arrow, pointing right, whose colors it is drawn in along its flight. It is
    /// drawn here rather than by a rotated sprite, which would turn on the screen's finer pixels instead of the art's.
    /// </summary>
    public Image? Shaft { get; set; }

    /// <summary>Gets or sets how far it still has to come down to the height it flies level at.</summary>
    public float Settle { get; set; }

    /// <summary>Gets or sets the damage it does.</summary>
    public float Damage { get; set; }

    /// <summary>Gets or sets its number, which tells it from others in the air.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the player who sent it, or zero for an enemy's.</summary>
    public int Shooter { get; set; }

    /// <summary>Gets or sets what is smeared on its head.</summary>
    public Coating Coating { get; set; }

    /// <summary>Gets or sets the sender's traits as they were on sending it.</summary>
    public TraitSet Traits { get; set; }

    /// <summary>Gets or sets how well whoever loosed it knows each enemy.</summary>
    public MasterySet Mastery { get; set; }

    /// <summary>Gets or sets how many more it can pass through.</summary>
    public int Pierce { get; set; }

    /// <summary>Gets or sets the resolve its thrower gathers when it hits an enemy.</summary>
    public float Vigor { get; set; }

    /// <summary>Gets whom it has passed through, who are not struck by it again.</summary>
    public List<Enemy> Passed { get; } = [];

    /// <summary>Gets or sets where its sender stood, for what is warded against the distant.</summary>
    public float Ward { get; set; }

    /// <summary>Gets or sets where it was sent from, for what is sent back.</summary>
    public Vector2 Origin { get; set; }

    /// <summary>Gets or sets how long it has flown.</summary>
    public double Age { get; set; }

    /// <summary>Gets whether it has flown too long to matter.</summary>
    public bool Spent => Age > (Kind is ProjectileKind.Shockwave or ProjectileKind.Quake or ProjectileKind.Rime or ProjectileKind.Wash or ProjectileKind.Magma ? 1.6 : 3);

    /// <summary>Flies for one step.</summary>
    /// <param name="delta">Seconds since the previous step.</param>
    public void Fly(double delta)
    {
        Age += delta;
        Velocity += new Vector2(0, Fall * (float)delta);
        Position += Velocity * (float)delta;
        float down = Math.Min(Settle, 90 * (float)delta);
        Settle -= down;
        Position += new Vector2(0, down);
        if (Kind == ProjectileKind.Firebolt)
        {
            Sprite2D sprite = GetChild<Sprite2D>(0);
            sprite.Frame = (int)(Age * 14) % sprite.Hframes;
            sprite.FlipH = Velocity.X < 0;
        }
        else if (Shaft is not null || Kind is ProjectileKind.Shockwave or ProjectileKind.Quake or ProjectileKind.Seed or ProjectileKind.ReturnedSeed or ProjectileKind.Mote or ProjectileKind.Web or ProjectileKind.Snare or ProjectileKind.Glob or ProjectileKind.Snowball or ProjectileKind.Rime or ProjectileKind.Wash or ProjectileKind.Bomb or ProjectileKind.GreatArrow or ProjectileKind.Meteor or ProjectileKind.Knife or ProjectileKind.Cinder or ProjectileKind.Magma)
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

        if (Kind == ProjectileKind.Quake)
        {
            Quake();
            return;
        }

        if (Kind is ProjectileKind.Seed or ProjectileKind.ReturnedSeed)
        {
            Seed();
            return;
        }

        if (Kind == ProjectileKind.Mote)
        {
            Mote();
            return;
        }

        if (Kind is ProjectileKind.Web or ProjectileKind.Snare)
        {
            Tangle();
            return;
        }

        if (Kind == ProjectileKind.Glob)
        {
            Gob();
            return;
        }

        if (Kind == ProjectileKind.Snowball)
        {
            Snowball();
            return;
        }

        if (Kind == ProjectileKind.Rime)
        {
            Spikes();
            return;
        }

        if (Kind == ProjectileKind.Wash)
        {
            Wash();
            return;
        }

        if (Kind == ProjectileKind.Bomb)
        {
            Bomb();
            return;
        }

        if (Kind == ProjectileKind.GreatArrow)
        {
            GreatArrow();
            return;
        }

        if (Kind == ProjectileKind.Meteor)
        {
            Meteor();
            return;
        }

        if (Kind == ProjectileKind.Knife)
        {
            Knife();
            return;
        }

        if (Kind == ProjectileKind.Cinder)
        {
            Cinder();
            return;
        }

        if (Kind == ProjectileKind.Magma)
        {
            Magma();
            return;
        }

        if (Shaft is null)
        {
            return;
        }

        Arrow(Shaft);
    }

    // A shaft of light that only ever flies level: a broad head, a long shaft and streaks that stream off behind it.
    private void GreatArrow()
    {
        int ahead = Velocity.X < 0 ? -1 : 1;
        void Span(int from, int to, int top, int height, Color color) => DrawRect(new Rect2(ahead > 0 ? from : -to, top, to - from, height), color);
        Color rim = new(0.2f, 0.11f, 0.04f);
        Color gold = new(1, 0.78f, 0.26f);
        Color light = new(1, 0.97f, 0.76f);
        Span(-16, 8, -2, 4, rim);
        Span(-15, 8, -1, 2, gold);
        Span(-9, 8, -1, 1, light);

        // The head narrows a unit at a time to its point.
        for (int i = 0; i < 5; i++)
        {
            Span(6 + (i * 2), 8 + (i * 2), -6 + i, 12 - (i * 2), rim);
        }

        for (int i = 0; i < 4; i++)
        {
            Span(7 + (i * 2), 9 + (i * 2), -4 + i, 8 - (i * 2), i < 2 ? gold : light);
        }

        Span(-18, -12, -5, 2, gold);
        Span(-18, -12, 3, 2, gold);
        int run = (int)(Age * 24) % 3;
        Span(-30 - (run * 3), -20 - (run * 3), -4, 1, light);
        Span(-38 + (run * 2), -24 + (run * 2), 0, 1, gold);
        Span(-28 - (run * 2), -21, 3, 1, light);
    }

    // A live coal that spits as it tumbles, shedding sparks behind it.
    private void Cinder()
    {
        int flicker = (int)(Age * 16) % 2;
        Vector2 back = Velocity.IsZeroApprox() ? Vector2.Up : -Velocity.Normalized();
        DrawRect(new Rect2((back * 8).Round() - Vector2.One, new Vector2(2, 2)), new Color(1, 0.52f, 0.12f));
        DrawRect(new Rect2((back * (12 + (flicker * 2))).Round(), Vector2.One), new Color(0.86f, 0.22f, 0.07f));
        Color rim = new(0.2f, 0.06f, 0.04f);
        DrawRect(new Rect2(-3, -4, 6, 8), rim);
        DrawRect(new Rect2(-4, -3, 8, 6), rim);
        DrawRect(new Rect2(-3, -3, 6, 6), new Color(0.85f, 0.25f, 0.08f));
        DrawRect(new Rect2(-2, -2 + flicker, 4, 3), new Color(1, 0.62f, 0.16f));
        DrawRect(new Rect2(-1 + flicker, -1, 2, 2), new Color(1, 0.95f, 0.65f));
    }

    // A breaking crest of slag along the ground: black crust with the heat showing through, and drops thrown ahead.
    private void Magma()
    {
        int ahead = Velocity.X < 0 ? -1 : 1;
        int beat = (int)(Age * 14) % 3;
        void Span(int x, int width, int height, Color color) => DrawRect(new Rect2(ahead > 0 ? x : -x - width, -height, width, height), color);
        Color crust = new(0.17f, 0.09f, 0.09f);
        Color red = new(0.82f, 0.22f, 0.06f);
        Color orange = new(1, 0.55f, 0.1f);
        Color heart = new(1, 0.92f, 0.5f);
        int[] heights = [4, 6, 9, 12, 15, 11, 6];
        for (int i = 0; i < heights.Length; i++)
        {
            int height = heights[i] + ((i + beat) % 3) - 1;
            int x = -12 + (i * 3);
            Span(x, 3, height, crust);
            Span(x, 3, Math.Max(height - 3, 1), red);
            Span(x, 3, Math.Max(height - 7, 1), orange);
        }

        Span(-1, 5, 3, heart);
        DrawRect(new Rect2(ahead * (10 + beat), -14 + (beat * 2), 2, 2), orange);
        DrawRect(new Rect2(ahead * (4 - beat), -19 + beat, 2, 2), red);
    }

    // A glowing rock trailing fire back along the way it came.
    private void Meteor()
    {
        Vector2 back = Velocity.IsZeroApprox() ? Vector2.Up : -Velocity.Normalized();
        int flicker = (int)(Age * 18) % 2;
        for (int i = 4; i >= 1; i--)
        {
            Vector2 at = (back * i * 5).Round();
            int size = 7 - i + ((i + flicker) % 2);
            DrawRect(new Rect2(at - (Vector2.One * (size / 2)), Vector2.One * size), i > 2 ? new Color(0.86f, 0.22f, 0.07f) : new Color(1, 0.55f, 0.12f));
        }

        Color rim = new(0.16f, 0.07f, 0.06f);
        Color rock = new(0.46f, 0.2f, 0.14f);
        DrawRect(new Rect2(-4, -5, 8, 10), rim);
        DrawRect(new Rect2(-5, -4, 10, 8), rim);
        DrawRect(new Rect2(-4, -4, 8, 8), rock);
        DrawRect(new Rect2(-3, 0, 6, 3), new Color(1, 0.68f, 0.18f));
        DrawRect(new Rect2(-1 + flicker, 1, 3, 2), new Color(1, 0.95f, 0.7f));
        DrawRect(new Rect2(-2, -3, 2, 2), new Color(0.66f, 0.34f, 0.2f));
    }

    // A short blade with a wrapped grip, turned to the nearest eighth of the way it flies so that it stays crisp.
    private void Knife()
    {
        float angle = Mathf.Round(Velocity.Angle() / (Mathf.Pi / 4)) * (Mathf.Pi / 4);
        Vector2 step = new(Mathf.Round(Mathf.Cos(angle)), Mathf.Round(Mathf.Sin(angle)));
        Color rim = new(0.07f, 0.06f, 0.1f);
        for (int i = -3; i <= 4; i++)
        {
            DrawRect(new Rect2((step * i) - Vector2.One, new Vector2(3, 3)), rim);
        }

        for (int i = -3; i <= 4; i++)
        {
            Color part = i < -1 ? new Color(0.55f, 0.33f, 0.2f) : i == 4 ? Colors.White : new Color(0.74f, 0.79f, 0.88f);
            DrawRect(new Rect2(step * i, Vector2.One), part);
        }
    }

    // An iron ball with a spitting fuse, which flashes red faster as the fuse runs down.
    private void Bomb()
    {
        bool flash = (int)(Age * Age * 6) % 2 == 1;
        Color rim = new(0.09f, 0.08f, 0.11f);
        Color iron = flash ? new Color(0.72f, 0.2f, 0.16f) : new Color(0.24f, 0.24f, 0.3f);
        DrawRect(new Rect2(-3, -4, 6, 8), rim);
        DrawRect(new Rect2(-4, -3, 8, 6), rim);
        DrawRect(new Rect2(-3, -3, 6, 6), iron);
        DrawRect(new Rect2(-2, -2, 2, 2), new Color(0.62f, 0.64f, 0.72f));
        DrawRect(new Rect2(0, -6, 2, 2), new Color(0.55f, 0.4f, 0.22f));
        bool spit = (int)(Age * 20) % 2 == 0;
        DrawRect(new Rect2(1, spit ? -8 : -7, 2, 2), spit ? new Color(1, 0.9f, 0.4f) : new Color(1, 0.55f, 0.15f));
    }

    // Drawn along the flight as joined strokes: turning the picture itself pixel by pixel breaks a shaft this thin
    // and strews loose dots about its ends.
    private void Arrow(Image art)
    {
        Color fletching = art.GetPixel(0, 0);
        Color wood = art.GetPixel(art.GetWidth() / 2, art.GetHeight() / 2);
        Color steel = Coating switch
        {
            Coating.Cinder => new Color(1, 0.55f, 0.15f),
            Coating.Rime => new Color(0.6f, 0.88f, 1),
            _ => art.GetPixel(art.GetWidth() - 1, art.GetHeight() / 2),
        };
        Vector2 ahead = Velocity.IsZeroApprox() ? Vector2.Right : Velocity.Normalized();
        Vector2 aside = ahead.Orthogonal();
        Stroke(ahead * -7, ahead * 5, wood);
        Stroke(ahead * -6, (ahead * -8.5f) + (aside * 2.2f), fletching);
        Stroke(ahead * -6, (ahead * -8.5f) - (aside * 2.2f), fletching);
        Stroke(ahead * 4, ahead * 8.5f, steel);
        for (int y = -10; y < 10; y++)
        {
            for (int x = -10; x < 10; x++)
            {
                Vector2 middle = new(x + 0.5f, y + 0.5f);
                float along = middle.Dot(ahead);
                if (along >= 4 && along <= 9 && Mathf.Abs(middle.Dot(aside)) <= ((9 - along) * 0.5f) + 0.2f)
                {
                    DrawRect(new Rect2(x, y, 1, 1), steel);
                }
            }
        }
    }

    private void Stroke(Vector2 from, Vector2 to, Color color)
    {
        Vector2 start = from.Floor();
        Vector2 end = to.Floor();
        int steps = (int)Math.Max(Math.Abs(end.X - start.X), Math.Abs(end.Y - start.Y));
        for (int step = 0; step <= steps; step++)
        {
            DrawRect(new Rect2(start.Lerp(end, steps == 0 ? 0 : (float)step / steps).Round(), Vector2.One), color);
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

    // A bright heart in a ring of cold light that throbs, trailing two sparks.
    private void Mote()
    {
        Color rim = new(0.1f, 0.45f, 0.55f);
        Color light = new(0.38f, 0.9f, 0.88f);
        Color heart = new(0.92f, 1, 0.98f);
        int swell = (int)(Age * 10) % 2;
        DrawRect(new Rect2(-3, -2 - swell, 6, 4 + (swell * 2)), rim);
        DrawRect(new Rect2(-2 - swell, -3, 4 + (swell * 2), 6), rim);
        DrawRect(new Rect2(-2, -2, 4, 4), light);
        DrawRect(new Rect2(-1, -1, 2, 2), heart);
        Vector2 back = (-Velocity.Normalized() * 6).Round();
        DrawRect(new Rect2(back.X - 1, back.Y - 1, 2, 2), light);
        DrawRect(new Rect2((back * 2) - new Vector2(0, swell), Vector2.One), light);
    }

    // A round gob of gel that wobbles between wide and tall as it goes, shedding two drops behind it.
    private void Gob()
    {
        Color rim = new(0.03f, 0.1f, 0.1f);
        Color shade = new(0.1f, 0.58f, 0.48f);
        Color body = new(0.25f, 0.85f, 0.68f);
        Color shine = new(0.9f, 1, 0.95f);

        // Half the width of each row, from the top.
        int[] halves = (int)(Age * 9) % 2 == 0 ? [3, 5, 6, 6, 6, 6, 5, 3] : [2, 4, 5, 5, 5, 5, 5, 5, 4, 2];
        int top = -halves.Length / 2;
        for (int row = 0; row < halves.Length; row++)
        {
            DrawRect(new Rect2(-halves[row] - 1, top + row, (halves[row] * 2) + 2, 1), rim);
        }

        DrawRect(new Rect2(-halves[0], top - 1, halves[0] * 2, 1), rim);
        DrawRect(new Rect2(-halves[^1], top + halves.Length, halves[^1] * 2, 1), rim);
        for (int row = 0; row < halves.Length; row++)
        {
            DrawRect(new Rect2(-halves[row], top + row, halves[row] * 2, 1), row >= halves.Length - 3 ? shade : body);
        }

        DrawRect(new Rect2(-3, top + 2, 2, 2), shine);
        DrawRect(new Rect2(-1, top + 1, 2, 1), shine);
        Vector2 back = Velocity.IsZeroApprox() ? Vector2.Left : -Velocity.Normalized();
        DrawRect(new Rect2((back * 10).Round() - Vector2.One, new Vector2(3, 3)), body);
        DrawRect(new Rect2((back * 15).Round(), new Vector2(2, 2)), shade);
    }

    // A packed ball of snow, lit from above, shedding a few flakes behind it.
    private void Snowball()
    {
        Color rim = new(0.16f, 0.24f, 0.4f);
        Color shade = new(0.62f, 0.74f, 0.9f);
        Color snow = new(0.96f, 0.98f, 1);
        DrawRect(new Rect2(-4, -2, 8, 4), rim);
        DrawRect(new Rect2(-2, -4, 4, 8), rim);
        DrawRect(new Rect2(-3, -3, 6, 6), rim);
        DrawRect(new Rect2(-3, -2, 6, 4), shade);
        DrawRect(new Rect2(-2, -3, 4, 6), shade);
        DrawRect(new Rect2(-2, -3, 3, 3), snow);
        DrawRect(new Rect2(-3, -2, 2, 2), snow);
        Vector2 back = Velocity.IsZeroApprox() ? Vector2.Left : -Velocity.Normalized();
        int turn = (int)(Age * 12) % 2;
        DrawRect(new Rect2((back * 7).Round() + new Vector2(0, turn - 1), new Vector2(2, 2)), snow);
        DrawRect(new Rect2((back * 11).Round() + new Vector2(0, -turn), Vector2.One), shade);
    }

    // Spikes of ice thrown up in turn along the ground, tallest at the front.
    private void Spikes()
    {
        float ahead = Math.Sign(Velocity.X);
        int jolt = (int)(Age * 18);
        Color line = new(0.07f, 0.13f, 0.28f);
        Color ice = new(0.45f, 0.75f, 0.95f);
        Color lit = new(0.9f, 0.98f, 1);
        for (int i = 0; i < 5; i++)
        {
            int height = Math.Max(15 - (i * 3) + (((i * 2) + jolt) % 3), 3);
            float x = (7 - (i * 5)) * ahead;

            // Each narrows to a point: broad at the foot, one unit at the tip.
            for (int row = 0; row < height; row++)
            {
                int half = (height - row) / 5;
                DrawRect(new Rect2(x - half - 1, -row - 1, (half * 2) + 3, 1), line);
                DrawRect(new Rect2(x - half, -row - 1, (half * 2) + 1, 1), ice);
                DrawRect(new Rect2(x - half, -row - 1, 1, 1), lit);
            }

            DrawRect(new Rect2(x, -height - 1, 1, 1), line);
        }

        DrawRect(new Rect2(-14, -2, 26, 2), new Color(0.82f, 0.92f, 1));
    }

    // A knot of web whose loose ends turn over as it flies; a thrown snare is a fatter bundle tied with a cord.
    private void Tangle()
    {
        Color shade = new(0.45f, 0.48f, 0.56f);
        Color web = new(0.9f, 0.93f, 0.97f);
        int size = Kind == ProjectileKind.Snare ? 3 : 2;
        DrawRect(new Rect2(-size - 1, -size, (size * 2) + 2, size * 2), shade);
        DrawRect(new Rect2(-size, -size - 1, size * 2, (size * 2) + 2), shade);
        DrawRect(new Rect2(-size, -size, size * 2, size * 2), web);
        bool turned = (int)(Age * 10) % 2 == 0;
        for (int i = size + 1; i <= size + 3; i++)
        {
            foreach ((int x, int y) in new[] { (1, 1), (-1, -1), (1, -1), (-1, 1) })
            {
                Vector2 end = turned ? new Vector2(x * i, y * i) : new Vector2((x + y) / 2 * (i + 1), (y - x) / 2 * (i + 1));
                DrawRect(new Rect2(end - new Vector2(end.X > 0 ? 1 : 0, end.Y > 0 ? 1 : 0), Vector2.One), web);
            }
        }

        if (Kind == ProjectileKind.Snare)
        {
            Color cord = new(0.55f, 0.36f, 0.2f);
            DrawRect(new Rect2(-size, -1, size * 2, 2), cord);
        }
    }

    // Stones thrown up in turn along the ground, highest at the front, over the dust of their going.
    private void Quake()
    {
        float ahead = Math.Sign(Velocity.X);
        int jolt = (int)(Age * 18);
        Color line = new(0.09f, 0.07f, 0.11f);
        Color stone = new(0.45f, 0.45f, 0.48f);
        Color lit = new(0.74f, 0.73f, 0.7f);
        for (int i = 0; i < 5; i++)
        {
            int size = Math.Max(7 - i, 3);
            int heave = Math.Max(7 - (i * 2) + (((i * 2) + jolt) % 3), 0);
            float left = ((8 - (i * 5)) * ahead) - (size / 2);
            DrawRect(new Rect2(left - 1, -heave - size - 1, size + 2, size + 2), line);
            DrawRect(new Rect2(left, -heave - size, size, size), stone);
            DrawRect(new Rect2(left, -heave - size, size - 1, 1), lit);
        }

        DrawRect(new Rect2(-12, -2, 24, 2), new Color(0.55f, 0.47f, 0.38f));
    }

    // A curl of muddy water, its lip breaking over the front, with drops thrown up behind it.
    private void Wash()
    {
        float ahead = Math.Sign(Velocity.X);
        int slop = (int)(Age * 16);
        Color line = new(0.09f, 0.06f, 0.03f);
        Color mud = new(0.42f, 0.3f, 0.14f);
        Color wet = new(0.6f, 0.47f, 0.22f);
        Color foam = new(0.86f, 0.86f, 0.62f);
        int[] heights = [9, 13, 14, 11, 8, 6, 4, 3];
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < heights.Length; i++)
            {
                float x = ((9 - (i * 3)) * ahead) - 2;
                int height = heights[i] + (((i * 2) + slop) % 3 == 0 ? 1 : 0);
                if (pass == 0)
                {
                    DrawRect(new Rect2(x - 1, -height - 1, 5, height + 1), line);
                    continue;
                }

                DrawRect(new Rect2(x, -height, 3, height), mud);
                DrawRect(new Rect2(x, -height, 3, 3), wet);
                DrawRect(new Rect2(x, -height, 3, i < 4 ? 2 : 1), foam);
            }
        }

        DrawRect(new Rect2((12 * ahead) - 2, -12, 4, 4), line);
        DrawRect(new Rect2((12 * ahead) - 1, -11, 2, 2), foam);
        for (int i = 0; i < 3; i++)
        {
            float x = (-4 - (i * 7)) * ahead;
            int lift = 12 + (((i * 5) + slop) % 7);
            DrawRect(new Rect2(x, -lift, 2, 2), i == 1 ? foam : wet);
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
