namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the mount's own rules.</summary>
internal sealed class MountTests(Node testScene) : TestClass(testScene)
{
    private readonly double step = 1.0 / 60;

    private Mount Ridden(MountKind kind = MountKind.Horse)
    {
        Mount mount = new();
        mount.Choose(kind);
        mount.Ride();
        return mount;
    }

    private List<CombatEvent> Run(Mount mount, PlayerCommand command, double seconds)
    {
        List<CombatEvent> events = [];
        for (double t = 0; t < seconds; t += step)
        {
            events.AddRange(mount.Step(command, step).Events);
        }

        return events;
    }

    /// <summary>Each animal has its own strengths.</summary>
    [Test]
    public void DiffersByKind()
    {
        MountStats horse = Ridden().Stats;
        MountStats wolf = Ridden(MountKind.Wolf).Stats;
        MountStats boar = Ridden(MountKind.Boar).Stats;

        horse.Gallop.ShouldBeGreaterThan(wolf.Gallop);
        wolf.Jump.ShouldBeGreaterThan(horse.Jump);
        boar.Health.ShouldBeGreaterThan(horse.Health);
        boar.Steadfast.ShouldBeTrue();
        horse.Steadfast.ShouldBeFalse();
    }

    /// <summary>Galloping is faster and uses wind, which comes back after a rest.</summary>
    [Test]
    public void GallopsUntilWinded()
    {
        Mount mount = Ridden();
        PlayerCommand gallop = new(1, false, false, false) { Sprint = true };
        mount.Step(gallop, step).Movement.SpeedFactor.ShouldBe(mount.Stats.Gallop);
        mount.Galloping.ShouldBeTrue();

        Run(mount, gallop, 6);

        mount.Wind.ShouldBeLessThan(2);
        mount.Step(gallop, step).Movement.SpeedFactor.ShouldBe(mount.Stats.Speed);
        Run(mount, default, 3);
        mount.Wind.ShouldBeGreaterThan(30);
        mount.Step(new PlayerCommand(0, false, false, false) { Sprint = true }, step);
        mount.Galloping.ShouldBeFalse();
    }

    /// <summary>The attack lands once, part way through, and a pouncer is carried forward by it.</summary>
    [Test]
    public void AttacksOncePerPress()
    {
        Mount mount = Ridden(MountKind.Wolf);
        PlayerCommand attack = new() { MountAttackPressed = true };

        Movement first = mount.Step(attack, step).Movement;
        first.Push.ShouldBeGreaterThan(0);
        first.CanTurn.ShouldBeFalse();
        mount.AttackProgress.ShouldNotBeNull();
        List<CombatEvent> events = Run(mount, default, 1);

        events.Single().Kind.ShouldBe(CombatEventKind.MountStrike);
        events.Single().Damage.ShouldBe(mount.Stats.AttackDamage);
        mount.AttackProgress.ShouldBeNull();
        mount.Wind.ShouldBeGreaterThan(90);
    }

    /// <summary>A mount worn down bolts, cannot be ridden for a while, then comes back whole.</summary>
    [Test]
    public void BoltsAndComesBack()
    {
        Mount mount = Ridden();
        mount.Take(40).ShouldBeFalse();
        mount.Mounted.ShouldBeTrue();

        mount.Take(60).ShouldBeTrue();

        mount.Mounted.ShouldBeFalse();
        mount.Ride().ShouldBeFalse();
        mount.Away.ShouldBeGreaterThan(10);
        mount.Tick(30);
        mount.Health.ShouldBe(mount.Stats.Health);
        mount.Ride().ShouldBeTrue();
    }

    /// <summary>Getting off leaves it out of the paddock; resting or choosing afresh restores it.</summary>
    [Test]
    public void RecoversWhenRestedOrChosen()
    {
        Mount mount = new();
        mount.Out.ShouldBeFalse();
        mount.Ride();
        mount.Take(30);
        mount.Dismount();
        mount.Out.ShouldBeTrue();
        mount.Tick(1);
        mount.Health.ShouldBe(64);

        mount.Rest();
        mount.Health.ShouldBe(mount.Stats.Health);
        mount.Choose(MountKind.Boar);

        mount.Out.ShouldBeFalse();
        mount.Health.ShouldBe(160);
    }

    /// <summary>The mount's frames follow its gait and its attack.</summary>
    [Test]
    public void AnimatesItsGait()
    {
        MountAnimator animator = new();

        (animator.Update(0, true, null, 0) / 6).ShouldBe(0);
        (animator.Update(150, true, null, 0.1) / 6).ShouldBe(1);
        (animator.Update(280, true, null, 0.1) / 6).ShouldBe(2);
        animator.Update(0, false, null, 0.1).ShouldBe(14);
        animator.Update(0, true, 0.5f, 0.1).ShouldBe(21);
        animator.Update(0, true, 1, 0.1).ShouldBe(23);
    }

    /// <summary>A mount's limits and its rider's combine.</summary>
    [Test]
    public void CombinesMovementLimits()
    {
        Movement mount = new() { SpeedFactor = 2, JumpFactor = 1.1f, AccelerationFactor = 0.5f };

        Movement both = mount.With(new Movement { SpeedFactor = 0.5f, CanJump = false, Push = 90 });

        both.ShouldBe(new Movement { SpeedFactor = 1, JumpFactor = 1.1f, AccelerationFactor = 0.5f, CanJump = false, Push = 90 });
        mount.With(null).ShouldBeSameAs(mount);
        new Movement { Push = 200 }.With(new Movement { Push = 90 }).Push.ShouldBe(200);
    }
}
