namespace Markwardt.PixelSidescroller;

/// <summary>The rules of quests: what is on offer, what counts towards each, and what reporting one gives.</summary>
internal interface IQuestLog
{
    /// <summary>Gets or sets the quests there are.</summary>
    QuestList List { get; set; }

    /// <summary>Gets how far a quest has got.</summary>
    /// <param name="quest">The quest.</param>
    /// <returns>Its state.</returns>
    QuestState State(Quest quest);

    /// <summary>Gets how much of a quest's task is done.</summary>
    /// <param name="quest">The quest.</param>
    /// <returns>From 0 to the number asked for.</returns>
    int Progress(Quest quest);

    /// <summary>Gets the quests under way, those ready to report first.</summary>
    /// <returns>The quests.</returns>
    IReadOnlyList<Quest> Current();

    /// <summary>Takes a quest on; ignored unless it is on offer.</summary>
    /// <param name="id">The quest.</param>
    /// <returns>The quest taken on, or null.</returns>
    Quest? Accept(string id);

    /// <summary>Counts a fallen enemy towards the quests under way.</summary>
    /// <param name="kind">The sort of enemy.</param>
    void Record(EnemyKind kind);

    /// <summary>Gets what a character has for the player, which is what is shown over their head.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Ready, offered or under way in that order of weight, or locked for nothing.</returns>
    QuestState Marker(string character);

    /// <summary>Gets whether a quest under way sends the player to a character.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether they are what a visit is after.</returns>
    bool Sought(string character);

    /// <summary>Gets whether a quest under way still needs enemies of a kind brought down.</summary>
    /// <param name="kind">The sort of enemy.</param>
    /// <returns>Whether felling one would count.</returns>
    bool Hunted(EnemyKind kind);

    /// <summary>Records how deep a trip down the Old Workings has got, for the quests that ask it.</summary>
    /// <param name="depth">The chambers cleared on the trip.</param>
    void Delved(int depth);

    /// <summary>Works a character's quests into what they say. A quest ready to report to them is rewarded.</summary>
    /// <param name="character">The character.</param>
    /// <param name="speaker">What they say otherwise.</param>
    /// <returns>What they say now.</returns>
    QuestGreeting Greet(string character, DialogueSpeaker speaker);

    /// <summary>Words what a quest gives.</summary>
    /// <param name="quest">The quest.</param>
    /// <returns>Its rewards, separated by commas.</returns>
    string Describe(Quest quest);
}

/// <inheritdoc cref="IQuestLog" />
internal sealed class QuestLog(ISatchel satchel, IWorkshop workshop, IStory? story = null, ICharms? charms = null) : IQuestLog
{
    /// <inheritdoc />
    public QuestList List { get; set; } = new() { Quests = [] };

    /// <inheritdoc />
    public QuestState State(Quest quest)
    {
        if (satchel.Completed(quest.Id))
        {
            return QuestState.Done;
        }

        if (satchel.Tracked(quest.Id) is not null)
        {
            return Progress(quest) >= quest.Objective.Count ? QuestState.Ready : QuestState.Active;
        }

        return (quest.After is null || satchel.Completed(quest.After)) && (story?.Holds(quest.Requires) ?? quest.Requires.Count == 0) ? QuestState.Offered : QuestState.Locked;
    }

    /// <inheritdoc />
    public int Progress(Quest quest)
    {
        if (satchel.Completed(quest.Id))
        {
            return quest.Objective.Count;
        }

        if (satchel.Tracked(quest.Id) is not int counted)
        {
            return 0;
        }

        int done = quest.Objective.Kind switch
        {
            ObjectiveKind.Collect => satchel.Count(quest.Objective.Target),
            ObjectiveKind.Defeat or ObjectiveKind.Delve => counted,
            ObjectiveKind.Flag => quest.Objective.Target.Split(',').Count(flag => story?.Has(flag.Trim()) == true),
            ObjectiveKind.Arrive => satchel.Visited(quest.Objective.Target) ? quest.Objective.Count : 0,
            _ => quest.Objective.Count,
        };
        return Math.Clamp(done, 0, quest.Objective.Count);
    }

    /// <inheritdoc />
    public IReadOnlyList<Quest> Current()
        => [.. List.Quests.Where(quest => State(quest) is QuestState.Active or QuestState.Ready).OrderByDescending(State)];

    /// <inheritdoc />
    public Quest? Accept(string id)
    {
        Quest? quest = List.Quests.FirstOrDefault(quest => quest.Id == id);
        if (quest is null || State(quest) != QuestState.Offered)
        {
            return null;
        }

        satchel.Track(id, 0);
        return quest;
    }

    /// <inheritdoc />
    public void Record(EnemyKind kind)
    {
        foreach (Quest quest in Current().Where(quest => quest.Objective.Kind == ObjectiveKind.Defeat && quest.Objective.Target == kind.ToString()))
        {
            satchel.Track(quest.Id, Math.Min((satchel.Tracked(quest.Id) ?? 0) + 1, quest.Objective.Count));
        }
    }

    /// <inheritdoc />
    public void Delved(int depth)
    {
        foreach (Quest quest in Current().Where(quest => quest.Objective.Kind == ObjectiveKind.Delve))
        {
            satchel.Track(quest.Id, Math.Clamp(depth, satchel.Tracked(quest.Id) ?? 0, quest.Objective.Count));
        }
    }

    /// <inheritdoc />
    public QuestState Marker(string character)
        => Reportable(character) is not null ? QuestState.Ready
            : Offering(character) is not null ? QuestState.Offered
            : Awaited(character) is not null ? QuestState.Active
            : QuestState.Locked;

    /// <inheritdoc />
    public bool Sought(string character)
        => Current().Any(quest => quest.Objective.Kind == ObjectiveKind.Visit && quest.ReportsTo == character);

    /// <inheritdoc />
    public bool Hunted(EnemyKind kind)
        => Current().Any(quest => quest.Objective.Kind == ObjectiveKind.Defeat && quest.Objective.Target == kind.ToString() && State(quest) == QuestState.Active);

    /// <inheritdoc />
    public QuestGreeting Greet(string character, DialogueSpeaker speaker)
    {
        // Ordinary talk stays within reach, through the part that asks what else there is where one is written.
        string chat = speaker.Nodes.ContainsKey("menu") ? "menu" : speaker.Again ?? speaker.Start;
        Dictionary<string, DialogueNode> nodes = new(speaker.Nodes);
        Quest? completed = Reportable(character);
        if (completed is not null)
        {
            Complete(completed);
        }

        Quest? offered = Offering(character);
        if (offered is not null)
        {
            nodes["quest_offer"] = new DialogueNode
            {
                Lines = offered.Offer,
                Choices =
                [
                    new DialogueChoice { Text = offered.Accept, Goto = "quest_accepted", Accepts = offered.Id },
                    new DialogueChoice { Text = "Let's talk of something else.", Goto = chat },
                    new DialogueChoice { Text = "Not now." },
                ],
            };
            nodes["quest_accepted"] = new DialogueNode { Lines = offered.Accepted };
        }

        string? start = offered is not null ? "quest_offer" : null;
        if (completed is not null)
        {
            nodes["quest_thanks"] = new DialogueNode { Lines = completed.Thanks, Goto = completed.Scene is not null && nodes.ContainsKey(completed.Scene) ? completed.Scene : start };
            start = "quest_thanks";
        }
        else if (start is null && Awaited(character) is Quest waiting)
        {
            nodes["quest_waiting"] = new DialogueNode { Lines = waiting.Waiting, Goto = chat };
            start = "quest_waiting";
        }

        return new QuestGreeting
        {
            Speaker = start is null ? speaker : speaker with { Start = start, Again = start, Nodes = nodes, Openings = [] },
            Completed = completed,
        };
    }

    /// <inheritdoc />
    public string Describe(Quest quest)
    {
        IReadOnlyDictionary<string, ItemInfo> items = workshop.Book.Items;
        List<string> parts = [.. quest.Reward.Items.Select(pair => $"{pair.Value} x {items[pair.Key].Name}")];
        parts.AddRange(quest.Reward.Upgrades.Select(id => $"{workshop.Book.Upgrades.First(upgrade => upgrade.Id == id).Name} +1"));
        if (quest.Reward.Recipe is string recipe)
        {
            parts.Add($"recipe: {items[recipe].Name}");
        }

        if (quest.Reward.Coins > 0)
        {
            parts.Add($"{quest.Reward.Coins} coins");
        }

        if (quest.Reward.Hound)
        {
            parts.Add("Biscuit at your heels");
        }

        if (quest.Reward.Charm is Charm charm && charms is not null)
        {
            parts.Add($"charm: {charms.Info(charm).Name}");
        }

        return string.Join(", ", parts);
    }

    private Quest? Reportable(string character)
        => List.Quests.FirstOrDefault(quest => quest.ReportsTo == character && State(quest) == QuestState.Ready);

    private Quest? Offering(string character)
        => List.Quests.FirstOrDefault(quest => quest.Giver == character && State(quest) == QuestState.Offered);

    // An errand to someone else is still awaited by whoever sent it, though there is nothing left to gather.
    private Quest? Awaited(string character)
        => List.Quests.FirstOrDefault(quest => quest.Giver == character && State(quest) is QuestState.Active or QuestState.Ready);

    private void Complete(Quest quest)
    {
        if (quest.Objective.Kind == ObjectiveKind.Collect)
        {
            satchel.Add(quest.Objective.Target, -quest.Objective.Count);
        }

        foreach ((string item, int amount) in quest.Reward.Items)
        {
            satchel.Add(item, amount);
        }

        foreach (ForgeUpgrade upgrade in workshop.Book.Upgrades.Where(upgrade => quest.Reward.Upgrades.Contains(upgrade.Id) && workshop.NextCost(upgrade) is not null))
        {
            satchel.Raise(upgrade.Id);
        }

        if (quest.Reward.Recipe is string recipe)
        {
            satchel.Discover(recipe);
        }

        if (quest.Reward.Coins > 0)
        {
            satchel.Earn(quest.Reward.Coins);
        }

        if (quest.Reward.Hound)
        {
            satchel.Raise(Hounds.Befriended);
        }

        if (quest.Reward.Charm is Charm charm)
        {
            charms?.Grant(charm);
        }

        story?.Apply(quest.Reward.Sets, quest.Reward.Shift);
        satchel.Complete(quest.Id);
    }
}
