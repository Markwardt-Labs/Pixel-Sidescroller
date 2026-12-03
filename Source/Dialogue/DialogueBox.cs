namespace Markwardt.PixelSidescroller;

/// <summary>
/// The conversation panel. It sits at the top of the screen, clear of the characters, writes each line out and
/// lists the replies under it.
/// </summary>
internal sealed partial class DialogueBox : Control
{
    private readonly List<Button> replies = [];
    private readonly Color ink = Color.Color8(232, 224, 208);
    private readonly Color gold = Color.Color8(255, 214, 110);
    private readonly double charactersPerSecond = 70;
    private readonly int replyCount = 4;
    private ColorRect panel = null!;
    private Label speakerName = null!;
    private Label line = null!;
    private Label more = null!;
    private double revealed;
    private bool opening;

    /// <summary>Raised when a conversation ends, however it ends.</summary>
    public event Action? Closed;

    /// <summary>Gets or sets the conversation's state.</summary>
    [Inject]
    public IConversation? Conversation { get; set; }

    /// <summary>Gets or sets the input that highlights the reply above.</summary>
    [Inject(ActionKeys.MenuUp)]
    public IInput? Up { get; set; }

    /// <summary>Gets or sets the input that highlights the reply below.</summary>
    [Inject(ActionKeys.MenuDown)]
    public IInput? Down { get; set; }

    /// <summary>Gets or sets the input that moves the conversation on.</summary>
    [Inject(ActionKeys.MenuAccept)]
    public IInput? Accept { get; set; }

    /// <summary>Gets or sets the talking input, which also moves the conversation on.</summary>
    [Inject(ActionKeys.Interact)]
    public IInput? Interact { get; set; }

    /// <summary>Gets or sets the input that walks away.</summary>
    [Inject(ActionKeys.MenuClose)]
    public IInput? Back { get; set; }

    /// <summary>Gets whether the whole of the current line is on show.</summary>
    public bool LineShown => revealed >= (Conversation?.Line.Length ?? 0);

    /// <inheritdoc />
    public override void _Ready()
    {
        panel = Add(this, new ColorRect { Name = "Panel", Color = new Color(0.17f, 0.14f, 0.2f, 0.96f), Position = new Vector2(8, 6), Size = new Vector2(624, 70) });
        panel.GuiInput += OnPanelInput;
        speakerName = Add(this, Text(new Vector2(20, 11), new Vector2(300, 14)));
        speakerName.Name = "Speaker";
        speakerName.Modulate = gold;
        Label hint = Add(this, Text(new Vector2(320, 11), new Vector2(300, 14)));
        hint.Text = "E / Enter: continue    Esc: leave";
        hint.HorizontalAlignment = HorizontalAlignment.Right;
        hint.Modulate = new Color(ink, 0.55f);
        hint.AddThemeFontSizeOverride("font_size", 9);
        line = Add(this, Text(new Vector2(20, 28), new Vector2(600, 30)));
        line.Name = "Line";
        line.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        more = Add(this, Text(new Vector2(610, 60), new Vector2(16, 14)));
        more.Text = ">";
        more.Modulate = gold;

        for (int i = 0; i < replyCount; i++)
        {
            replies.Add(Reply(i));
        }

        Visible = false;
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (!Visible || Conversation is null)
        {
            return;
        }

        // The press that started the conversation is still "just pressed" during the step it started in.
        if (opening)
        {
            opening = false;
            return;
        }

        if (Back?.IsJustPressed() == true)
        {
            Conversation.Leave();
            Close();
            return;
        }

        if (Accept?.IsJustPressed() == true || Interact?.IsJustPressed() == true)
        {
            Continue();
            return;
        }

        if (Up?.IsJustPressed() == true)
        {
            Conversation.Move(-1);
        }
        else if (Down?.IsJustPressed() == true)
        {
            Conversation.Move(1);
        }

        revealed += charactersPerSecond * delta;
        Refresh();
    }

    /// <summary>Starts a conversation and shows the panel.</summary>
    /// <param name="id">Who with, as a key of <see cref="DialogueScript.Characters"/>.</param>
    /// <param name="speaker">What they have to say.</param>
    public void Open(string id, DialogueSpeaker speaker)
    {
        if (Conversation is null)
        {
            return;
        }

        Conversation.Begin(id, speaker);
        Visible = true;
        opening = true;
        revealed = 0;
        Refresh();
    }

    // The first press finishes writing the line; the next one moves on.
    private void Continue()
    {
        if (Conversation is null)
        {
            return;
        }

        if (!LineShown)
        {
            revealed = Conversation.Line.Length;
        }
        else
        {
            Conversation.Advance();
            revealed = 0;
        }

        if (!Conversation.Active)
        {
            Close();
            return;
        }

        Refresh();
    }

    private void Close()
    {
        Visible = false;
        Closed?.Invoke();
    }

    private void Refresh()
    {
        if (Conversation is null || !Conversation.Active)
        {
            return;
        }

        speakerName.Text = Conversation.Name;
        line.Text = Conversation.Line;
        line.VisibleCharacters = LineShown ? -1 : (int)revealed;
        IReadOnlyList<DialogueChoice> choices = Conversation.Choices;
        more.Visible = LineShown && choices.Count == 0;
        for (int i = 0; i < replies.Count; i++)
        {
            bool offered = LineShown && i < choices.Count;
            replies[i].Visible = offered;
            if (offered)
            {
                bool selected = i == Conversation.Selected;
                replies[i].Text = $"{(selected ? ">" : "  ")} {choices[i].Text}";
                replies[i].Modulate = selected ? gold : ink;
            }
        }

        // Sized for the replies to come, so the panel does not jump when they appear.
        panel.Size = new Vector2(panel.Size.X, choices.Count == 0 ? 70 : 62 + (choices.Count * 16));
    }

    private void OnPanelInput(InputEvent @event)
    {
        // On release, so the click's "attack" press is over before the player can act again.
        bool click = @event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false };

        // A click beside the replies gives none of them.
        if (click && (!LineShown || Conversation?.Choices.Count == 0))
        {
            Continue();
        }
    }

    private Button Reply(int index)
    {
        Button button = new() { Name = $"Reply{index}", Position = new Vector2(24, 62 + (index * 16)), Alignment = HorizontalAlignment.Left, FocusMode = FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", 10);
        foreach (string state in new[] { "normal", "hover", "pressed" })
        {
            button.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }

        button.MouseEntered += () =>
        {
            Conversation?.Select(index);
            Refresh();
        };
        button.Pressed += () =>
        {
            Conversation?.Select(index);
            Continue();
        };
        Add(this, button);
        button.Size = new Vector2(592, 15);
        return button;
    }

    private Label Text(Vector2 position, Vector2 size)
    {
        Label label = new() { Position = position, Size = size };
        label.AddThemeFontSizeOverride("font_size", 10);
        label.AddThemeConstantOverride("line_spacing", 0);
        return label;
    }

    private T Add<T>(Node parent, T child)
        where T : Node
    {
        parent.AddChild(child);
        return child;
    }
}
