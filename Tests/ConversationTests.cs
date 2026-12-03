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
}
