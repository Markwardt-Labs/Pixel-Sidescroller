namespace Markwardt.PixelSidescroller;

/// <summary>What can be brewed and forged and what each takes, to be read away from the cauldron and the anvil.</summary>
internal interface IRecipesMenu : IMenu;

/// <inheritdoc cref="IRecipesMenu" />
internal sealed class RecipesMenu(IWorkshop workshop, ISatchel satchel) : MenuBase, IRecipesMenu
{
    /// <inheritdoc />
    public override string Title => "Recipes";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows => [.. workshop.Book.Brews.Where(workshop.Knows).Select(Brew), .. workshop.Book.Upgrades.Where(workshop.Knows).Select(Gear)];

    private MenuRow Brew(BrewRecipe recipe)
    {
        ItemInfo result = workshop.Book.Items[recipe.Result];
        return new MenuRow
        {
            Label = result.Name,
            Value = $"have {satchel.Count(recipe.Result)}",
            Icon = result.Icon,
            Detail = result.Description,
            Needs = Needs(workshop, satchel, recipe.Ingredients),
            Choose = () => string.Empty,
        };
    }

    private MenuRow Gear(ForgeUpgrade upgrade)
    {
        IReadOnlyDictionary<string, int>? next = workshop.NextCost(upgrade);

        // A level made of something never held is not yet to be seen.
        IReadOnlyDictionary<string, int>? cost = next is not null && workshop.Seen(next) ? next : null;
        string rest = next is null ? "\n\nAs good as it gets." : cost is null ? string.Empty : "\n\nThe next level takes:";
        return new MenuRow
        {
            Label = $"Forge: {upgrade.Name}",
            Value = $"level {satchel.Level(upgrade.Id)}",
            Icon = cost is null ? null : workshop.Book.Items[cost.Keys.First()].Icon,
            Detail = upgrade.Description + rest,
            Needs = cost is null ? [] : Needs(workshop, satchel, cost),
            Choose = () => string.Empty,
        };
    }
}
