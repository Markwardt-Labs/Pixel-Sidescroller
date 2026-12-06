namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the flags and standing the story is told with.</summary>
internal sealed class StoryTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Story story = null!;

    /// <summary>Starts with nothing decided.</summary>
    [Setup]
    public void Open()
    {
        satchel = new Satchel();
        story = new Story(satchel);
    }

    /// <summary>A flag can be set, put away and set again, and each change is a change worth saving.</summary>
    [Test]
    public void SetsAndPutsAwayFlags()
    {
        story.Has("a").ShouldBeFalse();
        int saved = satchel.Revision;

        story.Set("a");
        story.Set("a");
        story.Has("a").ShouldBeTrue();
        satchel.Revision.ShouldBeGreaterThan(saved);

        story.Clear("a");
        story.Clear("a");
        story.Has("a").ShouldBeFalse();
        story.Set("a");
        story.Has("a").ShouldBeTrue();
    }

    /// <summary>A list of changes sets, clears and counts, and shifts standing.</summary>
    [Test]
    public void AppliesChanges()
    {
        story.Set("old");
        story.Apply(["new", "-old", "+wards", "+wards"], new Dictionary<string, int> { ["league"] = 2, ["covenant"] = -1, ["nobody"] = 5 });

        (story.Has("new"), story.Has("old")).ShouldBe((true, false));
        satchel.Level("count:wards").ShouldBe(2);
        (story.Standing(Faction.League), story.Standing(Faction.Covenant), story.Standing(Faction.Wardens)).ShouldBe((2, -1, 0));
    }

    /// <summary>Standing is told in words, from hostile to devoted.</summary>
    [Test]
    public void NamesStanding()
    {
        story.Stance(Faction.Circle).ShouldBe("Neutral");
        story.Shift(Faction.Circle, 1);
        story.Stance(Faction.Circle).ShouldBe("Friendly");
        story.Shift(Faction.Circle, 2);
        story.Stance(Faction.Circle).ShouldBe("Trusted");
        story.Shift(Faction.Circle, 2);
        story.Stance(Faction.Circle).ShouldBe("Devoted");
        story.Shift(Faction.Circle, -7);
        story.Stance(Faction.Circle).ShouldBe("Wary");
        story.Shift(Faction.Circle, -1);
        story.Stance(Faction.Circle).ShouldBe("Hostile");
    }

    /// <summary>Conditions read flags, standing, coins, items, counts, quests and places, and every one must hold.</summary>
    [Test]
    public void HoldsConditions()
    {
        story.Holds([]).ShouldBeTrue();
        story.Holds("a").ShouldBeFalse();
        story.Holds("!a").ShouldBeTrue();

        story.Set("a");
        story.Shift(Faction.Wardens, 3);
        satchel.Earn(25);
        satchel.Add("iron", 2);
        satchel.Raise("count:wards");
        satchel.Track("q", 0);
        satchel.Visit("Cave");
        satchel.Complete("done");

        story.Holds(["a", "wardens>=3", "wardens>2", "wardens=3", "league<=0", "coins>=20", "item:iron>=2", "count:wards>=1", "active:q", "!active:done", "done:done", "visited:Cave", "!visited:Pit"]).ShouldBeTrue();
        story.Holds(["a", "wardens>=4"]).ShouldBeFalse();
        story.Holds(["a", "!a"]).ShouldBeFalse();
    }

    /// <summary>Whoever is sworn to is found by the flag, and a refusal counts as being sworn to none.</summary>
    [Test]
    public void KnowsWhoIsSwornTo()
    {
        story.Sworn.ShouldBeNull();
        story.Holds("sworn").ShouldBeFalse();

        story.Set("sworn:circle");
        story.Sworn.ShouldBe(Faction.Circle);
        story.Holds("sworn").ShouldBeTrue();

        story.Clear("sworn:circle");
        story.Set("sworn:none");
        story.Sworn.ShouldBeNull();
        story.Holds("sworn").ShouldBeTrue();
    }

    /// <summary>A hall is known once met, and each is described.</summary>
    [Test]
    public void KnowsWhichHallsWereMet()
    {
        story.Known.ShouldBeEmpty();
        story.Set("met:league");
        story.Set("met:wardens");
        story.Known.ShouldBe([Faction.Wardens, Faction.League]);
        story.Info(Faction.Covenant).Name.ShouldBe("The Ember Covenant");
        story.Info(Faction.Circle).Aim.ShouldNotBeEmpty();
    }

    /// <summary>Felling something is remembered by its kind.</summary>
    [Test]
    public void RemembersWhatWasFelled()
    {
        story.Holds("slain:Warden").ShouldBeFalse();
        story.Defeated(EnemyKind.Warden);
        story.Holds("slain:Warden").ShouldBeTrue();
    }
}
