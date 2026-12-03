namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Drives the conversation panel with scripted input.</summary>
internal sealed class DialogueBoxTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> pressed = [];
    private readonly DialogueSpeaker speaker = new()
    {
        Name = "Test",
        Start = "hello",
        Nodes = new Dictionary<string, DialogueNode>
        {
            ["hello"] = new() { Lines = ["A line long enough to take a while to write out."], Choices = [new() { Text = "More", Goto = "more" }, new() { Text = "Bye" }] },
            ["more"] = new() { Lines = ["Done."] },
        },
    };

    private DialogueBox box = null!;
    private int closes;

    /// <summary>Opens a fresh panel.</summary>
    [Setup]
    public void Open()
    {
        pressed.Clear();
        closes = 0;
        box = new DialogueBox
        {
            Conversation = new Conversation(),
            Up = Input("up"),
            Down = Input("down"),
            Accept = Input("accept"),
            Interact = Input("interact"),
            Back = Input("back"),
        };
        box.Closed += () => closes++;
        TestScene.AddChild(box);
        box.Open("test", speaker);
        Step();
    }

    /// <summary>Removes the panel.</summary>
    [Cleanup]
    public void Remove() => box.Free();

    /// <summary>A line is written out over time, and the first press finishes it before replies appear.</summary>
    [Test]
    public void WritesTheLineThenOffersReplies()
    {
        Label line = Find<Label>("Line");
        Step();
        line.VisibleCharacters.ShouldBeGreaterThan(0);
        line.VisibleCharacters.ShouldBeLessThan(line.Text.Length);
        Find<Button>("Reply0").Visible.ShouldBeFalse();

        Press("accept");

        box.LineShown.ShouldBeTrue();
        line.VisibleCharacters.ShouldBe(-1);
        Find<Label>("Speaker").Text.ShouldBe("Test");
        Find<Button>("Reply0").Text.ShouldBe("More");
        Find<Button>("Reply0").ThemeTypeVariation.ToString().ShouldBe("RowSelected");
        Find<Button>("Reply1").Visible.ShouldBeTrue();
        Find<Button>("Reply2").Visible.ShouldBeFalse();
    }

    /// <summary>Replies are chosen with the keys, and the end of the script closes the panel.</summary>
    [Test]
    public void ChoosesRepliesAndCloses()
    {
        Press("interact");
        Press("down");
        Press("up");
        Press("interact");
        Find<Label>("Line").Text.ShouldBe("Done.");

        Press("accept");
        Press("accept");

        box.Visible.ShouldBeFalse();
        closes.ShouldBe(1);
    }

    /// <summary>The reply given is reported, and talking and choosing are heard.</summary>
    [Test]
    public void ReportsTheReplyGiven()
    {
        List<DialogueChoice> given = [];
        List<Sound> heard = [];
        Sounds sounds = new();
        sounds.Played += heard.Add;
        box.Sounds = sounds;
        box.Replied += given.Add;

        Press("accept");
        Press("down");
        given.ShouldBeEmpty();
        Press("accept");

        given.Select(choice => choice.Text).ShouldBe(["Bye"]);
        heard.ShouldBe([Sound.MenuMove, Sound.Talk]);
    }

    /// <summary>Walking away closes the panel at once.</summary>
    [Test]
    public void LeavesOnRequest()
    {
        Press("back");

        box.Visible.ShouldBeFalse();
        box.Conversation!.Active.ShouldBeFalse();
        closes.ShouldBe(1);
    }

    /// <summary>The mouse finishes a line and picks replies, but a click beside the replies gives none.</summary>
    [Test]
    public void RespondsToTheMouse()
    {
        Control panel = Find<Control>("Panel");
        InputEventMouseButton release = new() { ButtonIndex = MouseButton.Left, Pressed = false };
        panel.EmitSignal(Control.SignalName.GuiInput, release);
        box.LineShown.ShouldBeTrue();
        panel.EmitSignal(Control.SignalName.GuiInput, release);
        Find<Label>("Line").Text.ShouldStartWith("A line");

        Find<Button>("Reply1").EmitSignal(Control.SignalName.MouseEntered);
        Find<Button>("Reply1").ThemeTypeVariation.ToString().ShouldBe("RowSelected");
        Find<Button>("Reply1").EmitSignal(BaseButton.SignalName.Pressed);

        box.Visible.ShouldBeFalse();
    }

    /// <summary>The speaker's face is shown when there is one, and the words make room for it.</summary>
    [Test]
    public void ShowsAFaceWhenThereIsOne()
    {
        Label line = Find<Label>("Line");
        float without = line.Position.X;
        Find<Control>("Portrait").Visible.ShouldBeFalse();

        box.Open("test", speaker, new PlaceholderTexture2D());

        Find<Control>("Portrait").Visible.ShouldBeTrue();
        line.Position.X.ShouldBeGreaterThan(without);
    }

    /// <summary>The press that started the conversation does not also move it on.</summary>
    [Test]
    public void IgnoresInputInTheStepItOpens()
    {
        box.Open("test", speaker);
        Press("interact");

        box.LineShown.ShouldBeFalse();
    }

    private T Find<T>(string name)
        where T : Node
        => (T)box.FindChild(name, true, false);

    private void Step() => box._PhysicsProcess(1.0 / 60);

    private void Press(string name)
    {
        pressed.Add(name);
        Step();
        pressed.Remove(name);
    }

    private IInput Input(string name)
    {
        Mock<IInput> input = new Mock<IInput>();
        input.Setup(i => i.IsJustPressed()).Returns(() => pressed.Contains(name));
        return input.Object;
    }
}
