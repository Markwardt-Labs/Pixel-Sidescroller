namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the rules of the pit's trials, apart from the pit.</summary>
internal sealed class TrialTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Charms charms = null!;
    private Trials trials = null!;

    /// <summary>Starts with nothing won.</summary>
    [Setup]
    public void Open()
    {
        satchel = new Satchel();
        charms = new Charms(satchel, new Progression(satchel));
        trials = new Trials(satchel, charms);
    }

    /// <summary>Waves come one at a time after a breath, and the trial is won when the last has fallen.</summary>
    [Test]
    public void ReleasesWavesInTurn()
    {
        Gauntlet gauntlet = new();
        gauntlet.Step(true, 10).ShouldBeFalse();
        gauntlet.Begin(2, 2);
        (gauntlet.State.Stage, gauntlet.State.Wave, gauntlet.State.Running).ShouldBe((TrialStage.Gathering, 0, true));

        gauntlet.Step(true, 1).ShouldBeFalse();
        gauntlet.Step(true, 1.1).ShouldBeTrue();
        (gauntlet.State.Stage, gauntlet.State.Wave).ShouldBe((TrialStage.Fighting, 1));
        gauntlet.Step(false, 4).ShouldBeFalse();
        gauntlet.Step(true, 0.1).ShouldBeTrue();
        gauntlet.State.Stage.ShouldBe(TrialStage.Gathering);
        gauntlet.Step(false, 2.9).ShouldBeFalse();
        gauntlet.Step(false, 0.2).ShouldBeTrue();
        gauntlet.State.Wave.ShouldBe(2);
        gauntlet.Step(true, 0.1).ShouldBeTrue();

        (gauntlet.State.Stage, gauntlet.State.Running).ShouldBe((TrialStage.Won, false));
        gauntlet.State.Seconds.ShouldBe(9.4, 0.001);
        gauntlet.Step(true, 5).ShouldBeFalse();
        gauntlet.Reset();
        gauntlet.State.ShouldBe(default);
    }

    /// <summary>A trial with nothing in it never starts.</summary>
    [Test]
    public void RefusesAnEmptyTrial()
    {
        Gauntlet gauntlet = new();

        gauntlet.Begin(1, 0);
        gauntlet.Begin(0, 3);

        gauntlet.State.Stage.ShouldBe(TrialStage.Idle);
    }

    /// <summary>A trial taken over from another machine goes on from where it was.</summary>
    [Test]
    public void GoesOnFromAReport()
    {
        Gauntlet gauntlet = new();

        gauntlet.Adopt(new TrialState(1, 1, 3, TrialStage.Gathering, 12));

        gauntlet.Step(false, 2).ShouldBeFalse();
        gauntlet.Step(false, 1.1).ShouldBeTrue();
        gauntlet.State.Wave.ShouldBe(2);
    }

    /// <summary>Each trial is opened by winning the one before it.</summary>
    [Test]
    public void OpensTrialsInOrder()
    {
        trials.All.Select(trial => trial.Tier).ShouldBe([1, 2, 3, 4]);
        new[] { 1, 2, 3, 4 }.Select(trials.Unlocked).ShouldBe([true, false, false, false]);

        trials.Win(1, 40);

        new[] { 1, 2, 3, 4 }.Select(trials.Unlocked).ShouldBe([true, true, false, false]);
    }

    /// <summary>The Moot opens when a banner has been chosen, not by winning what came before, and winning it is remembered.</summary>
    [Test]
    public void OpensTheMootByTheStory()
    {
        Story story = new(satchel);
        Trials told = new(satchel, charms, story);
        trials.Win(1, 40);
        trials.Win(2, 40);
        trials.Win(3, 40);

        trials.Unlocked(4).ShouldBeFalse();
        told.Unlocked(4).ShouldBeFalse();

        story.Set("moot:champion");
        told.Unlocked(4).ShouldBeTrue();
        story.Has("moot:won").ShouldBeFalse();

        told.Win(4, 90).ShouldNotBeNull();
        story.Has("moot:won").ShouldBeTrue();
    }

    /// <summary>The first win pays in full, later ones a quarter, and only the quickest time is kept.</summary>
    [Test]
    public void PaysMostForTheFirstWin()
    {
        int carried = satchel.Count("healing");
        TrialReward first = trials.Win(1, 40.2)!;

        (first.Coins, first.Experience, first.First, first.Fastest).ShouldBe((60, 120, true, true));
        (satchel.Coins, satchel.Experience, satchel.Count("healing")).ShouldBe((60, 120, carried + 3));
        trials.Best(1).ShouldBe(41);

        TrialReward slower = trials.Win(1, 50)!;
        (slower.Coins, slower.Experience, slower.First, slower.Fastest, slower.Items.Count).ShouldBe((15, 30, false, false, 0));
        trials.Best(1).ShouldBe(41);

        trials.Win(1, 30)!.Fastest.ShouldBeTrue();
        (trials.Best(1), trials.Wins(1), satchel.Count("healing")).ShouldBe((30, 3, carried + 3));
        trials.Win(9, 1).ShouldBeNull();
    }

    /// <summary>The champion's trial crowns its first winner with a charm that softens harm.</summary>
    [Test]
    public void CrownsTheChampion()
    {
        trials.Win(3, 90)!.Charm.ShouldBe(Charm.Laurel);
        trials.Win(3, 90)!.Charm.ShouldBeNull();

        (charms.Owned(Charm.Laurel), charms.Worn(Charm.Laurel)).ShouldBe((true, true));
        charms.Enhance(Boons.None, 1).Taken.ShouldBe(0.85f, 0.001f);
        charms.Toggle(Charm.Laurel);
        charms.Enhance(Boons.None, 1).Taken.ShouldBe(1);
    }

    /// <summary>The gong lists only the trials opened, keeps the charm a secret and says which was struck for.</summary>
    [Test]
    public void OffersTheTrialsAtTheGong()
    {
        TrialMenu menu = new(trials);
        List<int> chosen = [];
        menu.Chosen += chosen.Add;
        menu.Open();

        menu.Header.ShouldBeEmpty();
        menu.Rows.Select(row => row.Value).ShouldBe(["open", string.Empty]);
        menu.Accept().ShouldBeFalse();
        chosen.ShouldBe([1]);

        trials.Win(1, 75);
        trials.Win(2, 80);
        menu.Rows[0].Detail.ShouldContain("Quickest: 1:15.");
        menu.Rows.Select(row => row.Value).ShouldBe(["won", "won", "open", string.Empty]);
        menu.Rows[2].Detail.ShouldNotContain("Laurel");
    }
}
