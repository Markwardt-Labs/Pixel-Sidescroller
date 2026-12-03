namespace Markwardt.PixelSidescroller;

/// <summary>The anvil: one line for each upgrade.</summary>
internal interface IForgeMenu : IMenu;

/// <inheritdoc cref="IForgeMenu" />
internal sealed class ForgeMenu(IWorkshop workshop, ISatchel satchel) : MenuBase, IForgeMenu
{
    /// <inheritdoc />
    public override string Title => "The anvil";

    /// <inheritdoc />
    public override string Header => "Forge better gear. Upgrades are permanent.";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows => [.. workshop.Book.Upgrades.Select(Line), new MenuRow { Label = "Leave" }];

    private MenuRow Line(ForgeUpgrade upgrade)
    {
        int level = satchel.Level(upgrade.Id);
        IReadOnlyDictionary<string, int>? cost = workshop.NextCost(upgrade);
        string change = upgrade.Stat is UpgradeStat.Armor or UpgradeStat.Barding ? "less damage taken" : "more damage";
        string detail = $"{upgrade.Description}\n\nEach level: {Mathf.RoundToInt(upgrade.Step * 100)}% {change}.\n"
            + (cost is null ? "As good as it gets." : "Needs:\n" + string.Join("\n", cost.Select(pair => $"  {workshop.Book.Items[pair.Key].Name}  {satchel.Count(pair.Key)} / {pair.Value}")));
        return new MenuRow
        {
            Label = upgrade.Name,
            Value = $"level {level} / {upgrade.Costs.Count}",
            Icon = cost is null ? null : workshop.Book.Items[cost.Keys.First()].Icon,
            Enabled = cost is not null && satchel.Has(cost),
            Detail = detail,
            Choose = () => workshop.Forge(upgrade) ? $"Forged: {upgrade.Name}, level {satchel.Level(upgrade.Id)}." : string.Empty,
        };
    }
}
