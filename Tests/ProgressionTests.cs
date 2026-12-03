namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks experience, levels and what talents do.</summary>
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

    /// <summary>Foes and quests add up to levels, each of which takes more than the last and brings a point.</summary>
    [Test]
    public void LevelsUpInGrowingSteps()
    {
        (progression.Level, progression.Into, progression.Needed, progression.Points).ShouldBe((1, 0, 60, 0));

        for (int i = 0; i < 3; i++)
        {
            progression.Defeated(EnemyKind.Skeleton).ShouldBe(20);
        }

        (progression.Level, progression.Into, progression.Needed, progression.Points).ShouldBe((2, 0, 120, 1));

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

        (progression.Level, progression.Needed, progression.Points).ShouldBe((12, 0, 11));
    }

    /// <summary>A point buys one rank, no talent goes past its last, and each does what it promises.</summary>
    [Test]
    public void SpendsPointsOnTalents()
    {
        progression.Learn(Talent.Might).ShouldBeFalse();
        satchel.Train(1_000_000);
        foreach (Talent talent in Enum.GetValues<Talent>())
        {
            progression.Learn(talent).ShouldBeTrue();
            progression.Learn(talent).ShouldBeTrue();
        }

        progression.Points.ShouldBe(1);
        progression.Learn(Talent.Might).ShouldBeTrue();
        progression.Learn(Talent.Warding).ShouldBeFalse();
        (progression.Rank(Talent.Might), progression.Rank(Talent.Warding), progression.Points).ShouldBe((3, 2, 0));

        progression.Vigor.ShouldBe(20);
        Boons boons = progression.Enhance(new Boons { Melee = 2, Taken = 0.5f, MountTaken = 0.7f });
        boons.Melee.ShouldBe(2.48f, 0.001f);
        boons.Arrows.ShouldBe(1.24f, 0.001f);
        boons.Spells.ShouldBe(1.24f, 0.001f);
        boons.Taken.ShouldBe(0.43f, 0.001f);
        boons.MountTaken.ShouldBe(0.7f);
        progression.Fortunate(10).ShouldBe(15);
        ItemInfo brewed = progression.Brewed(new ItemInfo { Name = "A", Description = string.Empty, Icon = 0, Amount = 50, Seconds = 20 });
        brewed.Amount.ShouldBe(70, 0.001f);
        brewed.Seconds.ShouldBe(28, 0.001);
    }

    /// <summary>A talent cannot be taken past its last rank, however many points are left.</summary>
    [Test]
    public void StopsAtTheLastRank()
    {
        satchel.Train(1_000_000);
        for (int i = 0; i < progression.Ranks; i++)
        {
            progression.Learn(Talent.Vigor).ShouldBeTrue();
        }

        progression.Learn(Talent.Vigor).ShouldBeFalse();
        progression.Points.ShouldBe(8);
    }

    /// <summary>Experience and talents are part of what the satchel saves.</summary>
    [Test]
    public void SurvivesSaving()
    {
        satchel.Train(200);
        progression.Learn(Talent.Fortune);
        Satchel other = new();

        other.Restore(satchel.Snapshot());

        Progression restored = new(other);
        (restored.Experience, restored.Level, restored.Rank(Talent.Fortune), restored.Points).ShouldBe((200, 3, 1, 1));
    }

    /// <summary>The menu lists every talent, offers them only while there is a point, and spends it.</summary>
    [Test]
    public void OffersTalentsInAMenu()
    {
        TalentMenu menu = new(progression);
        menu.Open();
        menu.Rows.Count.ShouldBe(Enum.GetValues<Talent>().Length + 1);
        menu.Rows.Take(menu.Rows.Count - 1).ShouldAllBe(row => !row.Enabled && row.Detail.Contains("earn a point"));
        menu.Header.ShouldBe("Level 1, 0 / 60 XP to the next. 0 points to spend.");

        satchel.Train(60);
        menu.Header.ShouldBe("Level 2, 0 / 120 XP to the next. 1 point to spend.");
        menu.Rows[0].Enabled.ShouldBeTrue();
        menu.Accept().ShouldBeTrue();

        menu.Status.ShouldBe("Vigor is now rank 1.");
        menu.Rows[0].Value.ShouldBe("1 / 3");
        menu.Rows[0].Enabled.ShouldBeFalse();

        satchel.Train(1_000_000);
        menu.Accept();
        menu.Accept();
        menu.Rows[0].Detail.ShouldContain("Mastered");
        menu.Header.ShouldContain("the highest");
    }
}
