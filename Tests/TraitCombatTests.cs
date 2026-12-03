namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the traits that change how the player's own moves and mount work.</summary>
internal sealed class TraitCombatTests(Node testScene) : TestClass(testScene)
{
    private readonly double step = 1.0 / 60;
    private Vitals vitals = null!;
    private PlayerCombat combat = null!;
    private TraitSet traits;

    /// <summary>Starts rested and untrained.</summary>
    [Setup]
    public void Rest()
    {
        vitals = new Vitals();
        combat = new PlayerCombat(vitals);
        traits = default;
    }

    /// <summary>Shield Arm makes blocking cheaper, and Keen Guard parries later and readies a riposte.</summary>
    [Test]
    public void GuardsBetter()
    {
        Hit blow = new(20, HitKind.Light, 0);
        traits = TraitSet.Of(Trait.ShieldArm);
        Guard(0.5);
        combat.Receive(blow, true).ShouldBe(HitOutcome.Blocked);
        vitals.Stamina.ShouldBe(82, 0.01f);

        Rest();
        Guard(0.3);
        combat.Receive(blow, true).ShouldBe(HitOutcome.Blocked);
        combat.Riposting.ShouldBeFalse();
        Rest();
        traits = TraitSet.Of(Trait.KeenGuard);
        Guard(0.3);
        combat.Receive(blow, true).ShouldBe(HitOutcome.Parried);
        combat.Riposting.ShouldBeTrue();
    }

    /// <summary>Sunder makes the heavy blow cheaper and harder.</summary>
    [Test]
    public void Sunders()
    {
        traits = TraitSet.Of(Trait.Sunder);

        List<CombatEvent> blows = Do(PlayStyle.Warrior, new PlayerCommand { SpecialPressed = true }, 1);

        blows.Single().Damage.ShouldBe(42.5f);
        vitals.Stamina.ShouldBeGreaterThanOrEqualTo(80);
    }

    /// <summary>Last Stand survives one defeating blow, and not another until much later.</summary>
    [Test]
    public void StandsOneLastTime()
    {
        traits = TraitSet.Of(Trait.LastStand);
        Do(PlayStyle.Warrior, default, 0.1);

        combat.Receive(new Hit(500, HitKind.Heavy, 0), true).ShouldBe(HitOutcome.Rallied);

        vitals.Health.ShouldBe(25);
        combat.Defeated.ShouldBeFalse();
        Do(PlayStyle.Warrior, default, 5);
        combat.Remaining(Cooldown.LastStand).ShouldBe(85, 0.5);
        combat.Receive(new Hit(500, HitKind.Light, 0), true).ShouldBe(HitOutcome.Died);
        combat.Reset();
        vitals.Restore();
        Do(PlayStyle.Warrior, default, 0.1);
        combat.Receive(new Hit(500, HitKind.Light, 0), true).ShouldBe(HitOutcome.Rallied);
    }

    /// <summary>Clear Mind makes spells cheaper, Deep Winter widens the frost and brings it back sooner.</summary>
    [Test]
    public void CastsBetter()
    {
        traits = TraitSet.Of(Trait.ClearMind, Trait.DeepWinter);

        CombatEvent nova = Do(PlayStyle.Mage, new PlayerCommand { SecondaryPressed = true }, 0.8).Single();

        nova.Reach.ShouldBe(135);
        combat.Remaining(Cooldown.FrostNova).ShouldBeLessThan(3.5);
        vitals.Mana.ShouldBeGreaterThan(77.5f);
        vitals.Restore();
        combat.Step(new PlayerCommand(0, false, false, true), Situation(PlayStyle.Mage), step);
        vitals.Mana.ShouldBe(92.5f);
    }

    /// <summary>Mana Ward spends mana in place of health while there is any.</summary>
    [Test]
    public void WardsWithMana()
    {
        traits = TraitSet.Of(Trait.ManaWard);
        Do(PlayStyle.Mage, default, 0.1);

        combat.Receive(new Hit(20, HitKind.Light, 0), true);

        (vitals.Health, vitals.Mana).ShouldBe((88, 92));
        Do(PlayStyle.Mage, default, 1);
        vitals.SpendMana(vitals.Mana - 3);
        combat.Receive(new Hit(20, HitKind.Light, 0), true);
        (vitals.Health, vitals.Mana).ShouldBe((71, 0));
    }

    /// <summary>The bow draws faster, costs less, fans wider and storms more often.</summary>
    [Test]
    public void ShootsBetter()
    {
        traits = TraitSet.Of(Trait.QuickDraw, Trait.Fletcher);
        combat.Step(new PlayerCommand(0, false, false, true) { AttackHeld = true }, Situation(PlayStyle.Ranger), step);
        for (int i = 0; i < 32; i++)
        {
            combat.Step(new PlayerCommand { AttackHeld = true }, Situation(PlayStyle.Ranger), step);
        }

        combat.Charge.ShouldBe(1);
        CombatEvent arrow = combat.Step(default, Situation(PlayStyle.Ranger), step).Events.Single();
        arrow.Speed.ShouldBe(540);
        vitals.Stamina.ShouldBe(96.5f);

        Rest();
        traits = TraitSet.Of(Trait.WideFan, Trait.Fletcher);
        Do(PlayStyle.Ranger, new PlayerCommand { SecondaryPressed = true }, 0.6).Select(shot => shot.Angle).Order().ShouldBe([-16, -8, 0, 8, 16]);
        vitals.Stamina.ShouldBeGreaterThanOrEqualTo(90);

        Rest();
        traits = TraitSet.Of(Trait.ArrowStorm);
        Do(PlayStyle.Ranger, new PlayerCommand { SpecialPressed = true }, 1);
        combat.Remaining(Cooldown.Volley).ShouldBeInRange(3.9, 4.1);
    }

    /// <summary>A rogue creeps faster and smoke returns sooner.</summary>
    [Test]
    public void SneaksBetter()
    {
        PlayerCommand creep = new(1, false, false, false) { Crouch = true };
        float slow = combat.Step(creep, Situation(PlayStyle.Rogue), step).Movement.SpeedFactor;
        traits = TraitSet.Of(Trait.LightFeet, Trait.SmokeMaster);
        float quick = combat.Step(creep, Situation(PlayStyle.Rogue), step).Movement.SpeedFactor;

        (slow, quick).ShouldBe((0.45f, 0.75f));
        Do(PlayStyle.Rogue, new PlayerCommand { ExtraPressed = true }, 0.6);
        combat.Remaining(Cooldown.Smoke).ShouldBeLessThan(6);
    }

    /// <summary>Long Wind saves the mount's breath, and a War Beast bites harder.</summary>
    [Test]
    public void RidesBetter()
    {
        Mount plain = Ridden();
        Mount long1 = Ridden();
        PlayerCommand gallop = new(1, false, false, false) { Sprint = true };
        for (int i = 0; i < 60; i++)
        {
            plain.Step(gallop, step);
            long1.Step(gallop, step, TraitSet.Of(Trait.LongWind));
        }

        (100 - long1.Wind).ShouldBe((100 - plain.Wind) * 0.65f, 0.1f);

        Mount beast = Ridden();
        List<CombatEvent> events = [];
        for (int i = 0; i < 60; i++)
        {
            events.AddRange(beast.Step(new PlayerCommand { MountAttackPressed = i == 0 }, step, TraitSet.Of(Trait.WarBeast)).Events);
        }

        events.Single().Damage.ShouldBe(beast.Stats.AttackDamage * 1.5f);
    }

    /// <summary>A Loyal Beast is back in less than half the time.</summary>
    [Test]
    public void ComesBackSooner()
    {
        Mount mount = Ridden();

        mount.Take(10000, TraitSet.Of(Trait.LoyalBeast)).ShouldBeTrue();

        mount.Away.ShouldBe(8);
    }

    private Mount Ridden()
    {
        Mount mount = new();
        mount.Ride();
        return mount;
    }

    private CombatSituation Situation(PlayStyle style) => new(style, Weapon.Sword, true, Traits: traits);

    // Presses once, then waits, gathering whatever happens.
    private List<CombatEvent> Do(PlayStyle style, PlayerCommand command, double seconds)
    {
        List<CombatEvent> events = [.. combat.Step(command, Situation(style), step).Events];
        for (double t = 0; t < seconds; t += step)
        {
            events.AddRange(combat.Step(default, Situation(style), step).Events);
        }

        return events;
    }

    private void Guard(double seconds)
    {
        for (double t = 0; t < seconds; t += step)
        {
            combat.Step(new PlayerCommand { SecondaryHeld = true }, Situation(PlayStyle.Warrior), step);
        }
    }
}
