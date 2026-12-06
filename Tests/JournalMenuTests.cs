namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks what the journal lists.</summary>
internal sealed class JournalMenuTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private QuestLog log = null!;
    private JournalMenu menu = null!;

    /// <summary>Opens a journal over the sample quests.</summary>
    [Setup]
    public async Task Open()
    {
        satchel = new Satchel();
        Workshop workshop = new(satchel, new Buffs()) { Book = await Books.Load() };
        log = new QuestLog(satchel, workshop) { List = SampleQuests.All };
        menu = new JournalMenu(log, workshop);
        menu.Open();
    }

    /// <summary>With nothing taken on there is nothing to see, not even how many quests there are.</summary>
    [Test]
    public void StartsEmpty()
    {
        menu.Rows.ShouldBeEmpty();
        menu.Header.ShouldBeEmpty();
        menu.Move(1);
        menu.Selected.ShouldBe(0);
        menu.Accept().ShouldBeTrue();
    }

    /// <summary>Quests under way come first with their count, finished ones after, and only those tell what was paid.</summary>
    [Test]
    public void ListsQuestsWithTheirProgress()
    {
        log.Accept("herbs");
        satchel.Add("redleaf");
        satchel.Complete("word");

        menu.Rows.Select(row => (row.Label, row.Value)).ShouldBe([("The herbs", "1 / 3"), ("The word", "done")]);
        menu.Rows[0].Detail.ShouldContain("Count herbs: 1 of 3.");
        menu.Rows[0].Detail.ShouldNotContain("Reward");
        menu.Rows[1].Detail.ShouldContain("Reward: ");
        menu.Rows[0].Icon.ShouldNotBeNull();
        menu.Rows[1].Detail.ShouldContain("Finished.");
        menu.Accept().ShouldBeTrue();

        satchel.Add("redleaf", 2);

        menu.Rows[0].Value.ShouldBe("report");
        menu.Rows[0].Detail.ShouldContain("Return the herbs.");
    }

    /// <summary>The halls met are listed after the quests with how they regard you, and nothing of the rest.</summary>
    [Test]
    public async Task ListsTheHallsMet()
    {
        Story story = new(satchel);
        Workshop workshop = new(satchel, new Buffs()) { Book = await Books.Load() };
        JournalMenu told = new(log, workshop, story);
        told.Open();
        told.Rows.ShouldBeEmpty();

        story.Set("met:circle");
        story.Set("met:league");
        story.Shift(Faction.Circle, 3);
        told.Open();
        told.Rows.Select(row => (row.Label, row.Value)).ShouldBe([("The Lantern League", "Neutral"), ("The Pale Circle", "Trusted")]);

        story.Set("sworn:circle");
        told.Open();
        told.Rows[1].Value.ShouldBe("Trusted, sworn");
        told.Rows[1].Detail.ShouldBe(story.Info(Faction.Circle).Aim);
    }
}
