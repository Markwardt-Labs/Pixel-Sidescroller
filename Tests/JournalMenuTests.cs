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

    /// <summary>With nothing taken on there is only the way out, and a word on where to look.</summary>
    [Test]
    public void StartsEmpty()
    {
        menu.Rows.Select(row => row.Label).ShouldBe(["Close"]);
        menu.Header.ShouldStartWith("0 of 3");
        menu.Header.ShouldContain("!");
        menu.Accept().ShouldBeFalse();
    }

    /// <summary>Quests under way come first with their count, finished ones after.</summary>
    [Test]
    public void ListsQuestsWithTheirProgress()
    {
        log.Accept("herbs");
        satchel.Add("redleaf");
        satchel.Complete("word");

        menu.Rows.Select(row => (row.Label, row.Value)).ShouldBe([("The herbs", "1 / 3"), ("The word", "done"), ("Close", string.Empty)]);
        menu.Rows[0].Detail.ShouldContain("Count herbs: 1 of 3.");
        menu.Rows[0].Detail.ShouldContain("Reward: 2 x Healing draught.");
        menu.Rows[0].Icon.ShouldNotBeNull();
        menu.Rows[1].Detail.ShouldContain("Finished.");
        menu.Accept().ShouldBeTrue();

        satchel.Add("redleaf", 2);

        menu.Rows[0].Value.ShouldBe("report");
        menu.Rows[0].Detail.ShouldContain("Return the herbs.");
    }
}
