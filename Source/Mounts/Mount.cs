namespace Markwardt.PixelSidescroller;

/// <summary>The player's mount: which animal, whether it is being ridden, and its health, wind and attack.</summary>
internal interface IMount
{
    /// <summary>Gets the chosen animal.</summary>
    MountKind Kind { get; }

    /// <summary>Gets what the chosen animal is capable of.</summary>
    MountStats Stats { get; }

    /// <summary>Gets whether it is being ridden.</summary>
    bool Mounted { get; }

    /// <summary>Gets whether it has left the paddock.</summary>
    bool Out { get; }

    /// <summary>Gets the health left.</summary>
    float Health { get; }

    /// <summary>Gets the wind left for galloping and attacking, from 0 to 100.</summary>
    float Wind { get; }

    /// <summary>Gets the seconds until a mount that has bolted comes back, or 0.</summary>
    double Away { get; }

    /// <summary>Gets whether it is galloping.</summary>
    bool Galloping { get; }

    /// <summary>Gets how far through its attack it is, from 0 to 1, or null when not attacking.</summary>
    float? AttackProgress { get; }

    /// <summary>Takes a fresh animal from the paddock, dismounted.</summary>
    /// <param name="kind">Which one.</param>
    void Choose(MountKind kind);

    /// <summary>Gets into the saddle.</summary>
    /// <returns>Whether it could; a mount that has bolted cannot be ridden until it comes back.</returns>
    bool Ride();

    /// <summary>Gets out of the saddle.</summary>
    void Dismount();

    /// <summary>Advances one physics step while ridden.</summary>
    /// <param name="command">What the player is asking for.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    /// <param name="traits">The rider's traits that count.</param>
    /// <returns>How the player moves and what happens.</returns>
    MountStep Step(PlayerCommand command, double delta, TraitSet traits = default);

    /// <summary>Recovers while not ridden.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    void Tick(double delta);

    /// <summary>Wounds the mount.</summary>
    /// <param name="damage">How much.</param>
    /// <param name="traits">The rider's traits that count.</param>
    /// <returns>Whether it bolted, throwing its rider.</returns>
    bool Take(float damage, TraitSet traits = default);

    /// <summary>Restores health and wind, and brings back a mount that bolted.</summary>
    void Rest();
}

/// <inheritdoc cref="IMount" />
internal sealed class Mount : IMount
{
    private readonly double boltedFor = 20;
    private readonly double loyalBoltedFor = 8;
    private readonly float longWind = 0.65f;
    private readonly float warBeast = 1.5f;
    private readonly float attackCost = 15;
    private readonly double attackWait = 0.5;
    private double elapsed;
    private double waiting;
    private double sinceSpent = 10;
    private bool attacking;
    private bool struck;

    /// <inheritdoc />
    public MountKind Kind { get; private set; }

    /// <inheritdoc />
    public MountStats Stats => Of(Kind);

    /// <inheritdoc />
    public bool Mounted { get; private set; }

    /// <inheritdoc />
    public bool Out { get; private set; }

    /// <inheritdoc />
    public float Health { get; private set; } = 90;

    /// <inheritdoc />
    public float Wind { get; private set; } = 100;

    /// <inheritdoc />
    public double Away { get; private set; }

    /// <inheritdoc />
    public bool Galloping { get; private set; }

    /// <inheritdoc />
    public float? AttackProgress => attacking ? (float)Math.Min(elapsed / Stats.AttackTime, 1) : null;

    /// <inheritdoc />
    public void Choose(MountKind kind)
    {
        Dismount();
        Kind = kind;
        Out = false;
        Rest();
    }

    /// <inheritdoc />
    public bool Ride()
    {
        if (Away > 0)
        {
            return false;
        }

        Mounted = true;
        Out = true;
        return true;
    }

    /// <inheritdoc />
    public void Dismount()
    {
        Mounted = false;
        Galloping = false;
        attacking = false;
    }

    /// <inheritdoc />
    public MountStep Step(PlayerCommand command, double delta, TraitSet traits = default)
    {
        MountStats stats = Stats;
        float effort = traits.Has(Trait.LongWind) ? longWind : 1;
        List<CombatEvent> events = [];
        waiting = Math.Max(waiting - delta, 0);
        if (attacking)
        {
            elapsed += delta;
            if (!struck && elapsed >= stats.AttackTime * 0.55)
            {
                struck = true;
                events.Add(new CombatEvent(CombatEventKind.MountStrike, stats.AttackDamage * (traits.Has(Trait.WarBeast) ? warBeast : 1), stats.AttackReach, Hit: stats.AttackHit));
            }

            if (elapsed >= stats.AttackTime)
            {
                attacking = false;
                waiting = attackWait;
            }
        }
        else if (command.MountAttackPressed && waiting <= 0 && Wind >= attackCost * effort)
        {
            attacking = true;
            struck = false;
            elapsed = 0;
            Spend(attackCost * effort);
        }

        Galloping = command.Sprint && command.Move != 0 && !attacking && Wind > 1;
        if (Galloping)
        {
            Spend(20 * effort * (float)delta);
        }
        else
        {
            Breathe(delta);
        }

        Movement movement = new()
        {
            SpeedFactor = Galloping ? stats.Gallop : stats.Speed,
            JumpFactor = stats.Jump,
            AccelerationFactor = 0.5f,
            CanTurn = !attacking,
            Push = attacking && elapsed < stats.AttackTime * 0.65 ? stats.AttackPush : 0,
        };
        return new MountStep(movement, events);
    }

    /// <inheritdoc />
    public void Tick(double delta)
    {
        if (Away > 0)
        {
            Away = Math.Max(Away - delta, 0);
            if (Away <= 0)
            {
                Health = Stats.Health;
            }

            return;
        }

        Health = Math.Min(Health + (4 * (float)delta), Stats.Health);
        Breathe(delta);
    }

    /// <inheritdoc />
    public bool Take(float damage, TraitSet traits = default)
    {
        Health = Math.Max(Health - damage, 0);
        if (Health > 0)
        {
            return false;
        }

        Dismount();
        Away = traits.Has(Trait.LoyalBeast) ? loyalBoltedFor : boltedFor;
        Out = true;
        return true;
    }

    /// <inheritdoc />
    public void Rest()
    {
        Health = Stats.Health;
        Wind = 100;
        Away = 0;
        waiting = 0;
        sinceSpent = 10;
    }

    private MountStats Of(MountKind kind)
        => kind switch
        {
            MountKind.Horse => new MountStats(90, 1.5f, 2.1f, 1.1f, 16, HitKind.Finisher, 22, 50, 0.6, 0, HitKind.Finisher, false),
            MountKind.Wolf => new MountStats(70, 1.4f, 1.9f, 1.22f, 10, HitKind.Light, 28, 40, 0.5, 260, HitKind.Finisher, false),
            _ => new MountStats(160, 1.15f, 1.75f, 0.95f, 28, HitKind.Heavy, 30, 46, 0.65, 170, HitKind.Heavy, true),
        };

    private void Spend(float amount)
    {
        Wind = Math.Max(Wind - amount, 0);
        sinceSpent = 0;
    }

    private void Breathe(double delta)
    {
        sinceSpent += delta;
        if (sinceSpent >= 0.6)
        {
            Wind = Math.Min(Wind + (18 * (float)delta), 100);
        }
    }
}
