namespace Markwardt.PixelSidescroller;

/// <summary>What can be brewed and forged and what each takes, to be read away from the cauldron and the anvil.</summary>
internal interface IRecipesMenu : IMenu;

/// <inheritdoc cref="IRecipesMenu" />
internal sealed class RecipesMenu(IWorkshop workshop, ISatchel satchel) : MenuBase, IRecipesMenu
{
    /// <inheritdoc />
    public override string Title => "Recipes";

    /// <inheritdoc />
    public override string Header => $"{workshop.Book.Brews.Count(workshop.Knows)} of {workshop.Book.Brews.Count} potions known. Brew at a cauldron, forge at an anvil.";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows => [.. workshop.Book.Brews.Select(Brew), .. workshop.Book.Upgrades.Select(Gear)];

    private MenuRow Brew(BrewRecipe recipe)
    {
        if (!workshop.Knows(recipe))
        {
            return new MenuRow { Label = "??? (undiscovered)", Detail = $"Clue: {recipe.Hint}", Choose = () => string.Empty };
        }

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
        IReadOnlyDictionary<string, int>? cost = workshop.NextCost(upgrade);
        return new MenuRow
        {
            Label = $"Forge: {upgrade.Name}",
            Value = $"level {satchel.Level(upgrade.Id)} / {upgrade.Costs.Count}",
            Icon = cost is null ? null : workshop.Book.Items[cost.Keys.First()].Icon,
            Detail = upgrade.Description + (cost is null ? "\n\nAs good as it gets." : "\n\nThe next level takes:"),
            Needs = cost is null ? [] : Needs(workshop, satchel, cost),
            Choose = () => string.Empty,
        };
    }
}
