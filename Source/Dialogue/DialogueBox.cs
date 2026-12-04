namespace Markwardt.PixelSidescroller;

/// <summary>
/// The conversation panel. It sits at the top of the screen, clear of the characters, with the speaker's face beside
/// the line being written out and the replies under it.
/// </summary>
internal sealed partial class DialogueBox : Control
{
    private readonly List<Button> replies = [];
    private readonly double charactersPerSecond = 70;
    private readonly int replyCount = 5;
    private PanelContainer panel = null!;
    private Control frame = null!;
    private TextureRect face = null!;
    private Label speakerName = null!;
    private Label line = null!;
    private Label more = null!;
    private HBoxContainer keys = null!;
    private double revealed;
    private double clock;
    private bool opening;

    /// <summary>Raised when a conversation ends, however it ends.</summary>
    public event Action? Closed;

    /// <summary>Raised when the player gives a reply.</summary>
    public event Action<DialogueChoice>? Replied;

    /// <summary>Gets or sets where sound effects are asked for.</summary>
    [Inject]
    public ISounds? Sounds { get; set; }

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
        panel = this.Add(new PanelContainer { Name = "Panel", ThemeTypeVariation = "Frame", Position = new Vector2(40, 8), Size = new Vector2(560, 84) });
        panel.GuiInput += OnPanelInput;
        frame = this.Add(new Control { Name = "Portrait", MouseFilter = MouseFilterEnum.Ignore });
        frame.Add(new PanelContainer { ThemeTypeVariation = "SlotSelected", Position = new Vector2(48, 16), Size = new Vector2(52, 52), MouseFilter = MouseFilterEnum.Ignore });

        // Twice the size of the art, which is a whole multiple, so its pixels stay square.
        face = frame.Add(new TextureRect { Position = new Vector2(50, 18), Size = new Vector2(48, 48), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore });
        speakerName = this.Add(new Label { Name = "Speaker", ThemeTypeVariation = "Heading", Size = new Vector2(300, 14) });
        line = this.Add(new Label { Name = "Line", Size = new Vector2(470, 28), AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore });
        line.AddThemeFontSizeOverride("font_size", 10);
        more = this.Add(new Label { Name = "More", Text = "»", ThemeTypeVariation = "Heading", MouseFilter = MouseFilterEnum.Ignore });
        keys = this.Add(new HBoxContainer { Size = new Vector2(542, 12), Alignment = BoxContainer.AlignmentMode.End, MouseFilter = MouseFilterEnum.Ignore });
        keys.AddThemeConstantOverride("separation", 9);
        keys.AddChild(new KeyHint { Cap = "E", Text = "Continue" });
        keys.AddChild(new KeyHint { Cap = "Esc", Text = "Leave" });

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

        if (Conversation.Choices.Count > 0 && (Up?.IsJustPressed() == true || Down?.IsJustPressed() == true))
        {
            Conversation.Move(Up?.IsJustPressed() == true ? -1 : 1);
            Sounds?.Play(Sound.MenuMove);
        }

        clock += delta;
        revealed += charactersPerSecond * delta;
        Refresh();
    }

    /// <summary>Starts a conversation and shows the panel.</summary>
    /// <param name="id">Who with, as a key of <see cref="DialogueScript.Characters"/>.</param>
    /// <param name="speaker">What they have to say.</param>
    /// <param name="portrait">Their face, or null to show none.</param>
    public void Open(string id, DialogueSpeaker speaker, Texture2D? portrait = null)
    {
        if (Conversation is null)
        {
            return;
        }

        Conversation.Begin(id, speaker);
        Sounds?.Play(Sound.Talk);
        face.Texture = portrait;
        frame.Visible = portrait is not null;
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
            IReadOnlyList<DialogueChoice> choices = Conversation.Choices;
            if (choices.Count > 0)
            {
                Replied?.Invoke(choices[Conversation.Selected]);
            }

            Conversation.Advance();
            revealed = 0;
            Sounds?.Play(Sound.Talk);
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

        float left = frame.Visible ? 110 : 52;
        speakerName.Position = new Vector2(left, 15);
        speakerName.Text = Conversation.Name;
        line.Position = new Vector2(left, 32);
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
                replies[i].Text = choices[i].Text;
                replies[i].ThemeTypeVariation = i == Conversation.Selected ? "RowSelected" : "Row";
                replies[i].Position = new Vector2(left, 66 + (i * 17));
                replies[i].Size = new Vector2(588 - left, 16);
            }
        }

        // Sized for the replies to come, so the panel does not jump when they appear.
        float bottom = 8 + (choices.Count == 0 ? 84 : 76 + (choices.Count * 17));
        panel.Size = new Vector2(560, bottom - 8);
        keys.Position = new Vector2(48, bottom - 16);
        more.Position = new Vector2(580, bottom - 32 + (int)(clock * 2 % 2));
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
        Button button = new() { Name = $"Reply{index}", Alignment = HorizontalAlignment.Left, FocusMode = FocusModeEnum.None, ThemeTypeVariation = "Row" };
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
        return this.Add(button);
    }
}
