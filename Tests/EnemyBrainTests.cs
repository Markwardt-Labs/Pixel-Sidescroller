namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks how enemies think and take blows.</summary>
internal sealed class EnemyBrainTests(Node testScene) : TestClass(testScene)
{
    private EnemyBrain Begin(EnemyKind kind, float patrol = 0, bool right = true)
    {
        EnemyBrain brain = new();
        brain.Begin(kind, 500, patrol, 100, 900, right);
        return brain;
    }

    private List<EnemyStep> Run(EnemyBrain brain, float playerX, float notice, double seconds)
    {
        List<EnemyStep> steps = [];
        for (double t = 0; t < seconds; t += 0.05)
        {
            steps.Add(brain.Step(new EnemyView(playerX, 0, notice), 0.05));
        }

        return steps;
    }

    /// <summary>A brain that has only been mirroring takes over from where the enemy stands.</summary>
    [Test]
    public void AdoptsWhatAnotherReports()
    {
        EnemyBrain brain = Begin(EnemyKind.Skeleton);

        brain.Adopt(EnemyState.Alert, 17, 700, false, 0, 1);

        (brain.State, brain.Health, brain.X, brain.FacingRight, brain.Awareness).ShouldBe((EnemyState.Alert, 17, 700, false, 1));
        brain.Step(new EnemyView(600, 0, 1), 0.05).X.ShouldBeLessThan(700);

        brain.Adopt(EnemyState.Dead, 0, 700, false, 0, 0);
        brain.Alive.ShouldBeFalse();
    }

    /// <summary>An unaware enemy walks its rounds within bounds.</summary>
    [Test]
    public void Patrols()
    {
        EnemyBrain brain = Begin(EnemyKind.Skeleton, 60);
        List<float> positions = Run(brain, 0, 0, 12).Select(step => step.X).ToList();

        positions.Max().ShouldBe(560, 1);
        positions.Min().ShouldBe(440, 1);
        brain.Unaware.ShouldBeTrue();
    }

    /// <summary>Noticing builds to suspicion, then to a hunt that closes in and attacks.</summary>
    [Test]
    public void NoticesThenAttacks()
    {
        EnemyBrain brain = Begin(EnemyKind.Skeleton);
        Run(brain, 600, 1, 0.5);
        brain.State.ShouldBe(EnemyState.Suspicious);

        List<EnemyStep> steps = Run(brain, 600, 1, 4);

        brain.Unaware.ShouldBeFalse();
        brain.X.ShouldBeGreaterThan(540);
        steps.ShouldContain(step => step.Strikes);
        steps.ShouldNotContain(step => step.Shoots);
    }

    /// <summary>A slime gets nowhere except while its hop has it off the ground, and pounces once close.</summary>
    [Test]
    public void HopsTowardsItsQuarry()
    {
        EnemyBrain brain = Begin(EnemyKind.Slime);
        Run(brain, 600, 2, 0.1);
        float before = brain.X;

        List<EnemyStep> steps = Run(brain, 600, 2, 5);

        brain.X.ShouldBeGreaterThan(550);
        int moves = 0;
        foreach (EnemyStep step in steps)
        {
            if (step.X - before > 0.001f)
            {
                moves++;
                step.Row.ShouldBe(1);
                step.Column.ShouldBeInRange(1, 3);
            }

            before = step.X;
        }

        moves.ShouldBeGreaterThan(5);
        steps.ShouldContain(step => step.Strikes);
    }

    /// <summary>A slime whose quarry is beyond its ledge waits at the edge rather than hopping on the spot.</summary>
    [Test]
    public void WaitsAtTheEdgeOfItsGround()
    {
        EnemyBrain brain = Begin(EnemyKind.Slime);

        EnemyStep last = Run(brain, 1000, 2, 20)[^1];

        (brain.X, last.Row).ShouldBe((900, 0));
    }

    /// <summary>An archer shoots from range and backs away from a close player.</summary>
    [Test]
    public void ShootsFromRange()
    {
        EnemyBrain brain = Begin(EnemyKind.Bandit);
        Run(brain, 700, 2, 3).ShouldContain(step => step.Shoots);

        float before = brain.X;
        Run(brain, before + 30, 2, 3);

        brain.X.ShouldBeLessThan(before);
    }

    /// <summary>A hunter that loses sight searches and then gives up.</summary>
    [Test]
    public void GivesUpTheSearch()
    {
        EnemyBrain brain = Begin(EnemyKind.Skeleton);
        Run(brain, 600, 4, 1);
        Run(brain, 600, 0, 3.5);
        brain.State.ShouldBe(EnemyState.Suspicious);

        Run(brain, 600, 0, 8);

        brain.State.ShouldBe(EnemyState.Patrol);
    }

    /// <summary>A noise draws an unaware enemy to look.</summary>
    [Test]
    public void InvestigatesNoise()
    {
        EnemyBrain brain = Begin(EnemyKind.Skeleton);
        brain.Hear(400);

        brain.FacingRight.ShouldBeFalse();
        Run(brain, 0, 0, 2);

        brain.X.ShouldBeLessThan(500);
        brain.State.ShouldBe(EnemyState.Suspicious);
    }

    /// <summary>Different blows flinch, stagger, freeze or kill, and a dead enemy takes nothing more.</summary>
    [Test]
    public void ReactsToBlows()
    {
        EnemyBrain brain = Begin(EnemyKind.Skeleton);
        brain.Take(new Hit(5, HitKind.Light, 450, 10)).ShouldBeFalse();
        brain.State.ShouldBe(EnemyState.Hurt);
        brain.X.ShouldBe(510);
        brain.Take(new Hit(5, HitKind.Heavy, 450));
        brain.Helpless.ShouldBeTrue();
        brain.Take(new Hit(5, HitKind.Frost, 450));
        brain.State.ShouldBe(EnemyState.Frozen);
        Run(brain, 450, 0, 3);
        brain.Helpless.ShouldBeFalse();

        brain.Take(new Hit(100, HitKind.Light, 450)).ShouldBeTrue();

        brain.Alive.ShouldBeFalse();
        brain.Take(new Hit(100, HitKind.Light, 450)).ShouldBeFalse();
        Run(brain, 450, 2, 1)[^1].Row.ShouldBe(3);
    }

    /// <summary>A brute shrugs off light blows.</summary>
    [Test]
    public void KeepsABruteOnItsFeet()
    {
        EnemyBrain brain = Begin(EnemyKind.Brute);

        brain.Take(new Hit(20, HitKind.Light, 450));

        brain.State.ShouldBe(EnemyState.Alert);
        brain.Health.ShouldBe(brain.Stats.Health - 20);
    }

    /// <summary>The practice dummy never moves, dies or counts as someone to sneak up on.</summary>
    [Test]
    public void LeavesTheDummyStanding()
    {
        EnemyBrain brain = Begin(EnemyKind.Dummy);

        brain.Take(new Hit(5000, HitKind.Heavy, 450)).ShouldBeFalse();
        Run(brain, 500, 4, 1);

        brain.Alive.ShouldBeTrue();
        brain.X.ShouldBe(500);
        brain.Unaware.ShouldBeFalse();
        brain.Helpless.ShouldBeFalse();
    }

    /// <summary>A bat keeps above the ground, dives through the player and bites once a dive.</summary>
    [Test]
    public void SwoopsAsABat()
    {
        EnemyBrain bat = Begin(EnemyKind.Bat);
        bat.Height.ShouldBe(36);

        List<EnemyStep> steps = [];
        List<EnemyState> states = [];
        for (int i = 0; i < 200; i++)
        {
            steps.Add(bat.Step(new EnemyView(560, 0, 4), 0.05));
            states.Add(bat.State);
        }

        int dives = states.Zip(states.Skip(1)).Count(pair => pair.First != EnemyState.Swoop && pair.Second == EnemyState.Swoop);
        dives.ShouldBeGreaterThan(1);
        steps.Count(step => step.Strikes).ShouldBeInRange(1, dives);
        steps.Where(step => step.Strikes).ShouldAllBe(step => step.Height <= 24);
        steps.Max(step => step.Height).ShouldBeGreaterThan(36);
    }

    /// <summary>A frozen or fallen bat comes to the ground.</summary>
    [Test]
    public void DropsAFrozenBat()
    {
        EnemyBrain bat = Begin(EnemyKind.Bat);

        bat.Take(new Hit(5, HitKind.Frost, 450));
        Run(bat, 600, 0, 1);

        bat.Height.ShouldBe(0);
        Run(bat, 600, 0, 3);
        bat.Height.ShouldBeGreaterThan(20);
        bat.Take(new Hit(100, HitKind.Light, 450)).ShouldBeTrue();
        Run(bat, 600, 0, 1);
        bat.Height.ShouldBe(0);
    }

    /// <summary>The king strikes the floor at range and cleaves up close.</summary>
    [Test]
    public void SlamsAndCleavesAsTheKing()
    {
        EnemyBrain king = Begin(EnemyKind.BarrowKing);
        king.Rouse(700);

        Run(king, 700, 4, 4).ShouldContain(step => step.Slams);

        List<EnemyStep> close = Run(king, king.X + 40, 4, 3);
        close.ShouldContain(step => step.Strikes);
    }

    /// <summary>At half health the king is enraged and calls for help, once.</summary>
    [Test]
    public void CallsOnceWhenEnraged()
    {
        EnemyBrain king = Begin(EnemyKind.BarrowKing);
        king.Take(new Hit(100, HitKind.Light, 450));
        Run(king, 600, 0, 0.2).ShouldNotContain(step => step.Calls);
        king.Enraged.ShouldBeFalse();

        king.Take(new Hit(200, HitKind.Light, 450));
        king.Enraged.ShouldBeTrue();
        Run(king, 600, 0, 1).Count(step => step.Calls).ShouldBe(1);
        king.Take(new Hit(10, HitKind.Light, 450));

        Run(king, 600, 0, 1).ShouldNotContain(step => step.Calls);
    }

    /// <summary>Only lightning or a parry stops the king, and not for long.</summary>
    [Test]
    public void HardlyStaggersTheKing()
    {
        EnemyBrain king = Begin(EnemyKind.BarrowKing);

        king.Take(new Hit(20, HitKind.Heavy, 450));
        king.State.ShouldBe(EnemyState.Alert);
        king.Take(new Hit(20, HitKind.Lightning, 450));
        king.State.ShouldBe(EnemyState.Staggered);
        Run(king, 600, 0, 1);
        king.Helpless.ShouldBeFalse();

        king.Stagger(5);
        Run(king, 600, 0, 0.8);

        king.Helpless.ShouldBeFalse();
    }

    /// <summary>Forgetting sends a hunter back to searching.</summary>
    [Test]
    public void Forgets()
    {
        EnemyBrain brain = Begin(EnemyKind.Skeleton);
        Run(brain, 600, 4, 1);

        brain.Forget();

        brain.Unaware.ShouldBeTrue();
    }
}
