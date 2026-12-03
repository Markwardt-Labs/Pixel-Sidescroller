namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks experience, levels and the trait points they bring.</summary>
internal sealed class ProgressionTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Progression progression = null!;

    /// <summary>Starts at the beginning.</summary>
    [Setup]
    public void Start()
    {
        satchel = new Satchel();
        progression = new Progression(satchel);
    }

    /// <summary>Foes and quests add up to levels, each of which takes more than the last and brings two points.</summary>
    [Test]
    public void LevelsUpInGrowingSteps()
    {
        (progression.Level, progression.Into, progression.Needed, progression.TraitPoints).ShouldBe((1, 0, 60, 0));

        for (int i = 0; i < 3; i++)
        {
            progression.Defeated(EnemyKind.Skeleton).ShouldBe(20);
        }

        (progression.Level, progression.Into, progression.Needed, progression.TraitPoints).ShouldBe((2, 0, 120, 2));

        progression.Completed().ShouldBe(80);
        (progression.Experience, progression.Level, progression.Into).ShouldBe((140, 2, 80));
    }

    /// <summary>The straw dummy teaches nothing, and so changes nothing that would need saving.</summary>
    [Test]
    public void EarnsNothingFromADummy()
    {
        int revision = satchel.Revision;

        progression.Defeated(EnemyKind.Dummy).ShouldBe(0);

        satchel.Revision.ShouldBe(revision);
    }

    /// <summary>There is a highest level.</summary>
    [Test]
    public void StopsAtTheTop()
    {
        satchel.Train(1_000_000);

        (progression.Level, progression.Needed, progression.TraitPoints).ShouldBe((12, 0, 22));
    }
}
