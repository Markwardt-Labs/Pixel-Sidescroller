namespace Markwardt.PixelSidescroller;

/// <summary>One enemy's wits and wounds.</summary>
internal interface IEnemyBrain
{
    /// <summary>Gets what this sort of enemy is capable of.</summary>
    EnemyStats Stats { get; }

    /// <summary>Gets what it is doing.</summary>
    EnemyState State { get; }

    /// <summary>Gets the health left.</summary>
    float Health { get; }

    /// <summary>Gets how nearly it has noticed the player, from 0 to 1.</summary>
    float Awareness { get; }

    /// <summary>Gets where it is, horizontally.</summary>
    float X { get; }

    /// <summary>Gets which way it faces.</summary>
    bool FacingRight { get; }

    /// <summary>Gets whether it has not found the player, which opens it to sneak attacks.</summary>
    bool Unaware { get; }

    /// <summary>Gets whether it is passing itself off as something else, and takes no part until disturbed.</summary>
    bool Disguised { get; }

    /// <summary>Gets whether it is reeling or frozen, which opens it to execution.</summary>
    bool Helpless { get; }

    /// <summary>Gets whether it holds a shield up in front of itself.</summary>
    bool Guarding { get; }

    /// <summary>Gets whether it still stands.</summary>
    bool Alive { get; }

    /// <summary>Gets whether it is on fire, as an ember slime is until something cools it.</summary>
    bool Alight { get; }

    /// <summary>Gets whether it is dripping wet.</summary>
    bool Wet { get; }

    /// <summary>Gets whether frost has begun to take it, short of freezing it.</summary>
    bool Chilled { get; }

    /// <summary>Gets whether fire has melted the ice a Rime Troll wears, laying it open.</summary>
    bool Bared { get; }

    /// <summary>Gets where whoever set it alight stood.</summary>
    float KindledFrom { get; }

    /// <summary>Gets how far above its post it is, in pixels.</summary>
    float Height { get; }

    /// <summary>Gets whether it is a boss pressed past half its health, which fights harder.</summary>
    bool Enraged { get; }

    /// <summary>Gets what sort of champion it is, if it is one.</summary>
    Champion Champion { get; }

    /// <summary>
    /// Makes a champion of it: tougher, harder hitting and with a way of its own. Bosses are great enough already, and
    /// nothing is crowned twice.
    /// </summary>
    /// <param name="champion">What sort.</param>
    void Crown(Champion champion);

    /// <summary>Takes strength from a blow it has landed, as a leeching champion does.</summary>
    void Feed();

    /// <summary>Starts, or starts over, at its post.</summary>
    /// <param name="kind">What sort of enemy.</param>
    /// <param name="home">Where its post is.</param>
    /// <param name="patrol">How far it walks either side of the post.</param>
    /// <param name="minimum">The leftmost it can stand.</param>
    /// <param name="maximum">The rightmost it can stand.</param>
    /// <param name="facingRight">Which way it starts facing.</param>
    /// <param name="perch">How far above its post one that hangs waits.</param>
    void Begin(EnemyKind kind, float home, float patrol, float minimum, float maximum, bool facingRight, float perch = 0);

    /// <summary>Advances one physics step.</summary>
    /// <param name="view">What it knows.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    /// <returns>What it did.</returns>
    EnemyStep Step(EnemyView view, double delta);

    /// <summary>Gets a blow as it would land, which armour may turn and ice may answer.</summary>
    /// <param name="hit">The blow as it was dealt.</param>
    /// <returns>The blow as it lands.</returns>
    Hit Meet(Hit hit);

    /// <summary>Takes a blow.</summary>
    /// <param name="hit">The blow.</param>
    /// <returns>Whether it died of it.</returns>
    bool Take(Hit hit);

    /// <summary>
    /// Sets it alight, or feeds the flames already on it. Stone and ice do not take, and a wet one only dries. A
    /// cooled ember slime catches again.
    /// </summary>
    /// <param name="from">Where whoever lit it stands.</param>
    void Ignite(float from);

    /// <summary>Drenches it, which puts out flames and cools an ember.</summary>
    void Soak();

    /// <summary>Chills it, which puts out flames; chilled often enough in a short while it freezes.</summary>
    /// <returns>Whether this froze it.</returns>
    bool Chill();

    /// <summary>Reels, open to attack.</summary>
    /// <param name="seconds">For how long.</param>
    void Stagger(double seconds);

    /// <summary>Is left reeling by a great bell, which even the mightiest cannot shake off sooner.</summary>
    /// <param name="seconds">For how long.</param>
    void Daze(double seconds);

    /// <summary>Is held fast where it is, open to attack.</summary>
    /// <param name="seconds">For how long; the strong tear free sooner.</param>
    void Snare(double seconds);

    /// <summary>Goes to look at a noise, unless already hunting.</summary>
    /// <param name="x">Where the noise was.</param>
    void Hear(float x);

    /// <summary>Loses track of the player entirely.</summary>
    void Forget();

    /// <summary>
    /// Takes on the state another machine reports, so that it is shown right and can be carried on with from there.
    /// </summary>
    /// <param name="state">What it is doing.</param>
    /// <param name="health">Its health.</param>
    /// <param name="x">Its horizontal position.</param>
    /// <param name="facingRight">Whether it faces right.</param>
    /// <param name="height">How far above its post it flies.</param>
    /// <param name="awareness">How far it has noticed someone.</param>
    /// <param name="alight">Whether it is on fire.</param>
    /// <param name="chilled">Whether frost has begun to take it.</param>
    /// <param name="wet">Whether it is dripping wet.</param>
    /// <param name="bared">Whether its coat of ice has been melted off it.</param>
    void Adopt(EnemyState state, float health, float x, bool facingRight, float height, float awareness, bool alight = false, bool chilled = false, bool wet = false, bool bared = false);

    /// <summary>Sets it hunting at once, as a call for help does.</summary>
    /// <param name="x">Where the player is.</param>
    void Rouse(float x);
}

/// <inheritdoc cref="IEnemyBrain" />
[Transient]
internal sealed class EnemyBrain : IEnemyBrain
{
    private readonly double memory = 3;
    private readonly float hover = 36;
    private readonly float lowest = 10;
    private readonly float swoopFrom = 90;
    private readonly float swoopSpeed = 190;
    private readonly float slamReach = 240;
    private readonly double hopRate = 8;
    private readonly float biteReach = 34;
    private readonly float turnedAside = 0.15f;
    private readonly double turnTime = 0.8;
    private readonly double shieldTurnTime = 0.45;
    private readonly float blocked = 0.1f;
    private readonly double upturnedFor = 3;
    private readonly double flailRate = 7;
    private readonly float springFrom = 22;
    private readonly double giveawayEvery = 4;
    private readonly double giveawayFor = 0.25;
    private readonly float senseBeneath = 44;
    private readonly float dropSpeed = 320;
    private readonly float climbSpeed = 45;
    private readonly float spitFrom = 60;
    private readonly float spitTo = 170;
    private readonly double spitEvery = 3.5;
    private readonly float lobFrom = 150;
    private readonly float lobTo = 340;
    private readonly float lobHeight = 170;
    private readonly double lobEvery = 2.6;
    private readonly double slowHopRate = 6.5;
    private readonly double burnsFor = 3;
    private readonly double burnEvery = 0.5;
    private readonly double chillLasts = 4;
    private readonly int chillsToFreeze = 3;
    private readonly float thawing = 1.5f;
    private readonly float shattering = 1.4f;
    private readonly float stoneAside = 0.25f;
    private readonly float quakeReach = 100;
    private readonly float fistReach = 20;
    private readonly float bellyReach = 44;
    private readonly double wetLasts = 8;
    private readonly double cooledFor = 8;
    private readonly float conducting = 1.5f;
    private readonly float softened = 1.5f;
    private readonly float seared = 1.5f;
    private readonly float numbed = 0.4f;
    private readonly float iceAside = 0.35f;
    private readonly double bareFor = 8;
    private readonly float shrugged = 0.25f;
    private readonly float quenching = 1.5f;
    private readonly float doused = 1.3f;
    private readonly float slagAside = 0.2f;
    private readonly float pounceFrom = 120;
    private readonly float pounceSpeed = 215;
    private readonly double leapTime = 0.5;
    private readonly float surfaceFrom = 56;
    private readonly double riseFor = 0.6;
    private readonly float underBelly = 60;
    private double rising;
    private double dazed;
    private readonly float brassAside = 0.15f;
    private readonly float frenzy = 1.3f;
    private readonly float feeds = 0.2f;
    private double bared;
    private double wet;
    private double cooled;
    private double alight;
    private double burnWait;
    private double chill;
    private int chills;
    private float perch;
    private double spitWait;
    private bool spitting;
    private double turning;
    private EnemyKind kind;
    private float home;
    private float patrol;
    private float minimum;
    private float maximum;
    private float lastSeen;
    private double timer;
    private double clock;
    private double rest;
    private double unseen;
    private double cooldown;
    private double length;
    private bool patrolRight;
    private double slamWait;
    private float swoopTo;
    private bool slamming;
    private bool struck;
    private bool callDue;
    private bool called;

    /// <inheritdoc />
    public EnemyStats Stats { get; private set; }

    /// <inheritdoc />
    public EnemyState State { get; private set; }

    /// <inheritdoc />
    public float Health { get; private set; }

    /// <inheritdoc />
    public float Awareness { get; private set; }

    /// <inheritdoc />
    public float X { get; private set; }

    /// <inheritdoc />
    public bool FacingRight { get; private set; }

    /// <inheritdoc />
    public bool Unaware => kind != EnemyKind.Dummy && State is EnemyState.Patrol or EnemyState.Suspicious;

    /// <inheritdoc />
    public bool Disguised => State == EnemyState.Patrol && (kind == EnemyKind.Mimic || (kind == EnemyKind.Drowned && Math.Abs(X - home) < 1));

    /// <inheritdoc />
    public bool Helpless => kind != EnemyKind.Dummy && State is EnemyState.Staggered or EnemyState.Frozen or EnemyState.Snared;

    /// <inheritdoc />
    public bool Guarding => kind == EnemyKind.Shieldbearer && Alive && !Helpless && State != EnemyState.Recover;

    /// <inheritdoc />
    public bool Alive => State != EnemyState.Dead;

    /// <inheritdoc />
    public float Height { get; private set; }

    /// <inheritdoc />
    public bool Alight => Alive && (alight > 0 || Lit);

    /// <inheritdoc />
    public bool Wet => Alive && wet > 0;

    private bool Lit => kind == EnemyKind.EmberSlime && cooled <= 0;

    /// <inheritdoc />
    public bool Chilled => Alive && chills > 0;

    /// <inheritdoc />
    public bool Bared => Alive && bared > 0;

    /// <inheritdoc />
    public float KindledFrom { get; private set; }

    /// <inheritdoc />
    public bool Enraged => Stats.Boss && Health <= Stats.Health / 2;

    /// <inheritdoc />
    public Champion Champion { get; private set; }

    /// <inheritdoc />
    public void Crown(Champion champion)
    {
        if (champion == Champion.None || Champion != Champion.None || !Alive || Stats.Boss || kind == EnemyKind.Dummy)
        {
            return;
        }

        Champion = champion;
        float stout = champion switch
        {
            Champion.Hulking => 2.2f,
            Champion.Frenzied => 1.5f,
            Champion.Leeching => 1.7f,
            _ => 1.4f,
        };
        float share = Health / Stats.Health;
        Stats = Stats with
        {
            Health = Stats.Health * stout,
            Damage = Stats.Damage * (champion == Champion.Hulking ? 1.3f : 1.15f),
            Sturdy = Stats.Sturdy || champion == Champion.Hulking,
        };
        Health = Stats.Health * share;
    }

    /// <inheritdoc />
    public void Feed()
    {
        if (Champion == Champion.Leeching && Alive)
        {
            Health = Math.Min(Health + (Stats.Health * feeds), Stats.Health);
        }
    }

    /// <inheritdoc />
    public void Begin(EnemyKind kind, float home, float patrol, float minimum, float maximum, bool facingRight, float perch = 0)
    {
        this.kind = kind;
        this.home = home;
        this.patrol = patrol;
        this.minimum = minimum;
        this.maximum = maximum;
        Stats = kind switch
        {
            EnemyKind.Skeleton => new EnemyStats(60, 14, 52, 36, 0.55, 0.6, 170),
            EnemyKind.Bandit => new EnemyStats(42, 11, 60, 250, 0.8, 0.9, 260, Ranged: true),
            EnemyKind.Brute => new EnemyStats(200, 30, 34, 48, 0.85, 0.9, 160, Sturdy: true),
            EnemyKind.Bat => new EnemyStats(22, 8, 70, 18, 0.4, 0.8, 190, Flies: true),
            EnemyKind.BarrowKing => new EnemyStats(520, 26, 42, 60, 0.8, 1, 300, Sturdy: true, Boss: true),
            EnemyKind.Slime => new EnemyStats(34, 7, 40, 40, 0.5, 0.9, 140),
            EnemyKind.Briar => new EnemyStats(48, 10, 0, 210, 0.7, 1.1, 220, Ranged: true),
            EnemyKind.Shellback => new EnemyStats(70, 12, 26, 34, 0.7, 1.1, 150),
            EnemyKind.Mimic => new EnemyStats(90, 16, 55, 34, 0.55, 0.9, 160),
            EnemyKind.Wisp => new EnemyStats(26, 9, 45, 150, 0.7, 1.4, 190, Ranged: true, Flies: true),
            EnemyKind.Spider => new EnemyStats(44, 10, 40, 30, 0.55, 0.7, 170, Hangs: true),
            EnemyKind.SlimeQueen => new EnemyStats(420, 18, 40, 48, 0.7, 1, 320, Sturdy: true, Boss: true),
            EnemyKind.Golem => new EnemyStats(160, 22, 24, 24, 0.9, 1.3, 150, Sturdy: true),
            EnemyKind.EmberSlime => new EnemyStats(58, 12, 36, 40, 0.55, 0.9, 140),
            EnemyKind.FrostWolf => new EnemyStats(46, 11, 92, 28, 0.45, 0.9, 220, Pounces: true, ColdBorn: true),
            EnemyKind.Imp => new EnemyStats(28, 6, 64, 190, 0.7, 1.3, 220, Ranged: true, ColdBorn: true),
            EnemyKind.Troll => new EnemyStats(460, 24, 36, 52, 0.85, 1, 300, Sturdy: true, Boss: true, ColdBorn: true),
            EnemyKind.Shieldbearer => new EnemyStats(80, 15, 38, 40, 0.65, 1.1, 180),
            EnemyKind.Toad => new EnemyStats(52, 11, 48, 84, 0.65, 1.1, 200),
            EnemyKind.Drowned => new EnemyStats(95, 18, 30, 36, 0.7, 1, 140),
            EnemyKind.Gulper => new EnemyStats(480, 22, 34, 120, 0.8, 1.1, 320, Sturdy: true, Boss: true),
            EnemyKind.Sapper => new EnemyStats(46, 18, 54, 200, 0.75, 1.8, 230, Ranged: true),
            EnemyKind.Warden => new EnemyStats(440, 24, 30, 56, 0.9, 1.2, 320, Sturdy: true, Boss: true),
            EnemyKind.CinderHound => new EnemyStats(52, 13, 96, 28, 0.45, 0.9, 220, Pounces: true, FireBorn: true),
            EnemyKind.PyreImp => new EnemyStats(30, 8, 64, 190, 0.7, 1.3, 220, Ranged: true, FireBorn: true),
            EnemyKind.Colossus => new EnemyStats(500, 26, 30, 56, 0.9, 1.2, 320, Sturdy: true, Boss: true, FireBorn: true),
            _ => new EnemyStats(1000, 0, 0, 0, 0, 0, 0, Sturdy: true),
        };
        Champion = Champion.None;
        Health = Stats.Health;
        X = home;
        FacingRight = facingRight;
        patrolRight = facingRight;
        State = EnemyState.Patrol;
        Awareness = 0;
        timer = 0;
        clock = 0;
        rest = 0;
        cooldown = 0;
        slamWait = 2;
        slamming = false;
        callDue = false;
        called = false;
        turning = 0;
        this.perch = Stats.Hangs ? perch : 0;
        spitWait = 1;
        spitting = false;
        alight = 0;
        chill = 0;
        chills = 0;
        wet = 0;
        cooled = 0;
        bared = 0;
        rising = 0;
        dazed = 0;
        Height = Stats.Flies ? hover : this.perch;
    }

    /// <inheritdoc />
    public EnemyStep Step(EnemyView view, double delta)
    {
        // Its whole self runs fast, legs with the ground they cover, so that nothing slides.
        delta *= Champion == Champion.Frenzied && Alive ? frenzy : 1;
        clock += delta;
        dazed = State == EnemyState.Staggered ? Math.Max(dazed - delta, 0) : 0;
        cooldown = Math.Max(cooldown - delta, 0);
        slamWait = Math.Max(slamWait - delta, 0);
        spitWait = Math.Max(spitWait - delta, 0);
        bool burns = Smoulder(delta);
        EnemyStep step = Think(view, delta);
        if (Stats.Flies)
        {
            Fly(delta);
        }
        else if (Stats.Hangs)
        {
            Dangle(delta);
        }

        bool calls = callDue && Alive;
        callDue = false;
        return step with { Height = Height, Calls = calls, Burns = burns };
    }

    private EnemyStep Think(EnemyView view, double delta)
    {
        if (State == EnemyState.Dead)
        {
            timer += delta;
            return Pose(3, 2 + Math.Min((int)(timer / 0.15), 3));
        }

        if (kind == EnemyKind.Dummy)
        {
            return Wobble(delta);
        }

        if (State is EnemyState.Frozen or EnemyState.Staggered or EnemyState.Hurt or EnemyState.Snared)
        {
            return Reel(view, delta);
        }

        if (Stats.Hangs && Height > 0)
        {
            return Aloft(view);
        }

        if (Disguised)
        {
            return LieInWait(view);
        }

        // Coming up out of the mire it can only be watched, and struck.
        if (rising > 0)
        {
            rising -= delta;
            return Pose(4, 2 + Math.Min((int)((1 - (rising / riseFor)) * 4), 3));
        }

        if (State == EnemyState.WindUp)
        {
            return WindUp(view, delta);
        }

        if (State == EnemyState.Swoop)
        {
            return Swoop(view, delta);
        }

        if (State == EnemyState.Recover)
        {
            timer -= delta;
            if (timer <= 0)
            {
                State = EnemyState.Alert;
            }

            return Pose(AttackRow, 3 + Math.Min((int)((1 - (timer / length)) * 3), 2));
        }

        Sense(view, delta);
        return State switch
        {
            EnemyState.Alert => Hunt(view, delta),
            EnemyState.Suspicious => Search(delta),
            _ => Walk(delta),
        };
    }

    /// <inheritdoc />
    public Hit Meet(Hit hit)
    {
        if (State == EnemyState.Frozen)
        {
            if (hit.Kind == HitKind.Fire)
            {
                return hit with { Damage = hit.Damage * thawing, Reaction = Reaction.Thaw };
            }

            if (!Stats.Boss && hit.Kind is HitKind.Heavy or HitKind.Finisher)
            {
                return hit with { Damage = hit.Damage * shattering, Reaction = Reaction.Shatter };
            }
        }

        // Fire cannot hurt what is already burning, and a cooled crust is soft to everything else.
        if (Alive && kind == EnemyKind.EmberSlime)
        {
            if (Lit && hit.Kind is HitKind.Fire or HitKind.Burn)
            {
                return hit with { Damage = 0, Knockback = 0, Glanced = true };
            }

            if (!Lit && hit.Kind is not (HitKind.Fire or HitKind.Burn))
            {
                hit = hit with { Damage = hit.Damage * softened };
            }
        }

        if (Wet)
        {
            if (hit.Kind == HitKind.Lightning)
            {
                return hit with { Damage = hit.Damage * conducting, Reaction = Reaction.Conduct };
            }

            if (hit.Kind == HitKind.Fire || hit.Coating == Coating.Cinder)
            {
                hit = hit with { Reaction = Reaction.Steam };
            }
        }

        // What was born in the cold hates fire and hardly feels frost.
        if (Alive && Stats.ColdBorn)
        {
            if (hit.Kind is HitKind.Fire or HitKind.Burn)
            {
                hit = hit with { Damage = hit.Damage * seared };
            }
            else if (hit.Kind == HitKind.Frost)
            {
                hit = hit with { Damage = hit.Damage * numbed };
            }
        }

        // What was born in the fire shrugs it off, and suffers for frost and a drenching.
        if (Alive && Stats.FireBorn)
        {
            if (hit.Kind is HitKind.Fire or HitKind.Burn)
            {
                hit = hit with { Damage = hit.Damage * shrugged };
            }
            else if (hit.Kind == HitKind.Frost)
            {
                hit = hit with { Damage = hit.Damage * quenching };
            }
            else if (Wet && !Stats.Boss && hit.Kind != HitKind.Lightning)
            {
                hit = hit with { Damage = hit.Damage * doused };
            }
        }

        // Molten slag takes a blade without a mark until it has been cooled hard enough to crack.
        if (Alive && kind == EnemyKind.Colossus)
        {
            if (bared > 0)
            {
                hit = hit with { Damage = hit.Damage * softened };
            }
            else if (!Helpless && hit.Kind is HitKind.Light or HitKind.Finisher or HitKind.Arrow && hit.Coating != Coating.Rime)
            {
                return hit with { Damage = hit.Damage * slagAside, Knockback = 0, Glanced = true };
            }
        }

        if (Alive && kind == EnemyKind.Troll)
        {
            if (bared > 0)
            {
                hit = hit with { Damage = hit.Damage * softened };
            }
            else if (!Helpless && hit.Kind is HitKind.Light or HitKind.Finisher or HitKind.Arrow && hit.Coating != Coating.Cinder)
            {
                return hit with { Damage = hit.Damage * iceAside, Knockback = 0, Glanced = true };
            }
        }

        // A shield only covers the front, and is swung wide while its owner follows a blow through.
        if (Guarding && hit.Kind is HitKind.Light or HitKind.Finisher or HitKind.Arrow && (hit.FromX >= X) == FacingRight)
        {
            return hit with { Damage = hit.Damage * blocked, Knockback = 0, Glanced = true };
        }

        // Brass turns every blow, whatever it is made of, until the Warden has been left reeling.
        if (Alive && kind == EnemyKind.Warden && !Helpless && hit.Kind != HitKind.Burn)
        {
            return hit with { Damage = hit.Damage * brassAside, Knockback = 0, Glanced = true };
        }

        // A shellback's armour is in front; a golem is stone all round.
        float? turned = !Alive || Helpless || hit.Kind is not (HitKind.Light or HitKind.Finisher or HitKind.Arrow) ? null
            : kind == EnemyKind.Golem ? stoneAside
            : kind == EnemyKind.Shellback && (hit.FromX >= X) == FacingRight ? turnedAside
            : null;
        return turned is float share ? hit with { Damage = hit.Damage * share, Knockback = 0, Glanced = true } : hit;
    }

    /// <inheritdoc />
    public bool Take(Hit hit)
    {
        if (!Alive)
        {
            return false;
        }

        if (kind == EnemyKind.Dummy)
        {
            State = EnemyState.Hurt;
            timer = 0.3;
            return false;
        }

        rising = 0;
        Health -= hit.Damage;
        if (hit.Kind == HitKind.Burn)
        {
            // Flames wear at it without telling it where anyone is.
            if (Health > 0)
            {
                Hear(hit.FromX);
                CallBrood();
                return false;
            }
        }

        Awareness = 1;
        lastSeen = hit.FromX;
        unseen = 0;
        float shoved = kind == EnemyKind.Briar ? 0 : Stats.Sturdy ? 0.25f : 1;
        X = Math.Clamp(X + (Math.Sign(X - hit.FromX) * hit.Knockback * shoved), minimum, maximum);
        if (Health <= 0)
        {
            Health = 0;
            State = EnemyState.Dead;
            timer = 0;
            return true;
        }

        CallBrood();
        if (hit.Reaction is Reaction.Thaw or Reaction.Shatter)
        {
            // The ice is gone, and what follows is judged without it.
            State = EnemyState.Alert;
        }

        if (hit.Kind == HitKind.Frost && Stats.ColdBorn)
        {
            // Frost only puts out what burns and puts back what melted.
            alight = 0;
            bared = 0;
        }

        if (hit.Kind == HitKind.Frost && kind == EnemyKind.Colossus)
        {
            bared = bareFor;
        }

        if (hit.Kind == HitKind.Frost && !Stats.ColdBorn && kind != EnemyKind.Colossus)
        {
            alight = 0;
            Freeze();
        }
        else if (hit.Glanced || (Stats.Boss && hit.Kind != HitKind.Lightning))
        {
            // Armour takes a glancing blow whole, and nothing short of lightning or a parry breaks a boss's stride.
            if (State is EnemyState.Patrol or EnemyState.Suspicious)
            {
                State = EnemyState.Alert;
            }
        }
        else if (hit.Kind is HitKind.Heavy or HitKind.Lightning || (hit.Kind == HitKind.Finisher && !Stats.Sturdy && kind != EnemyKind.Shellback))
        {
            Stagger(Stats.Sturdy ? 0.8 : 1.2);
        }
        else if (!Stats.Sturdy && State is not (EnemyState.Frozen or EnemyState.Staggered or EnemyState.Snared))
        {
            State = EnemyState.Hurt;
            timer = 0.25;
        }
        else if (State is EnemyState.Patrol or EnemyState.Suspicious)
        {
            State = EnemyState.Alert;
        }

        return false;
    }

    /// <inheritdoc />
    public void Ignite(float from)
    {
        if (!Alive || kind is EnemyKind.Golem or EnemyKind.Warden || State == EnemyState.Frozen)
        {
            return;
        }

        if (kind == EnemyKind.EmberSlime)
        {
            cooled = 0;
            wet = 0;
            return;
        }

        // Fire only dries what was born in it, and sets a cooled colossus glowing again.
        if (Stats.FireBorn)
        {
            wet = 0;
            bared = 0;
            return;
        }

        if (wet > 0)
        {
            wet = 0;
            return;
        }

        if (kind == EnemyKind.Troll)
        {
            bared = bareFor;
        }

        if (alight <= 0)
        {
            burnWait = burnEvery;
        }

        alight = burnsFor;
        chill = 0;
        chills = 0;
        KindledFrom = from;
    }

    /// <inheritdoc />
    public bool Chill()
    {
        if (!Alive || kind == EnemyKind.Dummy || State == EnemyState.Frozen)
        {
            return false;
        }

        alight = 0;
        if (Stats.ColdBorn)
        {
            bared = 0;
            return false;
        }

        if (kind == EnemyKind.Colossus)
        {
            bared = bareFor;
            return false;
        }

        cooled = cooledFor;
        chill = chillLasts;

        // The water on it takes the frost all at once.
        chills = wet > 0 ? chillsToFreeze : chills + 1;
        if (chills < chillsToFreeze)
        {
            return false;
        }

        Freeze();
        return true;
    }

    /// <inheritdoc />
    public void Soak()
    {
        // Water runs off a chest as off any other: drips and a tint would give a disguised mimic away.
        if (!Alive || Disguised || kind == EnemyKind.Dummy || State == EnemyState.Frozen)
        {
            return;
        }

        alight = 0;
        cooled = cooledFor;
        wet = wetLasts;
        if (kind == EnemyKind.Colossus)
        {
            bared = bareFor;
        }
    }

    /// <inheritdoc />
    public void Stagger(double seconds)
    {
        if (Alive && kind != EnemyKind.Dummy)
        {
            rising = 0;
            State = EnemyState.Staggered;
            // However a shellback was thrown, it is a while getting back on its feet.
            double reeling = Stats.Boss ? Math.Min(seconds, 0.7) : kind == EnemyKind.Shellback ? upturnedFor : seconds;
            timer = dazed > 0 ? Math.Max(dazed, reeling) : reeling;
        }
    }

    /// <inheritdoc />
    public void Daze(double seconds)
    {
        if (Alive && kind != EnemyKind.Dummy)
        {
            State = EnemyState.Staggered;
            dazed = seconds;
            timer = seconds;
        }
    }

    /// <inheritdoc />
    public void Snare(double seconds)
    {
        if (Alive && kind != EnemyKind.Dummy && !Disguised)
        {
            State = EnemyState.Snared;
            Awareness = 1;
            timer = Stats.Boss ? Math.Min(seconds, 0.7) : Stats.Sturdy ? seconds / 2 : seconds;
        }
    }

    /// <inheritdoc />
    public void Adopt(EnemyState state, float health, float x, bool facingRight, float height, float awareness, bool alight = false, bool chilled = false, bool wet = false, bool bared = false)
    {
        if (state != State)
        {
            // Long enough to finish what it was at; the dead are long past falling.
            timer = state == EnemyState.Dead ? 1 : 0.4;
            length = timer;
        }

        State = state;
        Health = Math.Clamp(health, 0, Stats.Health);
        X = Math.Clamp(x, minimum, maximum);
        FacingRight = facingRight;
        patrolRight = facingRight;
        Height = height;
        Awareness = Math.Clamp(awareness, 0, 1);
        lastSeen = X;
        unseen = 0;

        // Long enough to carry on with, should this machine take over.
        if (kind == EnemyKind.EmberSlime)
        {
            cooled = alight ? 0 : Math.Max(cooled, 1);
            this.alight = 0;
        }
        else
        {
            this.alight = alight ? Math.Max(this.alight, 1) : 0;
        }

        this.wet = wet ? Math.Max(this.wet, 1) : 0;
        this.bared = bared ? Math.Max(this.bared, 1) : 0;
        chills = chilled ? Math.Max(chills, 1) : 0;
        chill = chilled ? Math.Max(chill, 1) : 0;

        // The brood is only called once, whoever was watching when it was.
        called |= Enraged;
    }

    /// <inheritdoc />
    public void Rouse(float x)
    {
        if (Alive && kind != EnemyKind.Dummy)
        {
            rising = kind == EnemyKind.Drowned && Disguised ? riseFor : rising;
            State = EnemyState.Alert;
            Awareness = 1;
            lastSeen = x;
            unseen = 0;
            FacingRight = x >= X;
            cooldown = 0.8;
        }
    }

    /// <inheritdoc />
    public void Hear(float x)
    {
        if (kind != EnemyKind.Dummy && !Disguised && State is EnemyState.Patrol or EnemyState.Suspicious)
        {
            State = EnemyState.Suspicious;
            Awareness = Math.Max(Awareness, 0.4f);
            lastSeen = x;
            FacingRight = x >= X;
            timer = 0;
        }
    }

    /// <inheritdoc />
    public void Forget()
    {
        if (Alive && State is not (EnemyState.Frozen or EnemyState.Staggered or EnemyState.Snared or EnemyState.Patrol))
        {
            State = EnemyState.Suspicious;
            Awareness = 0.4f;
            lastSeen = X;
            timer = 1.5;
        }
    }

    private void CallBrood()
    {
        if (!called && Enraged)
        {
            called = true;
            callDue = true;
        }
    }

    private void Freeze()
    {
        State = EnemyState.Frozen;
        timer = Stats.Boss ? 0.6 : Stats.Sturdy ? 1.2 : 2.5;
        chill = 0;
        chills = 0;
        wet = 0;
        cooled = cooledFor;
    }

    // Counts down the flames and the frost, and says when the flames bite.
    private bool Smoulder(double delta)
    {
        wet = Math.Max(wet - delta, 0);
        bared = Math.Max(bared - delta, 0);
        cooled = Math.Max(cooled - delta, 0);
        if (chills > 0)
        {
            chill -= delta;
            if (chill <= 0)
            {
                chills = 0;
            }
        }

        if (!Alive || alight <= 0)
        {
            return false;
        }

        alight -= delta;
        burnWait -= delta;
        if (burnWait > 0)
        {
            return false;
        }

        burnWait += burnEvery;
        return true;
    }

    // A mimic neither looks nor listens: it waits to be stood by. Now and then its lid gives it away. The drowned wait
    // the same way under the surface, where only the crown of a skull shows, and reach further.
    private EnemyStep LieInWait(EnemyView view)
    {
        bool drowned = kind == EnemyKind.Drowned;
        if (view.PlayerAlive && Math.Abs(view.PlayerX - X) <= (drowned ? surfaceFrom : springFrom) && Math.Abs(view.PlayerDy) < 24)
        {
            Rouse(view.PlayerX);
            return drowned ? Pose(4, 2) : Stand();
        }

        if (drowned)
        {
            return Pose(4, Cycle(1.5, 2));
        }

        // Settled again, it sits the way a chest does.
        FacingRight = true;
        return Pose(0, clock % giveawayEvery >= giveawayEvery - giveawayFor ? 1 : 0);
    }

    // A mimic's first two standing frames are its disguise, and the rest it breathing.
    private EnemyStep Stand()
        => kind == EnemyKind.Mimic ? Pose(0, 2 + Cycle(5, 4)) : Pose(0, Cycle(5, 6));

    private void Sense(EnemyView view, double delta)
    {
        bool noticing = view.Notice > 0 && view.PlayerAlive;
        if (noticing)
        {
            lastSeen = view.PlayerX;
            unseen = 0;
        }
        else
        {
            unseen += delta;
        }

        if (State == EnemyState.Alert)
        {
            if (unseen > memory || !view.PlayerAlive)
            {
                State = EnemyState.Suspicious;
                Awareness = 0.5f;
                timer = 0;
            }

            return;
        }

        Awareness = noticing ? Math.Min(Awareness + (view.Notice * (float)delta), 1) : Math.Max(Awareness - (0.25f * (float)delta), 0);
        if (Awareness >= 1)
        {
            State = EnemyState.Alert;
        }
        else if (Awareness >= 0.3f && State == EnemyState.Patrol)
        {
            State = EnemyState.Suspicious;
            timer = 0;
        }
    }

    private EnemyStep Hunt(EnemyView view, double delta)
    {
        float target = unseen > 0 ? lastSeen : view.PlayerX;
        float distance = Math.Abs(target - X);
        if (!Turn(target >= X, delta))
        {
            return Stand();
        }

        bool level = Math.Abs(view.PlayerDy) < (Stats.Ranged || Stats.Flies ? 100 : 40);

        // A golem has one attack: both fists into the ground, from as far off as its wave is worth sending.
        if (kind == EnemyKind.Golem && unseen <= 0 && level && distance <= quakeReach && cooldown <= 0)
        {
            BeginAttack(true);
            return Pose(2, 0);
        }

        // The queen lobs gel at whoever keeps far off or has climbed out of her reach.
        if (kind == EnemyKind.SlimeQueen && unseen <= 0 && spitWait <= 0 && cooldown <= 0 && (!level || distance >= lobFrom) && distance <= lobTo && Math.Abs(view.PlayerDy) < lobHeight)
        {
            spitWait = lobEvery * (Enraged ? 0.75 : 1);
            BeginAttack(false);
            spitting = true;
            return Pose(2, 0);
        }

        // A spider spits from a distance now and then, and otherwise closes to bite.
        if (kind == EnemyKind.Spider && unseen <= 0 && spitWait <= 0 && cooldown <= 0 && distance >= spitFrom && distance <= spitTo && Math.Abs(view.PlayerDy) < 100)
        {
            spitWait = spitEvery;
            BeginAttack(false);
            spitting = true;
            return Pose(2, 0);
        }

        if (Stats.Pounces && unseen <= 0 && level && distance <= pounceFrom && cooldown <= 0)
        {
            BeginAttack(false);
            return Pose(2, 0);
        }

        if (Stats.Flies)
        {
            return Stats.Ranged ? Haunt(target, distance, level && unseen <= 0, delta) : Circle(target, distance, level && unseen <= 0, delta);
        }
        if (Stats.Ranged && distance < 70 && unseen <= 0 && Move(X - (Math.Sign(target - X) * 100), Stats.Speed, delta))
        {
            return Pose(1, Gait(8));
        }

        // Old Gulper throws its weight about when crowded, which has to be leapt.
        if (kind == EnemyKind.Gulper && unseen <= 0 && level && distance <= underBelly && slamWait <= 0 && cooldown <= 0)
        {
            BeginAttack(true);
            return Pose(AttackRow, 0);
        }

        if (unseen <= 0 && level && distance <= Stats.Range)
        {
            if (cooldown <= 0)
            {
                BeginAttack(false);
            }

            return Stand();
        }

        if (Stats.Boss && unseen <= 0 && level && distance <= slamReach && slamWait <= 0 && cooldown <= 0)
        {
            BeginAttack(true);
            return Pose(AttackRow, 0);
        }

        bool moved = distance > 8 && Move(target, Stats.Speed, delta);

        // One that pounces has a fifth row to run in.
        return !moved ? Stand() : Stats.Pounces ? Pose(4, Gait(12)) : Pose(1, Gait(8));
    }

    // A shellback is slow to turn about, which is the chance to get behind it.
    private bool Turn(bool right, double delta)
    {
        if (kind is EnemyKind.Shellback or EnemyKind.Shieldbearer && right != FacingRight)
        {
            turning += delta;
            if (turning < (kind == EnemyKind.Shellback ? turnTime : shieldTurnTime))
            {
                return false;
            }
        }

        turning = 0;
        FacingRight = right;
        return true;
    }

    private void BeginAttack(bool slam)
    {
        State = EnemyState.WindUp;
        slamming = slam;
        spitting = false;

        // A wave takes longer to raise than a blow, and everything comes quicker once a boss is enraged.
        length = (Stats.WindUp + (slam ? 0.3 : 0)) * (Enraged ? 0.75 : 1);
        timer = length;
    }

    private EnemyStep WindUp(EnemyView view, double delta)
    {
        timer -= delta;
        if (timer > 0)
        {
            // One about to pounce holds its crouch: the frames after it are in the air.
            return Pose(AttackRow, Stats.Pounces ? 0 : Math.Min((int)((1 - (timer / length)) * 3), 2));
        }

        if (Stats.Pounces || (Stats.Flies && !Stats.Ranged))
        {
            State = EnemyState.Swoop;
            length = Stats.Pounces ? leapTime : 0.7;
            timer = length;
            struck = false;

            // Through the player and out the other side.
            FacingRight = view.PlayerX >= X;
            swoopTo = Math.Clamp(view.PlayerX + (FacingRight ? 40 : -40), minimum, maximum);
            return Pose(2, Stats.Pounces ? 1 : 3);
        }

        Rest(Stats.Recover * (Enraged ? 0.7 : 1), Stats.Ranged ? 0.8 : 0.3);
        if (slamming)
        {
            slamWait = Enraged ? 3.5 : 5;

            // Whoever is right under a golem's fists or Old Gulper's belly is struck by them rather than by the wave, which starts beyond.
            float crush = kind switch { EnemyKind.Golem or EnemyKind.Warden or EnemyKind.Colossus => fistReach, EnemyKind.Gulper => bellyReach, _ => -1 };
            return Pose(AttackRow, 3) with { Slams = true, Strikes = Math.Abs(view.PlayerX - X) <= crush };
        }

        // A briar snaps at whoever has come too close to spit at.
        bool bites = !spitting && (!Stats.Ranged || (kind == EnemyKind.Briar && Math.Abs(view.PlayerX - X) <= biteReach));
        return Pose(2, 3) with { Strikes = bites, Shoots = !bites };
    }

    // Old Gulper has a row of its own for coming down on its belly.
    private int AttackRow => slamming && kind == EnemyKind.Gulper ? 4 : 2;

    private void Rest(double seconds, double pause)
    {
        State = EnemyState.Recover;
        length = seconds;
        timer = length;
        cooldown = seconds + pause;
    }

    // A flyer keeps a little way off until it is ready to dive again.
    private EnemyStep Circle(float target, float distance, bool seen, double delta)
    {
        if (seen && distance <= swoopFrom && cooldown <= 0)
        {
            BeginAttack(false);
        }
        else if (distance > swoopFrom * 0.7f)
        {
            Move(target, Stats.Speed, delta);
        }
        else if (distance < swoopFrom * 0.4f)
        {
            Move(X - (FacingRight ? 40 : -40), Stats.Speed * 0.6f, delta);
        }

        return Pose(1, Cycle(10, 6));
    }

    // A flyer that throws things stays where it can, neither closing nor letting itself be cornered.
    private EnemyStep Haunt(float target, float distance, bool seen, double delta)
    {
        if (seen && distance <= Stats.Range && cooldown <= 0)
        {
            BeginAttack(false);
        }
        else if (distance > Stats.Range * 0.8f)
        {
            Move(target, Stats.Speed, delta);
        }
        else if (distance < Stats.Range * 0.4f)
        {
            Move(X - (FacingRight ? 40 : -40), Stats.Speed * 0.8f, delta);
        }

        return Pose(1, Cycle(8, 6));
    }

    private EnemyStep Swoop(EnemyView view, double delta)
    {
        timer -= delta;
        Move(swoopTo, Stats.Pounces ? pounceSpeed : swoopSpeed, delta);
        bool low = Stats.Pounces ? Math.Abs(view.PlayerDy) < 40 : Height <= lowest + 14;
        bool bites = !struck && view.PlayerAlive && low && Math.Abs(view.PlayerX - X) <= Stats.Range;
        struck |= bites;
        int column = Stats.Pounces ? 1 + Math.Clamp((int)((1 - (timer / length)) * 3), 0, 2) : 4;

        // A leap is seen through even once it has arrived, so that it lands.
        if (timer <= 0 || (!Stats.Pounces && Math.Abs(swoopTo - X) < 2))
        {
            Rest(Stats.Recover, 0.6);
        }

        return Pose(2, column) with { Strikes = bites };
    }

    // Dives and climbs at their own pace; a flyer that is frozen, stunned or dead comes to the ground.
    private void Fly(double delta)
    {
        (float height, float speed) = State switch
        {
            EnemyState.Swoop => (lowest, 110f),
            EnemyState.WindUp => (hover + 8, 40f),
            EnemyState.Frozen or EnemyState.Staggered => (0f, 160f),
            EnemyState.Dead => (0f, 200f),
            EnemyState.Hurt => (Height, 0f),
            _ => (hover + (Mathf.Sin((float)clock * 4) * 3), 45f),
        };
        Height = Mathf.MoveToward(Height, height, speed * (float)delta);
    }

    // Hanging, it only waits: for someone to pass beneath who is not creeping.
    private EnemyStep Aloft(EnemyView view)
    {
        if (State is EnemyState.Patrol or EnemyState.Suspicious)
        {
            State = EnemyState.Patrol;
            Awareness = 0;
            if (view.PlayerAlive && !view.Quiet && view.PlayerDy > 0 && Math.Abs(view.PlayerX - X) <= senseBeneath)
            {
                Rouse(view.PlayerX);

                // Landing takes it a moment, which is the chance to step clear.
                cooldown = 0.6;
            }
        }

        return Pose(4, Cycle(5, 6));
    }

    // It falls the moment anything happens to it, and climbs back once it is home with nothing to hunt.
    private void Dangle(double delta)
    {
        bool settled = State == EnemyState.Patrol && Math.Abs(X - home) < 1;
        Height = Mathf.MoveToward(Height, settled ? perch : 0, (settled ? climbSpeed : dropSpeed) * (float)delta);
    }

    private EnemyStep Search(double delta)
    {
        timer += delta;
        FacingRight = Math.Abs(lastSeen - X) < 4 ? FacingRight : lastSeen > X;
        if (timer > 6 || (timer > 3 && Math.Abs(lastSeen - X) < 6))
        {
            State = EnemyState.Patrol;
            Awareness = 0;
        }

        bool moved = timer > 0.7 && Math.Abs(lastSeen - X) >= 6 && Move(lastSeen, Stats.Speed * 0.7f, delta);
        return moved ? Pose(1, Gait(6)) : Stand();
    }

    private EnemyStep Walk(double delta)
    {
        Awareness = Math.Max(Awareness, 0);
        if (rest > 0)
        {
            rest -= delta;
            return Stand();
        }

        float target = patrol > 0 ? home + (patrolRight ? patrol : -patrol) : home;
        target = Math.Clamp(target, minimum, maximum);
        if (Math.Abs(target - X) < 1)
        {
            if (patrol > 0)
            {
                patrolRight = !patrolRight;
                rest = 1.8;
            }

            return Stand();
        }

        FacingRight = target > X;
        Move(target, Stats.Speed * 0.5f, delta);
        return Pose(1, Gait(5));
    }

    private EnemyStep Reel(EnemyView view, double delta)
    {
        timer -= delta;
        EnemyState was = State;
        if (timer <= 0)
        {
            State = EnemyState.Alert;
            unseen = 0;
            lastSeen = view.PlayerX;
        }

        // One still on its way down shows the way it hung.
        if (Stats.Hangs && Height > 0 && was is EnemyState.Frozen or EnemyState.Snared)
        {
            return Pose(4, 0);
        }

        if (was is EnemyState.Frozen or EnemyState.Snared)
        {
            return Pose(0, kind == EnemyKind.Mimic ? 2 : 0);
        }

        // On its back, a shellback's legs flail.
        int helpless = kind == EnemyKind.Shellback ? 1 + Cycle(flailRate, 2) : 1;
        return Pose(3, was == EnemyState.Hurt ? 0 : helpless);
    }

    private EnemyStep Wobble(double delta)
    {
        if (State == EnemyState.Hurt)
        {
            timer -= delta;
            if (timer <= 0)
            {
                State = EnemyState.Patrol;
            }

            return Pose(0, 1 + ((int)(timer * 20) % 2));
        }

        return Pose(0, 0);
    }

    private bool Move(float target, float speed, double delta)
    {
        float before = X;
        if (kind is EnemyKind.Slime or EnemyKind.EmberSlime or EnemyKind.Mimic or EnemyKind.SlimeQueen or EnemyKind.Toad or EnemyKind.Gulper)
        {
            // A hopper only gets anywhere while it is off the ground, so it covers more while it is.
            if (Math.Abs(Math.Clamp(target, minimum, maximum) - X) < 0.001f)
            {
                return false;
            }

            (int landing, float stretch) = kind switch
            {
                EnemyKind.Slime or EnemyKind.EmberSlime => (3, 2f),
                EnemyKind.SlimeQueen => (3, 2.2f),
                EnemyKind.Toad => (3, 2f),
                EnemyKind.Gulper => (3, 2.2f),
                _ => (4, 1.5f),
            };
            if (Gait(hopRate) is int frame && frame >= 1 && frame <= landing)
            {
                X = Math.Clamp(Mathf.MoveToward(X, target, speed * stretch * (float)delta), minimum, maximum);
            }

            return true;
        }

        X = Math.Clamp(Mathf.MoveToward(X, target, speed * (float)delta), minimum, maximum);
        return Math.Abs(X - before) > 0.001f;
    }

    // The frame of the walk. A hopper hops at one rate however it is moving, so that its frames and its travel agree,
    // and short legs have to scuttle to keep up with their owner.
    private int Gait(double framesPerSecond)
        => Cycle(
            kind switch
            {
                EnemyKind.Slime or EnemyKind.EmberSlime or EnemyKind.Mimic or EnemyKind.Toad => hopRate,
                // Bulk makes a slower thing of every hop.
                EnemyKind.SlimeQueen or EnemyKind.Gulper => slowHopRate,
                // Short legs have to scuttle to keep up, a spider's at the rate that keeps its planted feet from sliding.
                EnemyKind.Shellback => framesPerSecond * 1.6,
                EnemyKind.Spider => framesPerSecond * 2.25,
                // On its rounds a golem goes half as fast, and its planted feet must not slide.
                EnemyKind.Golem when framesPerSecond < 6 => framesPerSecond * 0.8,
                // The same legs as a golem's, a quarter faster over the ground.
                EnemyKind.Colossus when framesPerSecond >= 6 => framesPerSecond * 1.25,
                _ => framesPerSecond,
            },
            6);

    private int Cycle(double framesPerSecond, int frames) => (int)(clock * framesPerSecond) % frames;

    private EnemyStep Pose(int row, int column) => new(X, FacingRight, row, column, Height: Height);
}
