namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks how a conversation moves through its script.</summary>
internal sealed class ConversationTests(Node testScene) : TestClass(testScene)
{
    private readonly DialogueSpeaker speaker = new()
    {
        Name = "Test",
        Start = "hello",
        Again = "again",
        Nodes = new Dictionary<string, DialogueNode>
        {
            ["hello"] = new() { Lines = ["One.", "Two."], Choices = [new() { Text = "More", Goto = "more" }, new() { Text = "Bye" }] },
            ["more"] = new() { Lines = ["Three."], Goto = "last" },
            ["last"] = new() { Lines = ["Four."] },
            ["again"] = new() { Lines = ["Back."] },
        },
    };

    private Conversation Begun()
    {
        Conversation conversation = new();
        conversation.Begin("test", speaker);
        return conversation;
    }

    /// <summary>Replies appear only under a node's last line, and lead on through to the end.</summary>
    [Test]
    public void ReadsLinesThenFollowsTheReply()
    {
        Conversation conversation = Begun();
        conversation.Name.ShouldBe("Test");
        conversation.Line.ShouldBe("One.");
        conversation.Choices.ShouldBeEmpty();
        conversation.Advance();
        conversation.Line.ShouldBe("Two.");
        conversation.Choices.Count.ShouldBe(2);

        conversation.Advance();
        conversation.Line.ShouldBe("Three.");
        conversation.Advance();
        conversation.Line.ShouldBe("Four.");
        conversation.Advance();

        conversation.Active.ShouldBeFalse();
        conversation.Line.ShouldBeEmpty();
        conversation.Advance();
        conversation.Active.ShouldBeFalse();
    }

    /// <summary>The highlight wraps, ignores replies that are not there, and decides where to go.</summary>
    [Test]
    public void ChoosesTheHighlightedReply()
    {
        Conversation conversation = Begun();
        conversation.Move(1);
        conversation.Selected.ShouldBe(0);
        conversation.Advance();

        conversation.Move(-1);
        conversation.Selected.ShouldBe(1);
        conversation.Move(1);
        conversation.Selected.ShouldBe(0);
        conversation.Select(5);
        conversation.Selected.ShouldBe(0);
        conversation.Select(1);
        conversation.Advance();

        conversation.Active.ShouldBeFalse();
    }

    /// <summary>Someone already met greets differently, and each character is remembered separately.</summary>
    [Test]
    public void RemembersWhoHasBeenMet()
    {
        Conversation conversation = Begun();
        conversation.Leave();
        conversation.Begin("test", speaker);
        conversation.Line.ShouldBe("Back.");

        conversation.Begin("other", speaker);
        conversation.Line.ShouldBe("One.");
        conversation.Begin("other", speaker with { Again = null });
        conversation.Line.ShouldBe("One.");
    }

    /// <summary>Who has been met can be read, and replaced when another saved game is taken up.</summary>
    [Test]
    public void RecallsWhoWasMet()
    {
        Conversation conversation = Begun();
        conversation.Met.ShouldBe(["test"]);

        conversation.Recall(["other"]);

        conversation.Active.ShouldBeFalse();
        conversation.Met.ShouldBe(["other"]);
        conversation.Begin("test", speaker);
        conversation.Line.ShouldBe("One.");
        conversation.Begin("other", speaker);
        conversation.Line.ShouldBe("Back.");
    }

    /// <summary>A reply is offered only while the story holds what it asks, and choosing one changes the story.</summary>
    [Test]
    public void OffersAndAppliesRepliesByTheStory()
    {
        Satchel satchel = new();
        Story story = new(satchel);
        DialogueSpeaker told = speaker with
        {
            Nodes = new Dictionary<string, DialogueNode>
            {
                ["hello"] = new()
                {
                    Lines = ["Choose."],
                    Choices =
                    [
                        new() { Text = "Hidden", Goto = "last", If = ["secret"] },
                        new() { Text = "Pledge", Goto = "last", If = ["!sworn:league"], Sets = ["sworn:league", "+oaths"], Shift = new Dictionary<string, int> { ["league"] = 2 } },
                    ],
                },
                ["last"] = new() { Lines = ["Done."] },
                ["again"] = new() { Lines = ["Back."] },
            },
        };
        Conversation conversation = new(story);
        conversation.Begin("test", told);
        conversation.Choices.Select(choice => choice.Text).ShouldBe(["Pledge"]);

        story.Set("secret");
        conversation.Choices.Select(choice => choice.Text).ShouldBe(["Hidden", "Pledge"]);

        conversation.Select(1);
        conversation.Advance();

        (story.Has("sworn:league"), story.Standing(Faction.League), satchel.Level("count:oaths")).ShouldBe((true, 2, 1));
        conversation.Line.ShouldBe("Done.");
    }

    /// <summary>Talk opens where the story says it should, ahead of the usual greeting, and a node can send it on by the story.</summary>
    [Test]
    public void OpensAndBranchesByTheStory()
    {
        Satchel satchel = new();
        Story story = new(satchel);
        DialogueSpeaker told = speaker with
        {
            Openings = [new() { If = ["news"], Goto = "news" }],
            Nodes = new Dictionary<string, DialogueNode>(speaker.Nodes)
            {
                ["news"] = new() { Lines = ["News."], Sets = ["heard"], Branches = [new() { If = ["heard", "good"], Goto = "good" }], Goto = "last" },
                ["good"] = new() { Lines = ["Good."] },
            },
        };
        Conversation conversation = new(story);
        conversation.Begin("test", told);
        conversation.Line.ShouldBe("One.");
        conversation.Leave();

        story.Set("news");
        conversation.Begin("test", told);
        conversation.Line.ShouldBe("News.");
        story.Has("heard").ShouldBeTrue();
        conversation.Advance();
        conversation.Line.ShouldBe("Four.");
        conversation.Leave();

        story.Set("good");
        conversation.Begin("test", told);
        conversation.Advance();
        conversation.Line.ShouldBe("Good.");
    }
}
