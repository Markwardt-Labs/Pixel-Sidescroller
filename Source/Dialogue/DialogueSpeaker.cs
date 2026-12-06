namespace Markwardt.PixelSidescroller;

/// <summary>One character's side of their conversations.</summary>
internal sealed record DialogueSpeaker
{
    /// <summary>Gets the name shown to the player.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the node the first conversation starts at.</summary>
    public required string Start { get; init; }

    /// <summary>Gets the node later conversations start at, or null to start the same way every time.</summary>
    public string? Again { get; init; }

    /// <summary>Gets the parts of the conversation by name.</summary>
    public required IReadOnlyDictionary<string, DialogueNode> Nodes { get; init; }

    /// <summary>Gets what they teach, or null when they train nobody.</summary>
    public DialogueLesson? Lesson { get; init; }

    /// <summary>Gets the nodes to open on instead of the first or the later one when their conditions hold, the first that does.</summary>
    public IReadOnlyList<DialogueBranch> Openings { get; init; } = [];

    /// <summary>
    /// Gets the speaker as they are to someone still to be taught: where talk is opened or returned to, the lesson can
    /// be asked for, just before the reply that takes leave.
    /// </summary>
    /// <param name="known">Whether the player has discovered a trait already.</param>
    /// <returns>This speaker when there is nothing left to teach, otherwise one offering the lesson.</returns>
    public DialogueSpeaker Teaching(Func<Trait, bool> known)
    {
        if (Lesson is not DialogueLesson lesson || lesson.Traits.All(known))
        {
            return this;
        }

        string chat = Nodes.ContainsKey("menu") ? "menu" : Again ?? Start;
        Dictionary<string, DialogueNode> nodes = new(Nodes) { ["lesson"] = new DialogueNode { Lines = lesson.Lines, Goto = chat } };
        DialogueChoice ask = new() { Text = lesson.Ask, Goto = "lesson", Teaches = lesson.Traits };
        foreach (string name in new[] { Start, Again, "menu" }.OfType<string>().Distinct())
        {
            if (nodes.TryGetValue(name, out DialogueNode? node) && node.Choices.Count > 0)
            {
                nodes[name] = node with { Choices = [.. node.Choices.SkipLast(1), ask, node.Choices[^1]] };
            }
        }

        return this with { Nodes = nodes };
    }
}
