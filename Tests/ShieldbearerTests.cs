namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the shield the shieldbearer holds up, and the ways round it.</summary>
internal sealed class ShieldbearerTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Blows and arrows from in front glance off; from behind, and by the elements, they land.</summary>
    [Test]
    public void TurnsBlowsFromInFront()
    {
        EnemyBrain brain = Facing();

        brain.Guarding.ShouldBeTrue();
        foreach (HitKind kind in new[] { HitKind.Light, HitKind.Finisher, HitKind.Arrow })
        {
            Hit met = brain.Meet(new Hit(20, kind, 140, 5));
            met.Glanced.ShouldBeTrue();
            met.Damage.ShouldBe(2, 0.001);
            met.Knockback.ShouldBe(0);
            brain.Meet(new Hit(20, kind, 60, 5)).ShouldBe(new Hit(20, kind, 60, 5));
        }

        foreach (HitKind kind in new[] { HitKind.Heavy, HitKind.Fire, HitKind.Frost, HitKind.Lightning, HitKind.Execution })
        {
            brain.Meet(new Hit(20, kind, 140)).Glanced.ShouldBeFalse();
        }
    }

    /// <summary>A heavy blow breaks the guard, and what follows lands until it is up again.</summary>
    [Test]
    public void HasItsGuardBrokenByAHeavyBlow()
    {
        EnemyBrain brain = Facing();

        brain.Take(brain.Meet(new Hit(20, HitKind.Heavy, 140)));

        brain.State.ShouldBe(EnemyState.Staggered);
        brain.Guarding.ShouldBeFalse();
        brain.Meet(new Hit(20, HitKind.Light, 140)).Glanced.ShouldBeFalse();
        Step(brain, 300, 1.3);
        brain.Guarding.ShouldBeTrue();
    }

    /// <summary>A glancing blow does not make it flinch, though it knows it has been found.</summary>
    [Test]
    public void StandsFirmBehindIt()
    {
        EnemyBrain brain = Facing();

        brain.Take(brain.Meet(new Hit(20, HitKind.Light, 140, 5)));

        (brain.State, brain.Health).ShouldBe((EnemyState.Alert, 78));
    }

    /// <summary>While it follows its own blow through, the shield is out of the way.</summary>
    [Test]
    public void DropsItsGuardAfterStriking()
    {
        EnemyBrain brain = Facing();
        brain.Rouse(120);

        for (int i = 0; i < 300 && brain.State != EnemyState.Recover; i++)
        {
            Step(brain, 120, 1.0 / 60);
        }

        brain.State.ShouldBe(EnemyState.Recover);
        brain.Guarding.ShouldBeFalse();
        brain.Meet(new Hit(20, HitKind.Light, 140)).Glanced.ShouldBeFalse();
    }

    /// <summary>It takes a moment to bring the shield round on whoever has got behind it.</summary>
    [Test]
    public void IsSlowToTurn()
    {
        EnemyBrain brain = Facing();
        brain.Rouse(140);
        Step(brain, 140, 0.05);

        Step(brain, 60, 0.2);
        brain.FacingRight.ShouldBeTrue();
        Step(brain, 60, 0.4);
        brain.FacingRight.ShouldBeFalse();
    }

    private EnemyBrain Facing()
    {
        EnemyBrain brain = new();
        brain.Begin(EnemyKind.Shieldbearer, 100, 0, 0, 400, true);
        return brain;
    }

    private void Step(EnemyBrain brain, float playerX, double seconds)
    {
        for (double passed = 0; passed < seconds - 0.0001; passed += 1.0 / 60)
        {
            brain.Step(new EnemyView(playerX, 0, 1), Math.Min(1.0 / 60, seconds));
        }
    }
}
