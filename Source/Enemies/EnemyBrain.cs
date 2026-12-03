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

    /// <summary>Gets whether it is reeling or frozen, which opens it to execution.</summary>
    bool Helpless { get; }

    /// <summary>Gets whether it still stands.</summary>
    bool Alive { get; }

    /// <summary>Starts, or starts over, at its post.</summary>
    /// <param name="kind">What sort of enemy.</param>
    /// <param name="home">Where its post is.</param>
    /// <param name="patrol">How far it walks either side of the post.</param>
    /// <param name="minimum">The leftmost it can stand.</param>
    /// <param name="maximum">The rightmost it can stand.</param>
    /// <param name="facingRight">Which way it starts facing.</param>
    void Begin(EnemyKind kind, float home, float patrol, float minimum, float maximum, bool facingRight);

    /// <summary>Advances one physics step.</summary>
    /// <param name="view">What it knows.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    /// <returns>What it did.</returns>
    EnemyStep Step(EnemyView view, double delta);

    /// <summary>Takes a blow.</summary>
    /// <param name="hit">The blow.</param>
    /// <returns>Whether it died of it.</returns>
    bool Take(Hit hit);

    /// <summary>Reels, open to attack.</summary>
    /// <param name="seconds">For how long.</param>
    void Stagger(double seconds);

    /// <summary>Goes to look at a noise, unless already hunting.</summary>
    /// <param name="x">Where the noise was.</param>
    void Hear(float x);

    /// <summary>Loses track of the player entirely.</summary>
    void Forget();
}

/// <inheritdoc cref="IEnemyBrain" />
[Transient]
internal sealed class EnemyBrain : IEnemyBrain
{
    private readonly double memory = 3;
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
    public bool Helpless => kind != EnemyKind.Dummy && State is EnemyState.Staggered or EnemyState.Frozen;

    /// <inheritdoc />
    public bool Alive => State != EnemyState.Dead;

    /// <inheritdoc />
    public void Begin(EnemyKind kind, float home, float patrol, float minimum, float maximum, bool facingRight)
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
            _ => new EnemyStats(1000, 0, 0, 0, 0, 0, 0, Sturdy: true),
        };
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
    }

    /// <inheritdoc />
    public EnemyStep Step(EnemyView view, double delta)
    {
        clock += delta;
        cooldown = Math.Max(cooldown - delta, 0);
        if (State == EnemyState.Dead)
        {
            timer += delta;
            return Pose(3, 2 + Math.Min((int)(timer / 0.15), 3));
        }

        if (kind == EnemyKind.Dummy)
        {
            return Wobble(delta);
        }

        if (State is EnemyState.Frozen or EnemyState.Staggered or EnemyState.Hurt)
        {
            return Reel(view, delta);
        }

        if (State == EnemyState.WindUp)
        {
            return WindUp(delta);
        }

        if (State == EnemyState.Recover)
        {
            timer -= delta;
            if (timer <= 0)
            {
                State = EnemyState.Alert;
            }

            return Pose(2, 3 + Math.Min((int)((1 - (timer / length)) * 3), 2));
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

        Health -= hit.Damage;
        Awareness = 1;
        lastSeen = hit.FromX;
        unseen = 0;
        X = Math.Clamp(X + (Math.Sign(X - hit.FromX) * hit.Knockback * (Stats.Sturdy ? 0.25f : 1)), minimum, maximum);
        if (Health <= 0)
        {
            Health = 0;
            State = EnemyState.Dead;
            timer = 0;
            return true;
        }

        if (hit.Kind == HitKind.Frost)
        {
            State = EnemyState.Frozen;
            timer = Stats.Sturdy ? 1.2 : 2.5;
        }
        else if (hit.Kind is HitKind.Heavy or HitKind.Lightning || (hit.Kind == HitKind.Finisher && !Stats.Sturdy))
        {
            Stagger(Stats.Sturdy ? 0.8 : 1.2);
        }
        else if (!Stats.Sturdy && State is not (EnemyState.Frozen or EnemyState.Staggered))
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
    public void Stagger(double seconds)
    {
        if (Alive && kind != EnemyKind.Dummy)
        {
            State = EnemyState.Staggered;
            timer = seconds;
        }
    }

    /// <inheritdoc />
    public void Hear(float x)
    {
        if (kind != EnemyKind.Dummy && State is EnemyState.Patrol or EnemyState.Suspicious)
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
        if (Alive && State is not (EnemyState.Frozen or EnemyState.Staggered or EnemyState.Patrol))
        {
            State = EnemyState.Suspicious;
            Awareness = 0.4f;
            lastSeen = X;
            timer = 1.5;
        }
    }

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
        FacingRight = target >= X;
        bool level = Math.Abs(view.PlayerDy) < (Stats.Ranged ? 100 : 40);
        if (Stats.Ranged && distance < 70 && unseen <= 0 && Move(X - (Math.Sign(target - X) * 100), Stats.Speed, delta))
        {
            return Pose(1, Cycle(8, 6));
        }

        if (unseen <= 0 && level && distance <= Stats.Range)
        {
            if (cooldown <= 0)
            {
                State = EnemyState.WindUp;
                length = Stats.WindUp;
                timer = length;
            }

            return Pose(0, Cycle(5, 6));
        }

        bool moved = distance > 8 && Move(target, Stats.Speed, delta);
        return moved ? Pose(1, Cycle(8, 6)) : Pose(0, Cycle(5, 6));
    }

    private EnemyStep WindUp(double delta)
    {
        timer -= delta;
        if (timer > 0)
        {
            return Pose(2, Math.Min((int)((1 - (timer / length)) * 3), 2));
        }

        State = EnemyState.Recover;
        length = Stats.Recover;
        timer = length;
        cooldown = Stats.Recover + (Stats.Ranged ? 0.8 : 0.3);
        return Pose(2, 3) with { Strikes = !Stats.Ranged, Shoots = Stats.Ranged };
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
        return moved ? Pose(1, Cycle(6, 6)) : Pose(0, Cycle(5, 6));
    }

    private EnemyStep Walk(double delta)
    {
        Awareness = Math.Max(Awareness, 0);
        if (rest > 0)
        {
            rest -= delta;
            return Pose(0, Cycle(5, 6));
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

            return Pose(0, Cycle(5, 6));
        }

        FacingRight = target > X;
        Move(target, Stats.Speed * 0.5f, delta);
        return Pose(1, Cycle(5, 6));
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

        return was == EnemyState.Frozen ? Pose(0, 0) : Pose(3, was == EnemyState.Hurt ? 0 : 1);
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
        X = Math.Clamp(Mathf.MoveToward(X, target, speed * (float)delta), minimum, maximum);
        return Math.Abs(X - before) > 0.001f;
    }

    private int Cycle(double framesPerSecond, int frames) => (int)(clock * framesPerSecond) % frames;

    private EnemyStep Pose(int row, int column) => new(X, FacingRight, row, column);
}
