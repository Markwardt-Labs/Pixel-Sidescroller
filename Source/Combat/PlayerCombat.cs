namespace Markwardt.PixelSidescroller;

/// <summary>The player's move set: turns button presses into actions, and decides what a blow against the player does.</summary>
internal interface IPlayerCombat
{
    /// <summary>Gets whether an action is under way that must finish before another can start.</summary>
    bool Busy { get; }

    /// <summary>Gets whether the player is keeping low.</summary>
    bool Crouching { get; }

    /// <summary>Gets whether the player is sprinting.</summary>
    bool Sprinting { get; }

    /// <summary>Gets whether the player has been defeated.</summary>
    bool Defeated { get; }

    /// <summary>Gets whether the player is blinking after a hit and cannot be hit again yet.</summary>
    bool Shielded { get; }

    /// <summary>Gets whether the player is slipping past blows in the middle of a dodge.</summary>
    bool Evading { get; }

    /// <summary>Gets whether a perfect dodge has left the next attack stronger.</summary>
    bool Riposting { get; }

    /// <summary>Gets the degrees above level the bow is aimed at.</summary>
    float Aim { get; }

    /// <summary>Gets how far the bow is drawn, from 0 to 1.</summary>
    float Charge { get; }

    /// <summary>Gets the seconds left before a skill can be used again.</summary>
    /// <param name="skill">The skill.</param>
    /// <returns>The wait, or 0 when ready.</returns>
    double Remaining(Cooldown skill);

    /// <summary>Advances one physics step.</summary>
    /// <param name="command">What the player is asking for.</param>
    /// <param name="situation">What the player is doing and where.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    /// <returns>The pose, movement limits and effects of this step.</returns>
    CombatStep Step(PlayerCommand command, CombatSituation situation, double delta);

    /// <summary>Takes a blow.</summary>
    /// <param name="hit">The blow.</param>
    /// <param name="facing">Whether the player is facing where it comes from.</param>
    /// <returns>What became of it.</returns>
    HitOutcome Receive(Hit hit, bool facing);

    /// <summary>
    /// Takes note of something that would have hit passing through a dodge, which is a perfect one: its stamina comes
    /// back, and the next attack made soon after is stronger.
    /// </summary>
    /// <returns>Whether this is the first thing the dodge under way has slipped.</returns>
    bool Slip();

    /// <summary>Drops whatever is under way and gets up.</summary>
    void Reset();
}

/// <inheritdoc cref="IPlayerCombat" />
[Transient]
internal sealed class PlayerCombat(IVitals vitals) : IPlayerCombat
{
    private readonly Dictionary<Cooldown, double> cooldowns = new();
    private readonly List<CombatEvent> events = [];
    private readonly double parryWindow = 0.2;
    private readonly double chainWindow = 0.35;
    private readonly float sprintCost = 18;
    private readonly float saddleReach = 16;
    private readonly double roguePace = 0.7;
    private readonly float dodgeCost = 20;
    private readonly double dodgeSeconds = 0.34;
    private readonly double evadeSeconds = 0.26;
    private readonly double dodgeWait = 0.6;
    private readonly double riposteFor = 2;
    private readonly float riposteBonus = 1.5f;

    private PoseKind action;
    private PoseKind reaction;
    private CombatEvent? pending;
    private double elapsed;
    private double duration;
    private double impact;
    private double takeover;
    private double reactionLeft;
    private double shieldLeft;
    private double chainLeft;
    private double guarding;
    private double drawing;
    private int variant;
    private int combo;
    private bool queued;
    private bool backward;
    private bool slipped;
    private double riposte;

    /// <inheritdoc />
    public bool Busy => action != PoseKind.None || reaction != PoseKind.None;

    /// <inheritdoc />
    public bool Crouching { get; private set; }

    /// <inheritdoc />
    public bool Sprinting { get; private set; }

    /// <inheritdoc />
    public bool Defeated => reaction == PoseKind.Down;

    /// <inheritdoc />
    public bool Shielded => shieldLeft > 0;

    /// <inheritdoc />
    public bool Evading => action == PoseKind.Dodge && elapsed < evadeSeconds;

    /// <inheritdoc />
    public bool Riposting => riposte > 0;

    /// <inheritdoc />
    public float Aim { get; private set; }

    /// <inheritdoc />
    public float Charge => action == PoseKind.Draw ? (float)Math.Min(drawing / 0.8, 1) : 0;

    /// <inheritdoc />
    public double Remaining(Cooldown skill) => cooldowns.GetValueOrDefault(skill);

    /// <inheritdoc />
    public CombatStep Step(PlayerCommand command, CombatSituation situation, double delta)
    {
        events.Clear();
        Tick(delta);

        if (reaction != PoseKind.None)
        {
            return React(delta);
        }

        vitals.Recover(action == PoseKind.Guard ? delta * 0.25 : delta);
        // In the saddle there is no keeping low, and the galloping is done on the mount's wind.
        Crouching = command.Crouch && situation.OnFloor && !situation.Mounted && situation.Style == PlayStyle.Rogue && action is PoseKind.None or PoseKind.Cast;
        Sprinting = command.Sprint && command.Move != 0 && situation.OnFloor && !situation.Mounted && !Crouching && action == PoseKind.None && vitals.Stamina > 1;
        if (Sprinting)
        {
            vitals.DrainStamina(sprintCost * (float)delta);
        }

        if (!Dodge(command, situation))
        {
            if (action == PoseKind.None)
            {
                Start(command, situation);
            }
            else
            {
                Continue(command, situation, delta);
            }
        }

        return Describe(situation);
    }

    /// <inheritdoc />
    public HitOutcome Receive(Hit hit, bool facing)
    {
        if (Defeated || Shielded || Evading || action == PoseKind.Execute)
        {
            return HitOutcome.Ignored;
        }

        if (action == PoseKind.Guard && facing)
        {
            if (guarding <= parryWindow)
            {
                shieldLeft = 0.3;
                return HitOutcome.Parried;
            }

            float cost = hit.Damage * 1.5f;
            bool broken = vitals.Stamina < cost;
            vitals.DrainStamina(cost);
            vitals.Damage(hit.Damage * (broken ? 0.5f : 0.15f));
            if (vitals.Health <= 0)
            {
                return Fall();
            }

            React(broken ? PoseKind.Hurt : PoseKind.GuardImpact, broken ? 0.8 : 0.18);
            shieldLeft = 0.25;
            return broken ? HitOutcome.GuardBroken : HitOutcome.Blocked;
        }

        vitals.Damage(hit.Damage);
        if (vitals.Health <= 0)
        {
            return Fall();
        }

        Cancel();
        React(PoseKind.Hurt, 0.28);
        shieldLeft = 0.8;
        return HitOutcome.Hurt;
    }

    /// <inheritdoc />
    public bool Slip()
    {
        if (!Evading || slipped)
        {
            return false;
        }

        slipped = true;
        riposte = riposteFor;
        vitals.Refill(dodgeCost, 0);
        return true;
    }

    /// <inheritdoc />
    public void Reset()
    {
        Cancel();
        riposte = 0;
        cooldowns.Clear();
        reaction = PoseKind.None;
        reactionLeft = 0;
        shieldLeft = 0;
        Crouching = false;
        Sprinting = false;
        Aim = 0;
    }

    private HitOutcome Fall()
    {
        Cancel();
        reaction = PoseKind.Down;
        reactionLeft = 0;
        Crouching = false;
        Sprinting = false;
        return HitOutcome.Died;
    }

    private void React(PoseKind kind, double seconds)
    {
        reaction = kind;
        reactionLeft = seconds;
        duration = seconds;
    }

    private CombatStep React(double delta)
    {
        if (reaction == PoseKind.Down)
        {
            reactionLeft += delta;
            return new CombatStep(new PlayerPose(PoseKind.Down, (float)Math.Min(reactionLeft / 0.6, 1)), Still(), []);
        }

        reactionLeft -= delta;
        PoseKind kind = reaction;
        if (reactionLeft <= 0)
        {
            reaction = PoseKind.None;
        }

        return new CombatStep(new PlayerPose(kind), Still(), []);
    }

    private Movement Still() => new() { SpeedFactor = 0, CanJump = false, CanTurn = false };

    private void Cancel()
    {
        action = PoseKind.None;
        pending = null;
        combo = 0;
        chainLeft = 0;
        queued = false;
        drawing = 0;
    }

    private void Tick(double delta)
    {
        foreach (Cooldown skill in cooldowns.Keys.ToArray())
        {
            cooldowns[skill] = Math.Max(cooldowns[skill] - delta, 0);
        }

        shieldLeft = Math.Max(shieldLeft - delta, 0);
        chainLeft = Math.Max(chainLeft - delta, 0);
        riposte = Math.Max(riposte - delta, 0);
        if (chainLeft <= 0 && action == PoseKind.None)
        {
            combo = 0;
        }
    }

    private void Start(PlayerCommand command, CombatSituation situation)
    {
        if (command.UsePressed && situation.Quick != QuickKind.None && Ready(Cooldown.Item, 1, () => true))
        {
            Use(situation.Quick);
            return;
        }

        switch (situation.Style)
        {
            case PlayStyle.Warrior:
                StartWarrior(command, situation);
                break;
            case PlayStyle.Mage:
                StartMage(command);
                break;
            case PlayStyle.Ranger:
                StartRanger(command, situation);
                break;
            default:
                StartRogue(command, situation);
                break;
        }
    }

    // Quick enough to break off a guard, a drawn bow or the recovery from a swing, but nothing else.
    private bool Dodge(PlayerCommand command, CombatSituation situation)
    {
        bool free = action is PoseKind.None or PoseKind.Guard or PoseKind.Draw || (action == PoseKind.Strike && pending is null);
        if (!command.DodgePressed || !free || !situation.OnFloor || situation.Mounted || !Ready(Cooldown.Dodge, dodgeWait, () => vitals.SpendStamina(dodgeCost)))
        {
            return false;
        }

        Cancel();
        Begin(PoseKind.Dodge, dodgeSeconds, 1, new CombatEvent(CombatEventKind.Dodge));
        pending = null;
        events.Add(new CombatEvent(CombatEventKind.Dodge));
        backward = command.Move == 0;
        slipped = false;
        Sprinting = false;
        Crouching = false;
        return true;
    }

    private void Use(QuickKind kind)
    {
        CombatEvent used = new(CombatEventKind.UseItem);
        if (kind == QuickKind.Throw)
        {
            Cast(0.35, 2, used);
        }
        else
        {
            Begin(PoseKind.Drink, 0.5, 0.6, used);
        }
    }

    private void StartWarrior(PlayerCommand command, CombatSituation situation)
    {
        WeaponProfile weapon = Profile(situation.Weapon);

        // A rider swings out past the mount's head.
        weapon = weapon with { Reach = weapon.Reach + (situation.Mounted ? saddleReach : 0) };
        if (command.SpecialPressed && situation.OnFloor && vitals.SpendStamina(30))
        {
            Begin(PoseKind.Heavy, 0.75 * weapon.Time, 0.6, new CombatEvent(CombatEventKind.Strike, 34 * weapon.Damage, weapon.Reach + 8, Hit: HitKind.Heavy));
        }
        else if (command.AttackPressed && Sprinting)
        {
            Sprinting = false;
            Begin(PoseKind.DashStrike, 0.45 * weapon.Time, 0.4, new CombatEvent(CombatEventKind.Strike, 20 * weapon.Damage, weapon.Reach + 12, Hit: HitKind.Finisher));
        }
        else if (command.AttackPressed && !situation.OnFloor && !situation.Mounted)
        {
            Begin(PoseKind.AirStrike, 0.36 * weapon.Time, 0.35, new CombatEvent(CombatEventKind.Strike, 14 * weapon.Damage, weapon.Reach));
        }
        else if (command.AttackPressed)
        {
            Swing(weapon);
        }
        else if (command.SecondaryHeld && situation.OnFloor)
        {
            action = PoseKind.Guard;
            Sprinting = false;
            guarding = 0;
        }
    }

    private void Swing(WeaponProfile weapon)
    {
        combo = chainLeft > 0 ? (combo % 3) + 1 : 1;
        bool last = combo == 3;
        float damage = (last ? 22 : combo == 2 ? 13 : 11) * weapon.Damage;
        Blow(combo - 1, weapon.Time, new CombatEvent(CombatEventKind.Strike, damage, weapon.Reach, Hit: last ? HitKind.Finisher : HitKind.Light));

        // The finisher has to be recovered from before the combo comes round again.
        if (last)
        {
            takeover = 1;
        }
    }

    private void Blow(int form, double pace, CombatEvent effect)
    {
        SwingBeats beats = SwingBeats.Combo[form];
        Begin(PoseKind.Strike, beats.Length * pace, beats.Impact, effect);
        takeover = beats.Settle;
        variant = form;
    }

    private void StartMage(PlayerCommand command)
    {
        if (command.AttackPressed && vitals.SpendMana(10))
        {
            Cast(0.34, 0, new CombatEvent(CombatEventKind.Firebolt, 18, Speed: 330, Hit: HitKind.Fire));
        }
        else if (command.SecondaryPressed && Ready(Cooldown.FrostNova, 5, () => vitals.SpendMana(30)))
        {
            Cast(0.5, 1, new CombatEvent(CombatEventKind.FrostNova, 12, 96, Hit: HitKind.Frost));
        }
        else if (command.SpecialPressed && Ready(Cooldown.Lightning, 3, () => vitals.SpendMana(26)))
        {
            Cast(0.5, 2, new CombatEvent(CombatEventKind.Lightning, 34, 240, Hit: HitKind.Lightning));
        }
        else if (command.ExtraPressed && Ready(Cooldown.Heal, 8, () => vitals.SpendMana(35)))
        {
            Cast(0.7, 3, new CombatEvent(CombatEventKind.Heal, 45));
        }
    }

    private void StartRanger(PlayerCommand command, CombatSituation situation)
    {
        if (command.SpecialPressed && situation.OnFloor && Ready(Cooldown.Volley, 7, () => vitals.SpendStamina(35)))
        {
            Begin(PoseKind.Loose, 0.6, 0.4, new CombatEvent(CombatEventKind.Volley, 11, 220, Hit: HitKind.Arrow));
            variant = 1;
        }
        else if (command.SecondaryPressed && vitals.SpendStamina(20))
        {
            Begin(PoseKind.Loose, 0.4, 0.2, new CombatEvent(CombatEventKind.Arrow, 10, Angle: Aim, Speed: 420, Hit: HitKind.Arrow));
            variant = 2;
        }
        else if (command.AttackPressed)
        {
            action = PoseKind.Draw;
            drawing = 0;
            Aim = 0;
        }
    }

    private void StartRogue(PlayerCommand command, CombatSituation situation)
    {
        if (command.SpecialPressed && situation.CanExecute && situation.OnFloor && !situation.Mounted)
        {
            Begin(PoseKind.Execute, 0.8, 0.55, new CombatEvent(CombatEventKind.Execute, Hit: HitKind.Execution));
        }
        else if (command.AttackPressed)
        {
            combo = chainLeft > 0 ? (combo % 2) + 1 : 1;
            CombatEvent stab = new(CombatEventKind.Strike, 9, 30 + (situation.Mounted ? saddleReach : 0));
            if (Crouching)
            {
                Begin(PoseKind.DashStrike, 0.26, 0.45, stab);
                variant = combo - 1;
            }
            else
            {
                Blow(combo - 1, roguePace, stab);
            }
        }
        else if (command.SecondaryPressed && vitals.SpendStamina(8))
        {
            Cast(0.35, 0, new CombatEvent(CombatEventKind.Stone, 1, Angle: 32, Speed: 290));
        }
        else if (command.ExtraPressed && Ready(Cooldown.Smoke, 10, () => vitals.SpendStamina(30)))
        {
            Cast(0.35, 1, new CombatEvent(CombatEventKind.Smoke));
        }
    }

    private bool Ready(Cooldown skill, double wait, Func<bool> pay)
    {
        if (Remaining(skill) > 0 || !pay())
        {
            return false;
        }

        cooldowns[skill] = wait;
        return true;
    }

    private void Cast(double seconds, int form, CombatEvent effect)
    {
        Begin(PoseKind.Cast, seconds, 0.5, effect);
        variant = form;
    }

    private void Begin(PoseKind kind, double seconds, double at, CombatEvent effect)
    {
        action = kind;
        duration = seconds;
        impact = at;
        takeover = 1;
        pending = effect;
        elapsed = 0;
        variant = 0;
        queued = false;
    }

    private void Continue(PlayerCommand command, CombatSituation situation, double delta)
    {
        if (action == PoseKind.Guard)
        {
            guarding += delta;
            if (!command.SecondaryHeld || !situation.OnFloor || situation.Style != PlayStyle.Warrior)
            {
                action = PoseKind.None;
            }

            return;
        }

        if (action == PoseKind.Draw)
        {
            DrawBow(command, delta);
            return;
        }

        elapsed += delta;
        queued |= command.AttackPressed && action == PoseKind.Strike;
        if (pending is CombatEvent effect && elapsed >= duration * impact)
        {
            pending = null;
            Emit(effect);
        }

        // A queued blow takes over from the recovery, so a combo flows from one follow-through into the next.
        if (elapsed < duration && !(queued && elapsed >= duration * takeover))
        {
            return;
        }

        bool again = queued;
        chainLeft = action == PoseKind.Strike ? chainWindow : 0;
        action = PoseKind.None;
        if (again)
        {
            Start(new PlayerCommand(command.Move, false, false, true), situation);
        }
    }

    private void DrawBow(PlayerCommand command, double delta)
    {
        drawing += delta;
        float turn = (command.AimUp ? 75 : 0) - (command.Crouch ? 75 : 0);
        Aim = Math.Clamp(Aim + (turn * (float)delta), -30, 70);
        if (command.AttackHeld)
        {
            return;
        }

        float charge = Charge;
        action = PoseKind.None;
        if (drawing < 0.15 || !vitals.SpendStamina(7))
        {
            return;
        }

        Begin(PoseKind.Loose, 0.22, 0, new CombatEvent(CombatEventKind.Arrow, 8 + (24 * charge), Angle: Aim, Speed: 240 + (300 * charge), Hit: HitKind.Arrow));
        Emit(pending!.Value);
        pending = null;
        variant = Aim > 25 ? 1 : 0;
    }

    private void Emit(CombatEvent effect)
    {
        if (effect.Kind == CombatEventKind.Heal)
        {
            vitals.Heal(effect.Damage);
        }

        if (riposte > 0 && effect.Kind is CombatEventKind.Strike or CombatEventKind.Arrow or CombatEventKind.Volley or CombatEventKind.Firebolt or CombatEventKind.FrostNova or CombatEventKind.Lightning)
        {
            effect = effect with { Damage = effect.Damage * riposteBonus };
            riposte = 0;
        }

        // A fan shot is three arrows at once.
        if (effect.Kind == CombatEventKind.Arrow && variant == 2)
        {
            events.Add(effect with { Angle = effect.Angle - 8 });
            events.Add(effect with { Angle = effect.Angle + 8 });
        }

        events.Add(effect);
    }

    private CombatStep Describe(CombatSituation situation)
    {
        float progress = duration > 0 ? (float)Math.Min(elapsed / duration, 1) : 0;
        IReadOnlyList<CombatEvent> now = [.. events];
        PlayerPose pose = action switch
        {
            PoseKind.None => new PlayerPose(Crouching ? PoseKind.Crouch : PoseKind.None),
            PoseKind.Guard => new PlayerPose(PoseKind.Guard, (float)Math.Min(guarding / 0.1, 1)),
            PoseKind.Draw => new PlayerPose(PoseKind.Draw, Charge, Aim > 25 ? 1 : 0),
            PoseKind.Dodge => new PlayerPose(PoseKind.Dodge, progress, backward ? 1 : 0),
            _ => new PlayerPose(action, progress, variant),
        };
        Movement movement = action switch
        {
            PoseKind.None => new Movement { SpeedFactor = Crouching ? 0.45f : Sprinting ? 1.55f : 1, CanJump = !Crouching, Sprinting = Sprinting },
            PoseKind.Guard => new Movement { SpeedFactor = 0.3f, CanJump = false, CanTurn = false },
            PoseKind.Draw => new Movement { SpeedFactor = 0.3f, CanJump = false },
            PoseKind.Drink => new Movement { SpeedFactor = 0.35f, CanJump = false },
            PoseKind.DashStrike => new Movement { Push = progress < 0.6f ? (Crouching ? 110 : 230) : 0, Rooted = true, CanJump = false, CanTurn = false },
            PoseKind.AirStrike => new Movement { CanJump = false, CanTurn = false },

            // A dodge turns to the way being steered as it starts; with no steering it hops back, still facing ahead.
            PoseKind.Dodge => new Movement { Push = backward ? -210 : 270, CanJump = false, CanTurn = !backward && elapsed == 0 },
            PoseKind.Strike => new Movement { Push = situation.OnFloor && SwingBeats.Combo[variant].Beat(progress) == 1 ? 40 : 0, Rooted = true, CanJump = false, CanTurn = false },
            _ => new Movement { Rooted = true, CanJump = false, CanTurn = false },
        };
        // The mount does the moving, so a rider's action only limits turning, and a block slows them.
        if (situation.Mounted)
        {
            movement = new Movement { SpeedFactor = action == PoseKind.Guard ? 0.6f : 1, CanTurn = action is PoseKind.None or PoseKind.Draw or PoseKind.Cast or PoseKind.Drink };
        }

        return new CombatStep(pose, movement, now);
    }

    private WeaponProfile Profile(Weapon weapon)
        => weapon switch
        {
            Weapon.Sword => new WeaponProfile(1, 1, 40),
            Weapon.Axe => new WeaponProfile(1.3f, 1.2f, 36),
            Weapon.Spear => new WeaponProfile(0.95f, 1.05f, 54),
            Weapon.Hammer => new WeaponProfile(1.55f, 1.4f, 38),
            Weapon.Staff => new WeaponProfile(0.85f, 1, 46),
            Weapon.Dagger => new WeaponProfile(0.7f, 0.75f, 28),
            _ => new WeaponProfile(0.5f, 0.7f, 22),
        };
}
