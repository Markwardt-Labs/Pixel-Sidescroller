namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks resolve and the art each style spends it on.</summary>
internal sealed class ArtTests(Node testScene) : TestClass(testScene)
{
    private readonly double step = 1.0 / 60;
    private Vitals vitals = null!;
    private PlayerCombat combat = null!;

    /// <summary>Starts rested, with nothing gathered.</summary>
    [Setup]
    public void Rest()
    {
        vitals = new Vitals();
        combat = new PlayerCombat(vitals);
    }

    /// <summary>Resolve gathers up to what an art takes, faster with fervor, and is spent all at once.</summary>
    [Test]
    public void GathersAndSpendsResolve()
    {
        vitals.Rouse(40);
        vitals.Unleash().ShouldBeFalse();
        combat.Roused.ShouldBeFalse();

        vitals.Fervor = 1.5f;
        combat.Rouse(20);
        vitals.Resolve.ShouldBe(70);

        vitals.Rouse(1000);
        (vitals.Resolve, combat.Roused).ShouldBe((vitals.Mettle, true));
        vitals.Unleash().ShouldBeTrue();
        vitals.Resolve.ShouldBe(0);
    }

    /// <summary>A parry, a perfect dodge and a wound all rouse, and defeat loses what was gathered.</summary>
    [Test]
    public void RousesFromDefence()
    {
        Run(PlayStyle.Warrior, new PlayerCommand { SecondaryHeld = true });
        combat.Receive(new Hit(10, HitKind.Light, 0), true).ShouldBe(HitOutcome.Parried);
        float parried = vitals.Resolve;
        parried.ShouldBeGreaterThan(0);

        combat.Reset();
        combat.Receive(new Hit(10, HitKind.Light, 0), true).ShouldBe(HitOutcome.Hurt);
        vitals.Resolve.ShouldBeGreaterThan(parried);

        combat.Reset();
        float hurt = vitals.Resolve;
        Run(PlayStyle.Warrior, new PlayerCommand { DodgePressed = true });
        combat.Slip().ShouldBeTrue();
        vitals.Resolve.ShouldBeGreaterThan(hurt);

        combat.Reset();
        combat.Receive(new Hit(1000, HitKind.Light, 0), true).ShouldBe(HitOutcome.Died);
        vitals.Resolve.ShouldBe(0);
        vitals.Rouse(50);
        vitals.Resolve.ShouldBe(0);
    }

    /// <summary>A warrior's Tempest turns three times, the last throwing back, and nothing breaks it off.</summary>
    [Test]
    public void TurnsThreeTimes()
    {
        vitals.Rouse(100);

        CombatStep started = Run(PlayStyle.Warrior, new PlayerCommand { ArtPressed = true });

        started.Pose.Kind.ShouldBe(PoseKind.Whirl);
        vitals.Resolve.ShouldBe(0);
        combat.Receive(new Hit(10, HitKind.Light, 0), true).ShouldBe(HitOutcome.Ignored);
        List<CombatEvent> events = Events(PlayStyle.Warrior, 1.2);
        events.Select(move => move.Kind).ShouldBe([CombatEventKind.Tempest, CombatEventKind.Tempest, CombatEventKind.Tempest]);
        events.Select(move => move.Hit).ShouldBe([HitKind.Light, HitKind.Light, HitKind.Finisher]);
        combat.Receive(new Hit(10, HitKind.Light, 0), true).ShouldBe(HitOutcome.Hurt);
    }

    /// <summary>Each other style has an art of its own, which happens once.</summary>
    [Test]
    public void HasAnArtForEachStyle()
    {
        foreach ((PlayStyle style, CombatEventKind kind) in new[] { (PlayStyle.Mage, CombatEventKind.Starfall), (PlayStyle.Ranger, CombatEventKind.Hawkshot), (PlayStyle.Rogue, CombatEventKind.Knives) })
        {
            Rest();
            vitals.Rouse(100);

            List<CombatEvent> events = [.. Run(style, new PlayerCommand { ArtPressed = true }).Events, .. Events(style, 1.2)];

            events.Select(move => move.Kind).ShouldBe([kind], style.ArtName);
            vitals.Resolve.ShouldBe(0);
        }
    }

    /// <summary>An art waits for full resolve, solid ground and feet out of the stirrups.</summary>
    [Test]
    public void WaitsToBeReady()
    {
        vitals.Rouse(99);
        Run(PlayStyle.Mage, new PlayerCommand { ArtPressed = true }).Pose.Kind.ShouldNotBe(PoseKind.Cast);

        vitals.Rouse(1);
        combat.Step(new PlayerCommand { ArtPressed = true }, new CombatSituation(PlayStyle.Mage, Weapon.Staff, false), step);
        combat.Step(new PlayerCommand { ArtPressed = true }, new CombatSituation(PlayStyle.Mage, Weapon.Staff, true) { Mounted = true }, step);

        vitals.Resolve.ShouldBe(vitals.Mettle);
    }

    /// <summary>A weapon that is away is drawn before the art it is wanted for.</summary>
    [Test]
    public void DrawsFirst()
    {
        vitals.Rouse(100);
        combat.Restore(true);

        CombatStep started = Run(PlayStyle.Ranger, new PlayerCommand { ArtPressed = true });
        List<CombatEvent> events = Events(PlayStyle.Ranger, 1.5);

        started.Pose.Kind.ShouldBe(PoseKind.Unsheathe);
        events.Select(move => move.Kind).ShouldBe([CombatEventKind.Hawkshot]);
    }

    private CombatStep Run(PlayStyle style, PlayerCommand command) => combat.Step(command, new CombatSituation(style, Weapon.Sword, true), step);

    private List<CombatEvent> Events(PlayStyle style, double seconds)
    {
        List<CombatEvent> events = [];
        for (double t = 0; t < seconds; t += step)
        {
            events.AddRange(Run(style, default).Events);
        }

        return events;
    }
}
