namespace Markwardt.PixelSidescroller;

/// <summary>The journal: the quests under way, then those finished.</summary>
internal interface IJournalMenu : IMenu;

/// <inheritdoc cref="IJournalMenu" />
internal sealed class JournalMenu(IQuestLog log, IWorkshop workshop, IStory? story = null) : MenuBase, IJournalMenu
{
    /// <inheritdoc />
    public override string Title => "Journal";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows
        =>
        [
            .. log.Current().Select(Line),
            .. log.List.Quests.Where(quest => log.State(quest) == QuestState.Done).Select(Line),
            .. (story?.Known ?? []).Select(Regard),
        ];

    private MenuRow Regard(Faction faction)
    {
        FactionInfo info = story!.Info(faction);
        return new MenuRow
        {
            Label = info.Name,
            Value = story.Sworn == faction ? $"{story.Stance(faction)}, sworn" : story.Stance(faction),
            Detail = info.Aim,
            Choose = () => string.Empty,
        };
    }

    private MenuRow Line(Quest quest)
    {
        QuestState state = log.State(quest);
        string next = state switch
        {
            QuestState.Done => "Finished.",
            QuestState.Ready => $"{quest.Report}.",
            _ => $"{quest.Goal}: {log.Progress(quest)} of {quest.Objective.Count}.",
        };
        // What a quest pays is only told once it has paid.
        string reward = state == QuestState.Done ? $"\n\nReward: {log.Describe(quest)}." : string.Empty;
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
            Detail = $"{quest.Summary}\n\n{next}{reward}",
            Choose = () => string.Empty,
        };
    }
}
