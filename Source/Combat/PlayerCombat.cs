namespace Markwardt.PixelSidescroller;

/// <summary>The player's move set: turns button presses into actions, and decides what a blow against the player does.</summary>
internal interface IPlayerCombat
{
    /// <summary>Gets whether an action is under way that must finish before another can start.</summary>
    bool Busy { get; }

    /// <summary>Gets whether the weapon is put away rather than in hand.</summary>
    bool Sheathed { get; }

    /// <summary>Gets whether the weapon is on its way out or away.</summary>
    bool Switching { get; }

    /// <summary>
    /// Gets whether the weapon is away, or will be once what has been asked of it is done, whatever the pictures show
    /// at this instant.
    /// </summary>
    bool WillBeSheathed { get; }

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

    /// <summary>Gets the degrees above level, toward the way faced, that the bow is aimed at; past 90 is behind.</summary>
    float Aim { get; }

    /// <summary>Gets how far the bow is drawn, from 0 to 1.</summary>
    float Charge { get; }

    /// <summary>Gets whether enough resolve has been gathered for an art.</summary>
    bool Roused { get; }

    /// <summary>Gathers resolve from something done in a fight.</summary>
    /// <param name="amount">How much.</param>
    void Rouse(float amount);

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

    /// <summary>Puts the weapon away, as soon as nothing else is under way. Nothing happens to empty hands.</summary>
    void Stow();

    /// <summary>Takes the weapon out, as soon as nothing else is under way.</summary>
    void Unstow();

    /// <summary>
    /// Changes one weapon for another: what is in hand is put away and the new one taken out. A weapon already away,
    /// or on its way there, stays away, and a move already begun is not broken off for it.
    /// </summary>
    void Exchange();

    /// <summary>Has the weapon away or in hand at once, as when a game is taken up.</summary>
    /// <param name="sheathed">Whether it is away.</param>
    void Restore(bool sheathed);

    /// <summary>Drops whatever is under way and gets up. The weapon stays where it is.</summary>
    void Reset();
}

/// <inheritdoc cref="IPlayerCombat" />
[Transient]
internal sealed class PlayerCombat(IVitals vitals) : IPlayerCombat
{
    private readonly Dictionary<Cooldown, double> cooldowns = new();
    private readonly List<CombatEvent> events = [];
    private readonly double parryWindow = 0.2;
    private readonly double keenParryWindow = 0.35;
    private readonly float shieldArmCost = 0.6f;
    private readonly float manaWardShare = 0.4f;
    private readonly float lastStandShare = 0.25f;
    private readonly double lastStandWait = 90;
    private readonly double drawSeconds = 0.8;
    private readonly double quickDrawSeconds = 0.5;
    private readonly double chainWindow = 0.35;
    private readonly float sprintCost = 18;
    private readonly float saddleReach = 16;
    private readonly float saddleDip = -3;
    private readonly double roguePace = 0.7;
    private readonly float dodgeCost = 20;
    private readonly double dodgeSeconds = 0.34;
    private readonly double evadeSeconds = 0.26;
    private readonly double dodgeWait = 0.6;
    private readonly double riposteFor = 2;
    private readonly float riposteBonus = 1.5f;
    private readonly double unsheatheSeconds = 0.27;
    private readonly double sheatheSeconds = 0.33;
    private readonly float tempestDamage = 20;
    private readonly float tempestReach = 14;
    private readonly float starDamage = 30;
    private readonly float hawkDamage = 80;
    private readonly float knifeDamage = 16;
    private readonly float parryResolve = 15;
    private readonly float slipResolve = 15;
    private readonly float hurtResolve = 5;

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

    // Whether what is being loosed was aimed, as a volley into the sky is not.
    private bool loosed;
    private double drawing;
    private int variant;
    private int combo;
    private bool queued;
    private bool backward;
    private bool slipped;
    private double riposte;
    private PlayerCommand? waiting;
    private bool? wanted;
    private bool redraw;
    private TraitSet traits;
    private Shield shield;
    private CombatEvent? more;
    private int repeats;
    private double spacing;

    /// <inheritdoc />
    public bool Busy => action != PoseKind.None || reaction != PoseKind.None;

    /// <inheritdoc />
    public bool Sheathed { get; private set; }

    /// <inheritdoc />
    public bool Switching => action is PoseKind.Sheathe or PoseKind.Unsheathe;

    /// <inheritdoc />
    public bool WillBeSheathed => wanted ?? (!redraw && (action == PoseKind.Sheathe || (action != PoseKind.Unsheathe && Sheathed)));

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
    public float Charge => action == PoseKind.Draw ? (float)Math.Min(drawing / (traits.Has(Trait.QuickDraw) ? quickDrawSeconds : drawSeconds), 1) : 0;

    /// <inheritdoc />
    public bool Roused => vitals.Resolve >= vitals.Mettle;

    // Nothing breaks off an art once it has begun.
    private bool Unstoppable => action != PoseKind.None && more is not null;

    /// <inheritdoc />
    public void Rouse(float amount) => vitals.Rouse(amount);

    /// <inheritdoc />
    public double Remaining(Cooldown skill) => cooldowns.GetValueOrDefault(skill);

    /// <inheritdoc />
    public CombatStep Step(PlayerCommand command, CombatSituation situation, double delta)
    {
        events.Clear();
        traits = situation.Traits;
        shield = situation.Shield;
        Tick(delta);

        if (reaction != PoseKind.None)
        {
            return React(delta);
        }

        vitals.Recover(action == PoseKind.Guard ? delta * 0.25 : delta);
        // In the saddle there is no keeping low, and the galloping is done on the mount's wind.
        Crouching = command.Crouch && situation.OnFloor && !situation.Mounted && situation.Style == PlayStyle.Rogue && action is PoseKind.None or PoseKind.Cast or PoseKind.Sheathe or PoseKind.Unsheathe;
        Sprinting = command.Sprint && command.Move != 0 && situation.OnFloor && !situation.Mounted && !Crouching && action == PoseKind.None && vitals.Stamina > 1;
        if (Sprinting)
        {
            vitals.DrainStamina(sprintCost * (float)delta);
        }

        if (!Dodge(command, situation))
        {
            if (wanted is bool away && (action == PoseKind.None || Switching))
            {
                wanted = null;
                if (Armed(situation))
                {
                    Obey(away);
                }
            }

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
        if (Defeated || Shielded || Evading || action == PoseKind.Execute || Unstoppable)
        {
            return HitOutcome.Ignored;
        }

        // A shield counts only while it is in hand: put away, it rides on the back.
        ShieldProfile carried = Cover(Sheathed ? Shield.None : shield);
        if (action == PoseKind.Guard && facing)
        {
            if (guarding <= (traits.Has(Trait.KeenGuard) ? keenParryWindow : parryWindow) + carried.Parry)
            {
                shieldLeft = 0.3;
                riposte = traits.Has(Trait.KeenGuard) ? riposteFor : riposte;
                vitals.Rouse(parryResolve);
                return HitOutcome.Parried;
            }

            float cost = hit.Damage * 1.5f * carried.Cost * (traits.Has(Trait.ShieldArm) ? shieldArmCost : 1);
            bool broken = vitals.Stamina < cost;
            vitals.DrainStamina(cost);
            vitals.Damage(hit.Damage * (broken ? 0.5f : carried.Through));
            if (vitals.Health <= 0)
            {
                return Defeat();
            }

            React(broken ? PoseKind.Hurt : PoseKind.GuardImpact, broken ? 0.8 : 0.18);
            shieldLeft = 0.25;
            return broken ? HitOutcome.GuardBroken : HitOutcome.Blocked;
        }

        float harm = hit.Damage * (facing ? carried.Front : 1);
        if (traits.Has(Trait.ManaWard))
        {
            float soaked = Math.Min(harm * manaWardShare, vitals.Mana);
            vitals.SpendMana(soaked);
            harm -= soaked;
        }

        vitals.Damage(harm);
        if (vitals.Health <= 0)
        {
            return Defeat();
        }

        vitals.Rouse(hurtResolve);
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
        vitals.Rouse(slipResolve);
        vitals.Refill(dodgeCost, 0);
        return true;
    }

    /// <inheritdoc />
    public void Stow() => wanted = true;

    /// <inheritdoc />
    public void Unstow() => wanted = false;

    /// <inheritdoc />
    public void Exchange()
    {
        if (action == PoseKind.Unsheathe)
        {
            Reverse(null);
            redraw = true;
        }
        else if (!Busy && !Sheathed)
        {
            Switch(true);
            redraw = true;
        }
    }

    /// <inheritdoc />
    public void Restore(bool sheathed)
    {
        Cancel();
        wanted = null;
        Sheathed = sheathed;
    }

    /// <inheritdoc />
    public void Reset()
    {
        Cancel();
        wanted = null;
        riposte = 0;
        cooldowns.Clear();
        reaction = PoseKind.None;
        reactionLeft = 0;
        shieldLeft = 0;
        Crouching = false;
        Sprinting = false;
        Aim = 0;
    }

    // Health has run out: a last stand gets back up, once in a while.
    private HitOutcome Defeat()
    {
        if (!traits.Has(Trait.LastStand) || !Ready(Cooldown.LastStand, lastStandWait, () => true))
        {
            return Fall();
        }

        vitals.Heal(vitals.Max * lastStandShare);
        Cancel();
        React(PoseKind.Hurt, 0.28);
        shieldLeft = 1.5;
        return HitOutcome.Rallied;
    }

    private HitOutcome Fall()
    {
        Cancel();
        vitals.Calm();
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
        waiting = null;
        redraw = false;
        more = null;
        repeats = 0;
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

        if (command.SheathePressed && Armed(situation))
        {
            wanted = null;
            Switch(!Sheathed);
            return;
        }

        // A weapon that is away is taken out first, and the move that wanted it follows.
        if (Sheathed && Wields(command, situation))
        {
            wanted = null;
            Switch(false);
            waiting = command;
            return;
        }

        if (Art(command, situation))
        {
            return;
        }

        switch (situation.Style)
        {
            case PlayStyle.Warrior:
                StartWarrior(command, situation);
                break;
            case PlayStyle.Mage:
                StartMage(command, situation);
                break;
            case PlayStyle.Ranger:
                StartRanger(command, situation);
                break;
            default:
                StartRogue(command, situation);
                break;
        }
    }

    // Whether what is asked for needs the weapon. Potions and anything thrown by hand do not.
    private bool Wields(PlayerCommand command, CombatSituation situation)
        => Armed(situation) && ((command.ArtPressed && Ripe(situation)) || situation.Style switch
        {
            PlayStyle.Warrior => command.AttackPressed || ((command.SpecialPressed || command.SecondaryHeld) && situation.OnFloor),
            PlayStyle.Mage => command.AttackPressed || command.SecondaryPressed || command.SpecialPressed || command.ExtraPressed,
            PlayStyle.Ranger => command.AttackPressed || command.SecondaryPressed || command.SpecialPressed,
            _ => command.AttackPressed || (command.SpecialPressed && situation.CanExecute),
        });

    private bool Ripe(CombatSituation situation) => situation.OnFloor && !situation.Mounted && vitals.Resolve >= vitals.Mettle;

    // Each style's one great move, paid for with all the resolve gathered. Asked for too early, the buttons that asked
    // do whatever else they do.
    private bool Art(PlayerCommand command, CombatSituation situation)
    {
        if (!command.ArtPressed || !Ripe(situation) || !vitals.Unleash())
        {
            return false;
        }

        Sprinting = false;
        Crouching = false;
        combo = 0;
        switch (situation.Style)
        {
            case PlayStyle.Warrior:
                WeaponProfile weapon = Profile(situation.Weapon);
                CombatEvent turn = new(CombatEventKind.Tempest, tempestDamage * weapon.Damage, weapon.Reach + tempestReach, Hit: HitKind.Light);
                Begin(PoseKind.Whirl, 0.9, 0.2, turn);

                // Two more turns follow, and the last throws back what it strikes.
                more = turn with { Hit = HitKind.Finisher };
                repeats = 2;
                spacing = 0.26;
                break;
            case PlayStyle.Mage:
                Begin(PoseKind.Cast, 0.9, 0.45, new CombatEvent(CombatEventKind.Starfall, starDamage, 120, Hit: HitKind.Fire));
                variant = 1;
                more = pending;
                break;
            case PlayStyle.Ranger:
                Begin(PoseKind.Hawk, 0.8, 0.55, new CombatEvent(CombatEventKind.Hawkshot, hawkDamage, Speed: 620, Hit: HitKind.Heavy));
                more = pending;
                break;
            default:
                Begin(PoseKind.Whirl, 0.6, 0.35, new CombatEvent(CombatEventKind.Knives, knifeDamage, Speed: 360, Hit: HitKind.Arrow));
                more = pending;
                break;
        }

        return true;
    }

    // Bare hands have nothing to put away or take out.
    private bool Armed(CombatSituation situation)
        => situation.Style != PlayStyle.Warrior || situation.Weapon != Weapon.None || situation.Shield != Shield.None;

    private void Obey(bool away)
    {
        if (!Switching)
        {
            if (away != Sheathed)
            {
                Switch(away);
            }

            return;
        }

        if (away != (action == PoseKind.Sheathe))
        {
            Reverse(null);
        }
        else if (away)
        {
            waiting = null;
            redraw = false;
        }
    }

    private void Switch(bool away)
        => Begin(away ? PoseKind.Sheathe : PoseKind.Unsheathe, away ? sheatheSeconds : unsheatheSeconds, 1);

    // Turned round part way, the hand goes back the way it came from where it had got to.
    private void Reverse(PlayerCommand? then)
    {
        double left = 1 - (elapsed / duration);
        Switch(action == PoseKind.Unsheathe);
        elapsed = duration * left;
        waiting = then;
    }

    // Quick enough to break off a guard, a drawn bow, a change of weapon or the recovery from a swing, but nothing else.
    private bool Dodge(PlayerCommand command, CombatSituation situation)
    {
        bool free = action is PoseKind.None or PoseKind.Guard or PoseKind.Draw or PoseKind.Sheathe or PoseKind.Unsheathe || (action == PoseKind.Strike && pending is null);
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
        bool sunder = traits.Has(Trait.Sunder);
        if (command.SpecialPressed && situation.OnFloor && vitals.SpendStamina(sunder ? 20 : 30))
        {
            Begin(PoseKind.Heavy, 0.75 * weapon.Time, 0.6, new CombatEvent(CombatEventKind.Strike, 34 * weapon.Damage * (sunder ? 1.25f : 1), weapon.Reach + 8, Hit: HitKind.Heavy));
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

    private void StartMage(PlayerCommand command, CombatSituation situation)
    {
        float thrift = (traits.Has(Trait.ClearMind) ? 0.75f : 1) * situation.SpellCost;
        bool winter = traits.Has(Trait.DeepWinter);
        if (command.AttackPressed && vitals.SpendMana(10 * thrift))
        {
            Cast(0.34, 0, new CombatEvent(CombatEventKind.Firebolt, 18, Speed: 330, Hit: HitKind.Fire));
        }
        else if (command.SecondaryPressed && Ready(Cooldown.FrostNova, winter ? 3.5 : 5, () => vitals.SpendMana(30 * thrift)))
        {
            Cast(0.5, 1, new CombatEvent(CombatEventKind.FrostNova, 12, winter ? 135 : 96, Hit: HitKind.Frost));
        }
        else if (command.SpecialPressed && Ready(Cooldown.Lightning, 3, () => vitals.SpendMana(26 * thrift)))
        {
            Cast(0.5, 2, new CombatEvent(CombatEventKind.Lightning, 34, 240, Hit: HitKind.Lightning));
        }
        else if (command.ExtraPressed && Ready(Cooldown.Heal, 8, () => vitals.SpendMana(35 * thrift)))
        {
            Cast(0.7, 3, new CombatEvent(CombatEventKind.Heal, 45));
        }
    }

    private void StartRanger(PlayerCommand command, CombatSituation situation)
    {
        float thrift = traits.Has(Trait.Fletcher) ? 0.5f : 1;
        if (command.SpecialPressed && situation.OnFloor && Ready(Cooldown.Volley, traits.Has(Trait.ArrowStorm) ? 5 : 7, () => vitals.SpendStamina(35 * thrift)))
        {
            Begin(PoseKind.Loose, 0.6, 0.4, new CombatEvent(CombatEventKind.Volley, 11, 220, Hit: HitKind.Arrow));
            variant = 1;
        }
        else if (command.SecondaryPressed && vitals.SpendStamina(20 * thrift))
        {
            Aim = Toward(command.AimAt) ?? Aim;
            Begin(PoseKind.Loose, 0.4, 0.2, new CombatEvent(CombatEventKind.Arrow, 10, Angle: Aim, Speed: 420, Hit: HitKind.Arrow));
            variant = 2;
            loosed = true;
        }
        else if (command.AttackPressed)
        {
            action = PoseKind.Draw;
            drawing = 0;
            Aim = Toward(command.AimAt) ?? (situation.Mounted ? saddleDip : 0);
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
        else if (command.ExtraPressed && Ready(Cooldown.Smoke, traits.Has(Trait.SmokeMaster) ? 6 : 10, () => vitals.SpendStamina(30)))
        {
            Cast(0.35, 1, new CombatEvent(CombatEventKind.Smoke));
        }
    }

    // Degrees above level, toward the way faced, of what the pointer is over.
    private float? Toward(Vector2? at) => at is Vector2 point && !point.IsZeroApprox() ? Mathf.RadToDeg(MathF.Atan2(point.Y, point.X)) : null;

    // The pictures of a bow raised high, for figures with no picture of the very angle.
    private bool Raised() => Aim > 25 && Aim < 155;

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

    private void Begin(PoseKind kind, double seconds, double at, CombatEvent? effect = null)
    {
        waiting = null;
        redraw = false;
        loosed = false;
        action = kind;
        duration = seconds;
        impact = at;
        takeover = 1;
        pending = effect;
        elapsed = 0;
        variant = 0;
        queued = false;
        more = null;
        repeats = 0;
    }

    private void Continue(PlayerCommand command, CombatSituation situation, double delta)
    {
        if (action == PoseKind.Guard)
        {
            if (Art(command, situation))
            {
                return;
            }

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

        if (Switching)
        {
            Carry(command, situation, delta);
            return;
        }

        elapsed += delta;
        queued |= command.AttackPressed && action == PoseKind.Strike;
        if (pending is CombatEvent effect && elapsed >= duration * impact)
        {
            pending = null;
            Emit(effect);
            if (repeats > 0)
            {
                repeats--;
                pending = repeats == 0 && more is CombatEvent last ? last : effect;
                impact += spacing / duration;
            }
        }

        // A queued blow takes over from the recovery, so a combo flows from one follow-through into the next.
        if (elapsed < duration && !(queued && elapsed >= duration * takeover))
        {
            return;
        }

        bool again = queued;
        more = null;
        chainLeft = action == PoseKind.Strike ? chainWindow : 0;
        action = PoseKind.None;
        if (again)
        {
            Start(new PlayerCommand(command.Move, false, false, true), situation);
        }
    }

    // The weapon changes places part way: it leaves the back or hip a third into taking it out, and reaches it two
    // thirds into putting it away, which is where the pictures show it there.
    private void Carry(PlayerCommand command, CombatSituation situation, double delta)
    {
        if (command.SheathePressed)
        {
            Reverse(null);
        }
        else if (Wields(command, situation))
        {
            // One weapon being changed for another is seen through before the move is made.
            if (action == PoseKind.Sheathe && !redraw)
            {
                Reverse(command);
            }
            else
            {
                waiting = command.Remembering(waiting ?? default);
            }
        }

        elapsed += delta;
        double progress = elapsed / duration;
        if (action == PoseKind.Unsheathe && progress >= 1.0 / 3)
        {
            Sheathed = false;
        }
        else if (action == PoseKind.Sheathe && progress >= 2.0 / 3)
        {
            Sheathed = true;
        }

        if (elapsed < duration)
        {
            return;
        }

        PlayerCommand? next = waiting;
        bool again = action == PoseKind.Sheathe && redraw;
        action = PoseKind.None;
        waiting = null;
        redraw = false;
        if (again)
        {
            Switch(false);
            waiting = next;
        }
        else if (next is PlayerCommand pressed)
        {
            // What was pressed is acted on with what is held now, so a guard let go in the meantime is not raised.
            PlayerCommand now = command.Remembering(pressed);
            Sprinting = now.Sprint && now.Move != 0 && situation.OnFloor && !situation.Mounted && !Crouching && vitals.Stamina > 1;
            Start(now with { SheathePressed = false }, situation);
        }
    }

    private void DrawBow(PlayerCommand command, double delta)
    {
        drawing += delta;
        float turn = (command.AimUp ? 75 : 0) - (command.Crouch ? 75 : 0);

        // The pointer is followed exactly; without one the keys or stick swing the bow. With neither the aim stays put, as
        // when a screen opening lets go of the string.
        Aim = Toward(command.AimAt) ?? (turn == 0 ? Aim : Math.Clamp(Aim + (turn * (float)delta), -30, 70));
        if (command.AttackHeld)
        {
            return;
        }

        float charge = Charge;
        action = PoseKind.None;
        if (drawing < 0.15 || !vitals.SpendStamina(traits.Has(Trait.Fletcher) ? 3.5f : 7))
        {
            return;
        }

        Begin(PoseKind.Loose, 0.22, 0, new CombatEvent(CombatEventKind.Arrow, 8 + (24 * charge), Angle: Aim, Speed: 240 + (300 * charge), Hit: HitKind.Arrow));
        Emit(pending!.Value);
        pending = null;
        variant = Raised() ? 1 : 0;
        loosed = true;
    }

    private void Emit(CombatEvent effect)
    {
        if (effect.Kind == CombatEventKind.Heal)
        {
            vitals.Heal(effect.Damage);
        }

        if (riposte > 0 && effect.Kind is CombatEventKind.Strike or CombatEventKind.Arrow or CombatEventKind.Volley or CombatEventKind.Firebolt or CombatEventKind.FrostNova or CombatEventKind.Lightning or CombatEventKind.Tempest or CombatEventKind.Starfall or CombatEventKind.Hawkshot or CombatEventKind.Knives)
        {
            effect = effect with { Damage = effect.Damage * riposteBonus };
            riposte = 0;
        }

        // A fan shot is three arrows at once, or five.
        if (effect.Kind == CombatEventKind.Arrow && variant == 2)
        {
            events.Add(effect with { Angle = effect.Angle - 8 });
            events.Add(effect with { Angle = effect.Angle + 8 });
            if (traits.Has(Trait.WideFan))
            {
                events.Add(effect with { Angle = effect.Angle - 16 });
                events.Add(effect with { Angle = effect.Angle + 16 });
            }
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
            PoseKind.Draw => new PlayerPose(PoseKind.Draw, Charge, Raised() ? 1 : 0) { Aim = Aim },
            PoseKind.Loose when loosed => new PlayerPose(PoseKind.Loose, progress, variant) { Aim = Aim },
            PoseKind.Dodge => new PlayerPose(PoseKind.Dodge, progress, backward ? 1 : 0),
            PoseKind.Sheathe or PoseKind.Unsheathe => new PlayerPose(action, progress, Crouching ? 1 : 0),
            _ => new PlayerPose(action, progress, variant),
        };
        Movement movement = action switch
        {
            PoseKind.None => new Movement { SpeedFactor = Crouching ? CrouchPace() : Sprinting ? 1.55f : 1, CanJump = !Crouching, Sprinting = Sprinting },

            // A weapon is changed on the move, though not at a sprint.
            PoseKind.Sheathe or PoseKind.Unsheathe => new Movement { SpeedFactor = Crouching ? CrouchPace() : 1, CanJump = !Crouching },
            PoseKind.Guard => new Movement { SpeedFactor = 0.3f, CanJump = false, CanTurn = false },
            PoseKind.Whirl => new Movement { SpeedFactor = 0.5f, CanJump = false, CanTurn = false },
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
            movement = new Movement { SpeedFactor = action == PoseKind.Guard ? 0.6f : 1, CanTurn = action is PoseKind.None or PoseKind.Draw or PoseKind.Cast or PoseKind.Drink or PoseKind.Sheathe or PoseKind.Unsheathe };
        }

        return new CombatStep(pose, movement, now);
    }

    private float CrouchPace() => traits.Has(Trait.LightFeet) ? 0.75f : 0.45f;

    private WeaponProfile Profile(Weapon weapon)
        => weapon switch
        {
            Weapon.Sword => new WeaponProfile(1, 1, 40),
            Weapon.Axe => new WeaponProfile(1.3f, 1.2f, 36),
            Weapon.Spear => new WeaponProfile(0.95f, 1.05f, 54),
            Weapon.Hammer => new WeaponProfile(1.55f, 1.4f, 38),
            Weapon.Staff => new WeaponProfile(0.85f, 1, 46),
            Weapon.Dagger => new WeaponProfile(0.7f, 0.75f, 28),
            Weapon.Greatsword => new WeaponProfile(1.5f, 1.25f, 50),
            Weapon.Greataxe => new WeaponProfile(1.85f, 1.5f, 44),
            Weapon.Halberd => new WeaponProfile(1.35f, 1.3f, 62),
            _ => new WeaponProfile(0.5f, 0.7f, 22),
        };

    private ShieldProfile Cover(Shield carried)
        => carried switch
        {
            Shield.Buckler => new ShieldProfile(0.8f, 0.1f, 0.1, 0.95f),
            Shield.Kite => new ShieldProfile(0.65f, 0.05f, 0.03, 0.9f),
            Shield.Tower => new ShieldProfile(0.45f, 0, 0, 0.85f),
            _ => new ShieldProfile(1, 0.15f, 0, 1),
        };
}
