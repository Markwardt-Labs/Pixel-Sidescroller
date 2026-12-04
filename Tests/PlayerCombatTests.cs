namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks each style's move set and the player's defences.</summary>
internal sealed class PlayerCombatTests(Node testScene) : TestClass(testScene)
{
    private readonly double step = 1.0 / 60;
    private Vitals vitals = null!;
    private PlayerCombat combat = null!;

    /// <summary>Starts rested.</summary>
    [Setup]
    public void Rest()
    {
        vitals = new Vitals();
        combat = new PlayerCombat(vitals);
    }

    /// <summary>Pressing again during a swing chains three blows, the last one harder.</summary>
    [Test]
    public void ChainsAThreeHitCombo()
    {
        List<CombatEvent> blows = [];
        List<int> forms = [];
        for (int i = 0; i < 90; i++)
        {
            CombatStep result = Run(PlayStyle.Warrior, new PlayerCommand(0, false, false, i % 6 == 0));
            blows.AddRange(result.Events);
            if (result.Pose.Kind == PoseKind.Strike && !forms.Contains(result.Pose.Variant))
            {
                forms.Add(result.Pose.Variant);
            }
        }

        forms.ShouldBe([0, 1, 2]);
        blows.Take(3).Select(blow => blow.Hit).ShouldBe([HitKind.Light, HitKind.Light, HitKind.Finisher]);
        blows[2].Damage.ShouldBeGreaterThan(blows[1].Damage);
        blows[1].Damage.ShouldBeGreaterThan(blows[0].Damage);
    }

    /// <summary>A queued blow takes over from the recovery, but the finisher is recovered from in full.</summary>
    [Test]
    public void FlowsFromOneBlowIntoTheNext()
    {
        List<(int Step, int Variant)> starts = [];
        float before = 1;
        for (int i = 0; i < 150; i++)
        {
            CombatStep result = Run(PlayStyle.Warrior, new PlayerCommand(0, false, false, i % 6 == 0));
            if (result.Pose.Kind == PoseKind.Strike && result.Pose.Progress < before)
            {
                starts.Add((i, result.Pose.Variant));
            }

            before = result.Pose.Kind == PoseKind.Strike ? result.Pose.Progress : 1;
        }

        double Seconds(int first) => (starts[first + 1].Step - starts[first].Step) * step;
        IReadOnlyList<SwingBeats> beats = SwingBeats.Combo;
        Seconds(0).ShouldBe(beats[0].Length - beats[0].Recover, 2 * step);
        Seconds(1).ShouldBe(beats[1].Length - beats[1].Recover, 2 * step);
        Seconds(2).ShouldBeGreaterThanOrEqualTo(beats[2].Length - step);
        starts[3].Variant.ShouldBe(0);
    }

    /// <summary>A blow is held wound up before it lands, longer with a heavier weapon, and steps in as it winds.</summary>
    [Test]
    public void WindsUpBeforeABlowLands()
    {
        (int Step, float Pushed) Land(Weapon weapon)
        {
            Rest();
            CombatSituation standing = new(PlayStyle.Warrior, weapon, true);
            CombatStep result = combat.Step(new PlayerCommand(0, false, false, true), standing, step);
            float pushed = 0;
            int steps = 0;
            while (result.Events.Count == 0 && steps < 120)
            {
                result = combat.Step(default, standing, step);
                pushed += result.Movement.Push * (float)step;
                steps++;
            }

            return (steps, pushed);
        }

        (int sword, float stepped) = Land(Weapon.Sword);
        (sword * step).ShouldBe(0.24, 2 * step);
        stepped.ShouldBeInRange(5, 8);
        Land(Weapon.Hammer).Step.ShouldBeGreaterThan(sword);
        Land(Weapon.Dagger).Step.ShouldBeLessThan(sword);
    }

    /// <summary>A combo left too long starts over.</summary>
    [Test]
    public void DropsAComboAfterAPause()
    {
        Press(PlayStyle.Warrior, attack: true);
        Wait(PlayStyle.Warrior, 1.2);

        Press(PlayStyle.Warrior, attack: true).Pose.Variant.ShouldBe(0);
    }

    /// <summary>Heavier weapons hit harder and slower, and longer ones reach further.</summary>
    [Test]
    public void FollowsTheMeleeWeapon()
    {
        CombatEvent Blow(Weapon weapon)
        {
            Rest();
            List<CombatEvent> events = [.. combat.Step(new PlayerCommand(0, false, false, true), new CombatSituation(PlayStyle.Warrior, weapon, true), step).Events];
            for (int i = 0; i < 60; i++)
            {
                events.AddRange(combat.Step(default, new CombatSituation(PlayStyle.Warrior, weapon, true), step).Events);
            }

            return events.Single();
        }

        Blow(Weapon.Hammer).Damage.ShouldBeGreaterThan(Blow(Weapon.Sword).Damage);
        Blow(Weapon.Spear).Reach.ShouldBeGreaterThan(Blow(Weapon.Sword).Reach);
        Blow(Weapon.Dagger).Damage.ShouldBeLessThan(Blow(Weapon.Sword).Damage);
        Blow(Weapon.Axe).Damage.ShouldBeGreaterThan(Blow(Weapon.None).Damage);
    }

    /// <summary>The heavy, sprinting and airborne attacks are their own moves.</summary>
    [Test]
    public void HasHeavyLungeAndAirAttacks()
    {
        Press(PlayStyle.Warrior, special: true).Pose.Kind.ShouldBe(PoseKind.Heavy);
        vitals.Stamina.ShouldBe(70);
        Wait(PlayStyle.Warrior, 1).Single().Hit.ShouldBe(HitKind.Heavy);

        CombatStep run = Run(PlayStyle.Warrior, new PlayerCommand(1, false, false, false) { Sprint = true });
        combat.Sprinting.ShouldBeTrue();
        run.Movement.SpeedFactor.ShouldBeGreaterThan(1);
        run.Movement.Sprinting.ShouldBeTrue();
        CombatStep lunge = Run(PlayStyle.Warrior, new PlayerCommand(1, false, false, true) { Sprint = true });
        lunge.Pose.Kind.ShouldBe(PoseKind.DashStrike);
        lunge.Movement.Push.ShouldBeGreaterThan(0);
        Wait(PlayStyle.Warrior, 1);

        combat.Step(new PlayerCommand(0, false, false, true), new CombatSituation(PlayStyle.Warrior, Weapon.Sword, false), step).Pose.Kind.ShouldBe(PoseKind.AirStrike);
    }

    /// <summary>Sprinting drains stamina and stops when it is gone.</summary>
    [Test]
    public void RunsOutOfBreath()
    {
        for (int i = 0; i < 420; i++)
        {
            Run(PlayStyle.Warrior, new PlayerCommand(1, false, false, false) { Sprint = true });
        }

        vitals.Stamina.ShouldBeLessThan(2);
    }

    /// <summary>A block raised in time parries; a held block soaks most of a blow for stamina; behind, it does nothing.</summary>
    [Test]
    public void ParriesAndBlocks()
    {
        Hit blow = new(20, HitKind.Light, 0);
        Guard(0.05);
        combat.Receive(blow, true).ShouldBe(HitOutcome.Parried);
        vitals.Health.ShouldBe(100);

        Rest();
        Guard(0.5);
        combat.Receive(blow, true).ShouldBe(HitOutcome.Blocked);
        vitals.Health.ShouldBe(97);
        vitals.Stamina.ShouldBe(70);

        Rest();
        Guard(0.5);
        combat.Receive(blow, false).ShouldBe(HitOutcome.Hurt);
        vitals.Health.ShouldBe(80);
    }

    /// <summary>Blocking without the stamina for it breaks the guard.</summary>
    [Test]
    public void BreaksAnExhaustedGuard()
    {
        Guard(0.5);
        vitals.DrainStamina(95);

        combat.Receive(new Hit(20, HitKind.Heavy, 0), true).ShouldBe(HitOutcome.GuardBroken);

        vitals.Health.ShouldBe(90);
    }

    /// <summary>Each larger shield blocks for less stamina and lets less through.</summary>
    [Test]
    public void BlocksBetterWithAShield()
    {
        (float Stamina, float Health) Block(Shield shield)
        {
            Rest();
            Guard(0.6, shield);
            combat.Receive(new Hit(20, HitKind.Light, 0), true).ShouldBe(HitOutcome.Blocked);
            return (vitals.Stamina, vitals.Health);
        }

        (float Stamina, float Health)[] blocks = [Block(Shield.None), Block(Shield.Buckler), Block(Shield.Kite), Block(Shield.Tower)];

        blocks.Select(block => block.Stamina).ShouldBe([70, 76, 80.5f, 86.5f], 0.01f);
        blocks.Select(block => block.Health).ShouldBe([97, 98, 99, 100], 0.01f);
    }

    /// <summary>A buckler gives longer to parry in than a bare weapon does.</summary>
    [Test]
    public void ParriesLaterWithABuckler()
    {
        Guard(0.25);
        combat.Receive(new Hit(20, HitKind.Light, 0), true).ShouldBe(HitOutcome.Blocked);

        Rest();
        Guard(0.25, Shield.Buckler);
        combat.Receive(new Hit(20, HitKind.Light, 0), true).ShouldBe(HitOutcome.Parried);
    }

    /// <summary>A shield in hand softens a blow from the front without being raised, and does nothing for one from behind.</summary>
    [Test]
    public void SoftensBlowsFromTheFrontWithAShieldInHand()
    {
        float Hurt(PlayStyle style, bool facing, bool sheathed = false)
        {
            Rest();
            combat.Restore(sheathed);
            combat.Step(default, new CombatSituation(style, Weapon.Sword, true, Shield: Shield.Tower), step);
            combat.Receive(new Hit(20, HitKind.Light, 0), facing).ShouldBe(HitOutcome.Hurt);
            return 100 - vitals.Health;
        }

        Hurt(PlayStyle.Warrior, true).ShouldBe(17, 0.01f);
        Hurt(PlayStyle.Rogue, true).ShouldBe(17, 0.01f);
        Hurt(PlayStyle.Warrior, false).ShouldBe(20, 0.01f);
        Hurt(PlayStyle.Warrior, true, sheathed: true).ShouldBe(20, 0.01f);
    }

    /// <summary>A shield on an otherwise empty-handed warrior can be put away, and is taken out to guard with.</summary>
    [Test]
    public void PutsAShieldAwayAndTakesItOutToGuard()
    {
        CombatSituation bare = new(PlayStyle.Warrior, Weapon.None, true, Shield: Shield.Kite);

        combat.Step(new PlayerCommand { SheathePressed = true }, bare, step).Pose.Kind.ShouldBe(PoseKind.Sheathe);

        combat.Restore(true);
        combat.Step(new PlayerCommand { SecondaryHeld = true }, bare, step).Pose.Kind.ShouldBe(PoseKind.Unsheathe);
    }

    /// <summary>Two-handed weapons hit harder than their one-handed kin, and the halberd reaches furthest of all.</summary>
    [Test]
    public void HitsHarderWithBothHands()
    {
        CombatEvent Blow(Weapon weapon)
        {
            Rest();
            CombatSituation standing = new(PlayStyle.Warrior, weapon, true);
            List<CombatEvent> events = [.. combat.Step(new PlayerCommand(0, false, false, true), standing, step).Events];
            for (int i = 0; i < 90; i++)
            {
                events.AddRange(combat.Step(default, standing, step).Events);
            }

            return events.Single();
        }

        Blow(Weapon.Greatsword).Damage.ShouldBeGreaterThan(Blow(Weapon.Sword).Damage);
        Blow(Weapon.Greataxe).Damage.ShouldBeGreaterThan(Blow(Weapon.Hammer).Damage);
        Blow(Weapon.Halberd).Damage.ShouldBeGreaterThan(Blow(Weapon.Spear).Damage);
        Blow(Weapon.Halberd).Reach.ShouldBeGreaterThan(Blow(Weapon.Spear).Reach);
    }

    /// <summary>A hit shields the player briefly; running out of health lays them down until reset.</summary>
    [Test]
    public void FallsWhenOutOfHealth()
    {
        combat.Receive(new Hit(60, HitKind.Light, 0), true).ShouldBe(HitOutcome.Hurt);
        combat.Shielded.ShouldBeTrue();
        combat.Receive(new Hit(60, HitKind.Light, 0), true).ShouldBe(HitOutcome.Ignored);
        Wait(PlayStyle.Warrior, 1);

        combat.Receive(new Hit(60, HitKind.Light, 0), true).ShouldBe(HitOutcome.Died);

        combat.Defeated.ShouldBeTrue();
        Press(PlayStyle.Warrior, attack: true).Pose.Kind.ShouldBe(PoseKind.Down);
        combat.Reset();
        combat.Defeated.ShouldBeFalse();
    }

    /// <summary>The mage's four spells cost mana, wait on cooldowns and do their own things.</summary>
    [Test]
    public void CastsFourSpells()
    {
        Press(PlayStyle.Mage, attack: true).Pose.Kind.ShouldBe(PoseKind.Cast);
        Wait(PlayStyle.Mage, 0.6).Single().Kind.ShouldBe(CombatEventKind.Firebolt);
        Press(PlayStyle.Mage, secondary: true);
        Wait(PlayStyle.Mage, 0.8).Single().Kind.ShouldBe(CombatEventKind.FrostNova);
        Press(PlayStyle.Mage, special: true);
        Wait(PlayStyle.Mage, 0.8).Single().Kind.ShouldBe(CombatEventKind.Lightning);

        combat.Remaining(Cooldown.FrostNova).ShouldBeGreaterThan(0);
        Press(PlayStyle.Mage, secondary: true).Pose.Kind.ShouldBe(PoseKind.None);

        vitals.Restore();
        vitals.Damage(60);
        Press(PlayStyle.Mage, extra: true);
        Wait(PlayStyle.Mage, 1).Single().Kind.ShouldBe(CombatEventKind.Heal);
        vitals.Health.ShouldBe(85);

        vitals.SpendMana(vitals.Mana);
        Press(PlayStyle.Mage, attack: true).Pose.Kind.ShouldBe(PoseKind.None);
    }

    /// <summary>What lowers the cost of spells lowers the mana each takes.</summary>
    [Test]
    public void CastsMoreCheaply()
    {
        combat.Step(new PlayerCommand(0, false, false, true), new CombatSituation(PlayStyle.Mage, Weapon.Staff, true, SpellCost: 0.8f), step);

        vitals.Mana.ShouldBe(92, 0.2f);
    }

    /// <summary>A bow drawn longer shoots harder and faster, aim turns it, and a tap shoots nothing.</summary>
    [Test]
    public void DrawsAndAimsTheBow()
    {
        CombatEvent Shot(int frames, bool up = false)
        {
            Rest();
            Run(PlayStyle.Ranger, new PlayerCommand(0, false, false, true) { AttackHeld = true });
            for (int i = 0; i < frames; i++)
            {
                Run(PlayStyle.Ranger, new PlayerCommand(0, false, false, false) { AttackHeld = true, AimUp = up });
            }

            return Run(PlayStyle.Ranger, default).Events.SingleOrDefault();
        }

        CombatEvent weak = Shot(14);
        CombatEvent strong = Shot(60);
        strong.Damage.ShouldBeGreaterThan(weak.Damage);
        strong.Speed.ShouldBeGreaterThan(weak.Speed);
        strong.Angle.ShouldBe(0);
        Shot(40, up: true).Angle.ShouldBeGreaterThan(30);
        Shot(2).Kind.ShouldBe(default);
        Shot(2).Damage.ShouldBe(0);
    }

    /// <summary>A drawn bow follows the pointer to any angle, behind too, and the arrow goes where it pointed as it was let go.</summary>
    [Test]
    public void FollowsThePointer()
    {
        CombatSituation riding = new(PlayStyle.Ranger, Weapon.Bow, true, Mounted: true);
        CombatStep Aim(Vector2 at, bool press = false, bool held = true)
            => combat.Step(new PlayerCommand(0, false, false, press) { AttackHeld = held, AimUp = true, AimAt = at }, riding, step);

        Aim(new Vector2(10, 10), press: true).Pose.Aim!.Value.ShouldBe(45, 0.01f);
        Aim(new Vector2(0, -10)).Pose.Aim!.Value.ShouldBe(-90, 0.01f);
        for (int i = 0; i < 20; i++)
        {
            Aim(new Vector2(-10, 0)).Pose.Aim!.Value.ShouldBe(180, 0.01f);
        }

        // With nothing pointing and no key held, the aim stays where it was.
        combat.Step(new PlayerCommand { AttackHeld = true }, riding, step).Pose.Aim!.Value.ShouldBe(180, 0.01f);

        CombatStep loosed = Aim(new Vector2(100, 3), held: false);
        float expected = Mathf.RadToDeg(MathF.Atan2(3, 100));
        loosed.Events.ShouldHaveSingleItem().Angle.ShouldBe(expected, 0.01f);
        CombatStep after = Aim(new Vector2(0, 10), held: false);
        (after.Pose.Kind, after.Pose.Aim).ShouldBe((PoseKind.Loose, (float?)loosed.Pose.Aim!.Value));
        for (int i = 0; i < 20; i++)
        {
            after = Aim(new Vector2(0, 10), held: false);
        }

        after.Pose.Aim.ShouldBeNull();
    }

    /// <summary>With nothing pointing, a draw starts level on foot and a touch low from the saddle.</summary>
    [Test]
    public void StartsLowFromTheSaddle()
    {
        PlayerCommand draw = new(0, false, false, true) { AttackHeld = true };
        combat.Step(draw, new CombatSituation(PlayStyle.Ranger, Weapon.Bow, true), step).Pose.Aim.ShouldBe(0);

        combat.Reset();
        combat.Step(draw, new CombatSituation(PlayStyle.Ranger, Weapon.Bow, true, Mounted: true), step).Pose.Aim.ShouldBe(-3);
    }

    /// <summary>A fan of arrows goes about the pointer, and a volley into the sky aims nothing.</summary>
    [Test]
    public void FansAboutThePointer()
    {
        CombatSituation standing = new(PlayStyle.Ranger, Weapon.Bow, true);
        List<CombatEvent> fan = [.. combat.Step(new PlayerCommand { SecondaryPressed = true, AimAt = new Vector2(0, 10) }, standing, step).Events];
        fan.AddRange(Wait(PlayStyle.Ranger, 0.6));
        fan.Select(arrow => arrow.Angle).Order().ShouldBe([82f, 90f, 98f]);

        combat.Step(new PlayerCommand { SpecialPressed = true, AimAt = new Vector2(0, 10) }, standing, step).Pose.Aim.ShouldBeNull();
    }

    /// <summary>The ranger fans three arrows and calls down a volley.</summary>
    [Test]
    public void FansAndVolleys()
    {
        Press(PlayStyle.Ranger, secondary: true);
        List<CombatEvent> fan = Wait(PlayStyle.Ranger, 0.6);
        fan.Count.ShouldBe(3);
        fan.Select(arrow => arrow.Angle).Distinct().Count().ShouldBe(3);

        Press(PlayStyle.Ranger, special: true);
        Wait(PlayStyle.Ranger, 1).Single().Kind.ShouldBe(CombatEventKind.Volley);
        combat.Remaining(Cooldown.Volley).ShouldBeGreaterThan(5);
    }

    /// <summary>The rogue creeps, stabs, throws, smokes and, when the chance is there, executes.</summary>
    [Test]
    public void SneaksStabsAndExecutes()
    {
        CombatStep creeping = Run(PlayStyle.Rogue, new PlayerCommand(1, false, false, false) { Crouch = true, Sprint = true });
        creeping.Pose.Kind.ShouldBe(PoseKind.Crouch);
        creeping.Movement.SpeedFactor.ShouldBeLessThan(1);
        combat.Crouching.ShouldBeTrue();
        combat.Sprinting.ShouldBeFalse();

        Press(PlayStyle.Rogue, attack: true);
        Wait(PlayStyle.Rogue, 0.5).Single().Kind.ShouldBe(CombatEventKind.Strike);
        Press(PlayStyle.Rogue, secondary: true);
        Wait(PlayStyle.Rogue, 0.6).Single().Kind.ShouldBe(CombatEventKind.Stone);
        Press(PlayStyle.Rogue, extra: true);
        Wait(PlayStyle.Rogue, 0.6).Single().Kind.ShouldBe(CombatEventKind.Smoke);

        Press(PlayStyle.Rogue, special: true).Pose.Kind.ShouldBe(PoseKind.None);
        combat.Step(new PlayerCommand { SpecialPressed = true }, new CombatSituation(PlayStyle.Rogue, Weapon.Sword, true, CanExecute: true), step).Pose.Kind.ShouldBe(PoseKind.Execute);
        combat.Receive(new Hit(50, HitKind.Light, 0), true).ShouldBe(HitOutcome.Ignored);
        Wait(PlayStyle.Rogue, 1).Single().Kind.ShouldBe(CombatEventKind.Execute);
    }

    /// <summary>In the saddle blows reach further, nothing roots or sprints the rider, and nobody sneaks or executes.</summary>
    [Test]
    public void FightsFromTheSaddle()
    {
        CombatSituation riding = new(PlayStyle.Warrior, Weapon.Sword, true, Mounted: true);
        List<CombatEvent> events = [];
        CombatStep first = combat.Step(new PlayerCommand(1, false, false, true) { Sprint = true }, riding, step);
        first.Pose.Kind.ShouldBe(PoseKind.Strike);
        first.Movement.Rooted.ShouldBeFalse();
        first.Movement.SpeedFactor.ShouldBe(1);
        combat.Sprinting.ShouldBeFalse();
        for (int i = 0; i < 30; i++)
        {
            events.AddRange(combat.Step(default, riding, step).Events);
        }

        events.Single().Reach.ShouldBeGreaterThan(40);
        vitals.Stamina.ShouldBe(100);
        combat.Reset();
        combat.Step(new PlayerCommand(0, false, false, true), riding with { OnFloor = false }, step).Pose.Kind.ShouldBe(PoseKind.Strike);
        combat.Reset();
        combat.Step(new PlayerCommand { SecondaryHeld = true }, riding, step).Movement.SpeedFactor.ShouldBeLessThan(1);

        combat.Reset();
        CombatSituation rogue = new(PlayStyle.Rogue, Weapon.Sword, true, CanExecute: true, Mounted: true);
        combat.Step(new PlayerCommand { Crouch = true, SpecialPressed = true }, rogue, step).Pose.Kind.ShouldBe(PoseKind.None);
        combat.Crouching.ShouldBeFalse();

        combat.Reset();
        CombatSituation ranger = new(PlayStyle.Ranger, Weapon.Sword, true, Mounted: true);
        CombatStep draw = combat.Step(new PlayerCommand(1, false, false, true) { AttackHeld = true }, ranger, step);
        draw.Movement.SpeedFactor.ShouldBe(1);
        draw.Movement.CanTurn.ShouldBeTrue();
    }

    /// <summary>Using the item at hand takes a moment, lands once, and cannot be spammed or done empty handed.</summary>
    [Test]
    public void UsesTheItemAtHand()
    {
        CombatSituation drink = new(PlayStyle.Warrior, Weapon.Sword, true, Quick: QuickKind.Drink);
        PlayerCommand use = new() { UsePressed = true };
        Press(PlayStyle.Warrior);
        Run(PlayStyle.Warrior, use).Pose.Kind.ShouldBe(PoseKind.None);

        CombatStep step1 = combat.Step(use, drink, step);
        step1.Pose.Kind.ShouldBe(PoseKind.Drink);
        step1.Movement.SpeedFactor.ShouldBeLessThan(1);
        List<CombatEvent> events = [];
        for (int i = 0; i < 40; i++)
        {
            events.AddRange(combat.Step(default, drink, step).Events);
        }

        events.Single().Kind.ShouldBe(CombatEventKind.UseItem);
        combat.Step(use, drink, step).Pose.Kind.ShouldBe(PoseKind.None);
        Wait(PlayStyle.Warrior, 1);
        combat.Step(use, drink with { Quick = QuickKind.Throw }, step).Pose.Kind.ShouldBe(PoseKind.Cast);
    }

    /// <summary>A dodge springs the way being steered, or back without steering, and nothing lands for a moment of it.</summary>
    [Test]
    public void DodgesClearOfBlows()
    {
        CombatStep forward = Run(PlayStyle.Warrior, new PlayerCommand(1, false, false, false) { DodgePressed = true });

        forward.Pose.Kind.ShouldBe(PoseKind.Dodge);
        forward.Events.Single().Kind.ShouldBe(CombatEventKind.Dodge);
        forward.Movement.Push.ShouldBeGreaterThan(0);
        combat.Evading.ShouldBeTrue();
        vitals.Stamina.ShouldBe(80);
        combat.Receive(new Hit(50, HitKind.Light, 0), true).ShouldBe(HitOutcome.Ignored);
        vitals.Health.ShouldBe(vitals.Max);

        Wait(PlayStyle.Warrior, 0.3);
        combat.Evading.ShouldBeFalse();
        Wait(PlayStyle.Warrior, 0.5);
        CombatStep back = Run(PlayStyle.Warrior, new PlayerCommand { DodgePressed = true });
        back.Movement.Push.ShouldBeLessThan(0);
        back.Movement.CanTurn.ShouldBeFalse();
        back.Pose.Variant.ShouldBe(1);
    }

    /// <summary>A dodge breaks a guard, but needs its wait over, breath, the ground and no mount.</summary>
    [Test]
    public void LimitsDodging()
    {
        PlayerCommand dodge = new() { DodgePressed = true };
        Guard(0.2);
        Run(PlayStyle.Warrior, dodge with { SecondaryHeld = true }).Pose.Kind.ShouldBe(PoseKind.Dodge);
        Wait(PlayStyle.Warrior, 0.4);
        combat.Remaining(Cooldown.Dodge).ShouldBeGreaterThan(0);
        Run(PlayStyle.Warrior, dodge).Pose.Kind.ShouldNotBe(PoseKind.Dodge);

        Rest();
        combat.Step(dodge, new CombatSituation(PlayStyle.Warrior, Weapon.Sword, false), step).Pose.Kind.ShouldNotBe(PoseKind.Dodge);
        Rest();
        combat.Step(dodge, new CombatSituation(PlayStyle.Warrior, Weapon.Sword, true, Mounted: true), step).Pose.Kind.ShouldNotBe(PoseKind.Dodge);
        Rest();
        vitals.SpendStamina(95).ShouldBeTrue();
        Run(PlayStyle.Warrior, dodge).Pose.Kind.ShouldNotBe(PoseKind.Dodge);
    }

    /// <summary>The first thing a dodge slips pays for it and strengthens the next attack, once.</summary>
    [Test]
    public void RewardsAPerfectDodge()
    {
        combat.Slip().ShouldBeFalse();
        Run(PlayStyle.Warrior, new PlayerCommand { DodgePressed = true });
        float spent = vitals.Stamina;

        combat.Slip().ShouldBeTrue();
        combat.Slip().ShouldBeFalse();

        vitals.Stamina.ShouldBeGreaterThan(spent);
        combat.Riposting.ShouldBeTrue();
        Strike().ShouldBe(16.5f);
        combat.Riposting.ShouldBeFalse();
        Strike().ShouldBe(11);
    }

    /// <summary>A perfect dodge left unanswered for long enough is worth nothing more.</summary>
    [Test]
    public void LetsTheRiposteLapse()
    {
        Run(PlayStyle.Warrior, new PlayerCommand { DodgePressed = true });
        combat.Slip();

        for (int i = 0; i < 130; i++)
        {
            Run(PlayStyle.Warrior, new PlayerCommand());
        }

        combat.Riposting.ShouldBeFalse();
        Strike().ShouldBe(11);
    }

    // Lets whatever is under way finish, then swings and gets the damage of the blow that comes of it.
    private float Strike()
    {
        for (int i = 0; i < 90; i++)
        {
            Run(PlayStyle.Warrior, new PlayerCommand());
        }

        CombatStep result = Run(PlayStyle.Warrior, new PlayerCommand(0, false, false, true));
        for (int i = 0; i < 60; i++)
        {
            foreach (CombatEvent move in result.Events.Where(move => move.Kind == CombatEventKind.Strike))
            {
                return move.Damage;
            }

            result = Run(PlayStyle.Warrior, new PlayerCommand());
        }

        return 0;
    }

    private CombatStep Run(PlayStyle style, PlayerCommand command) => combat.Step(command, new CombatSituation(style, Weapon.Sword, true), step);

    private CombatStep Press(PlayStyle style, bool attack = false, bool secondary = false, bool special = false, bool extra = false)
        => Run(style, new PlayerCommand(0, false, false, attack) { SecondaryPressed = secondary, SpecialPressed = special, ExtraPressed = extra });

    private List<CombatEvent> Wait(PlayStyle style, double seconds)
    {
        List<CombatEvent> events = [];
        for (double t = 0; t < seconds; t += step)
        {
            events.AddRange(Run(style, default).Events);
        }

        return events;
    }

    private void Guard(double seconds, Shield shield = Shield.None)
    {
        for (double t = 0; t <= seconds; t += step)
        {
            combat.Step(new PlayerCommand { SecondaryHeld = true }, new CombatSituation(PlayStyle.Warrior, Weapon.Sword, true, Shield: shield), step);
        }
    }
}
