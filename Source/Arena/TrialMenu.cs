namespace Markwardt.PixelSidescroller;

/// <summary>What the gong in the pit offers.</summary>
internal interface ITrialMenu : IMenu
{
    /// <summary>Occurs when a trial is chosen.</summary>
    event Action<int>? Chosen;
}

/// <inheritdoc cref="ITrialMenu" />
internal sealed class TrialMenu(ITrials trials) : MenuBase, ITrialMenu
{
    /// <inheritdoc />
    public event Action<int>? Chosen;

    /// <inheritdoc />
    public override string Title => "The trial gong";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows => [.. trials.All.Where(trial => trials.Unlocked(trial.Tier)).Select(Line), new MenuRow { Label = "Close", Action = "Close" }];

    private MenuRow Line(TrialInfo trial)
    {
        int wins = trials.Wins(trial.Tier);
        string pay = wins == 0
            ? $"The first win pays {trial.Coins} coins, {trial.Experience} XP{(trial.Items.Count > 0 ? ", goods" : string.Empty)}."
            : $"Won {wins} times. Winning again pays a little.";
        string record = trials.Best(trial.Tier) is int best ? $"\n\nQuickest: {best / 60}:{best % 60:00}." : string.Empty;
        return new MenuRow
        {
            Label = trial.Name,
            Value = wins > 0 ? "won" : "open",
            Detail = $"{trial.Description}\n\n{pay}{record}",
            Action = "Strike the gong",
            Closes = true,
            Choose = () =>
            {
                Chosen?.Invoke(trial.Tier);
                return string.Empty;
            },
        };
    }
}
