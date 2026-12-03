namespace Markwardt.PixelSidescroller;

/// <summary>The journal: the quests under way, then those finished.</summary>
internal interface IJournalMenu : IMenu;

/// <inheritdoc cref="IJournalMenu" />
internal sealed class JournalMenu(IQuestLog log, IWorkshop workshop) : MenuBase, IJournalMenu
{
    /// <inheritdoc />
    public override string Title => "Journal";

    /// <inheritdoc />
    public override string Header => $"{Done().Count} of {log.List.Quests.Count} quests finished. People with ! over their heads have more.";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows
        =>
        [
            .. log.Current().Select(Line),
            .. Done().Select(Line),
            new MenuRow { Label = "Close", Action = "Close" },
        ];

    private IReadOnlyList<Quest> Done() => [.. log.List.Quests.Where(quest => log.State(quest) == QuestState.Done)];

    private MenuRow Line(Quest quest)
    {
        QuestState state = log.State(quest);
        string next = state switch
        {
            QuestState.Done => "Finished.",
            QuestState.Ready => $"{quest.Report}.",
            _ => $"{quest.Goal}: {log.Progress(quest)} of {quest.Objective.Count}.",
        };
        return new MenuRow
        {
            Label = quest.Name,
            Value = state switch
            {
                QuestState.Done => "done",
                QuestState.Ready => "report",
                _ => $"{log.Progress(quest)} / {quest.Objective.Count}",
            },
            Icon = quest.Objective.Kind == ObjectiveKind.Collect ? workshop.Book.Items[quest.Objective.Target].Icon : null,
            Detail = $"{quest.Summary}\n\n{next}\n\nReward: {log.Describe(quest)}.",
            Choose = () => string.Empty,
        };
    }
}
