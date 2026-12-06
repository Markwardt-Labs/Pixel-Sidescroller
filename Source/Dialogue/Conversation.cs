namespace Markwardt.PixelSidescroller;

/// <summary>Where a conversation has got to, and who the player has already met.</summary>
internal interface IConversation
{
    /// <summary>Gets whether a conversation is under way.</summary>
    bool Active { get; }

    /// <summary>Gets the name of who is speaking.</summary>
    string Name { get; }

    /// <summary>Gets the line being said.</summary>
    string Line { get; }

    /// <summary>Gets the replies on offer, which is none until a node's last line.</summary>
    IReadOnlyList<DialogueChoice> Choices { get; }

    /// <summary>Gets the index of the highlighted reply.</summary>
    int Selected { get; }

    /// <summary>Gets the characters who have been talked to.</summary>
    IReadOnlyList<string> Met { get; }

    /// <summary>Gets or sets the story that conditions are read from and choices are written to.</summary>
    IStory? Story { get; set; }

    /// <summary>Ends any conversation and replaces who has been talked to.</summary>
    /// <param name="characters">The characters already met.</param>
    void Recall(IEnumerable<string> characters);

    /// <summary>Starts talking.</summary>
    /// <param name="id">Who with, as a key of <see cref="DialogueScript.Characters"/>.</param>
    /// <param name="speaker">What they have to say.</param>
    void Begin(string id, DialogueSpeaker speaker);

    /// <summary>Highlights a reply.</summary>
    /// <param name="index">Its index; ignored when there is no such reply.</param>
    void Select(int index);

    /// <summary>Moves the highlight, wrapping at the ends.</summary>
    /// <param name="step">Replies to move; negative is up.</param>
    void Move(int step);

    /// <summary>Gives the highlighted reply, or hears the next line.</summary>
    void Advance();

    /// <summary>Ends the conversation where it is.</summary>
    void Leave();
}

/// <inheritdoc cref="IConversation" />
internal sealed class Conversation(IStory? story = null) : IConversation
{
    private readonly HashSet<string> met = [];
    private DialogueSpeaker? speaker;
    private DialogueNode? node;
    private int line;

    /// <inheritdoc />
    public bool Active => node is not null;

    /// <inheritdoc />
    public string Name => speaker?.Name ?? string.Empty;

    /// <inheritdoc />
    public string Line => node?.Lines[line] ?? string.Empty;

    /// <inheritdoc />
    public IReadOnlyList<DialogueChoice> Choices => node is not null && line == node.Lines.Count - 1 ? [.. node.Choices.Where(choice => Story?.Holds(choice.If) ?? choice.If.Count == 0)] : [];

    /// <inheritdoc />
    public IStory? Story { get; set; } = story;

    /// <inheritdoc />
    public int Selected { get; private set; }

    /// <inheritdoc />
    public IReadOnlyList<string> Met => [.. met.Order()];

    /// <inheritdoc />
    public void Recall(IEnumerable<string> characters)
    {
        Leave();
        met.Clear();
        met.UnionWith(characters);
    }

    /// <inheritdoc />
    public void Begin(string id, DialogueSpeaker speaker)
    {
        this.speaker = speaker;
        bool known = !met.Add(id);
        string opening = known && speaker.Again is not null ? speaker.Again : speaker.Start;
        Enter(speaker.Openings.FirstOrDefault(branch => Story?.Holds(branch.If) == true)?.Goto ?? opening);
    }

    /// <inheritdoc />
    public void Select(int index)
    {
        if (index >= 0 && index < Choices.Count)
        {
            Selected = index;
        }
    }

    /// <inheritdoc />
    public void Move(int step)
    {
        if (Choices.Count > 0)
        {
            Selected = Mathf.PosMod(Selected + step, Choices.Count);
        }
    }

    /// <inheritdoc />
    public void Advance()
    {
        if (node is null)
        {
            return;
        }

        if (Choices.Count > 0)
        {
            DialogueChoice chosen = Choices[Selected];
            Story?.Apply(chosen.Sets, chosen.Shift);
            Enter(chosen.Goto);
        }
        else if (line < node.Lines.Count - 1)
        {
            line++;
        }
        else
        {
            Enter(node.Branches.FirstOrDefault(branch => Story?.Holds(branch.If) == true)?.Goto ?? node.Goto);
        }
    }

    /// <inheritdoc />
    public void Leave()
    {
        speaker = null;
        node = null;
        line = 0;
        Selected = 0;
    }

    private void Enter(string? name)
    {
        if (name is null || speaker is null)
        {
            Leave();
            return;
        }

        node = speaker.Nodes[name];
        line = 0;
        Selected = 0;
        Story?.Apply(node.Sets, new Dictionary<string, int>());
    }
}
