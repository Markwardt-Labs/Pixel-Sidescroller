namespace Markwardt.PixelSidescroller;

/// <summary>The cauldron: add ingredients and brew, or brew a known recipe in one go.</summary>
internal interface IAlchemyMenu : IMenu;

/// <inheritdoc cref="IAlchemyMenu" />
internal sealed class AlchemyMenu(IWorkshop workshop, ISatchel satchel) : MenuBase, IAlchemyMenu
{
    private readonly Dictionary<string, int> pot = new();
    private readonly int potSize = 3;

    /// <inheritdoc />
    public override string Title => "The cauldron";

    /// <inheritdoc />
    public override string Header => pot.Count == 0 ? $"The pot is empty. It holds {potSize} ingredients." : "In the pot: " + Describe(pot);

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows
        =>
        [
            .. Ingredients().Select(Ingredient),
            new MenuRow { Label = "Brew the mixture", Enabled = pot.Count > 0, Detail = "Boil what is in the pot. A mixture that makes nothing is lost, so mind the clues.", Action = "Brew", Sound = Sound.Brew, Choose = Boil },
            new MenuRow { Label = "Empty the pot", Enabled = pot.Count > 0, Detail = "Take everything back out.", Action = "Empty", Choose = Empty },
            .. workshop.Book.Brews.Select(Recipe),
            new MenuRow { Label = "Leave", Action = "Leave" },
        ];

    /// <inheritdoc />
    public override void Open()
    {
        pot.Clear();
        base.Open();
    }

    private IEnumerable<string> Ingredients() => workshop.Book.Items.Keys.Where(item => workshop.Book.Brews.Any(brew => brew.Ingredients.ContainsKey(item)));

    private string Describe(IReadOnlyDictionary<string, int> mixture) => string.Join(", ", mixture.Select(pair => $"{workshop.Book.Items[pair.Key].Name} x{pair.Value}"));

    private MenuRow Ingredient(string item)
    {
        ItemInfo info = workshop.Book.Items[item];
        int spare = satchel.Count(item) - pot.GetValueOrDefault(item);
        return new MenuRow
        {
            Label = $"Add {info.Name}",
            Value = $"x{spare}",
            Icon = info.Icon,
            Enabled = spare > 0 && pot.Values.Sum() < potSize,
            Detail = info.Description,
            Action = "Add to the pot",
            Choose = () =>
            {
                pot[item] = pot.GetValueOrDefault(item) + 1;
                return $"Added {info.Name}.";
            },
        };
    }

    private MenuRow Recipe(BrewRecipe recipe)
    {
        ItemInfo result = workshop.Book.Items[recipe.Result];
        if (!workshop.Knows(recipe))
        {
            return new MenuRow { Label = "??? (undiscovered)", Enabled = false, Detail = $"Clue: {recipe.Hint}" };
        }

        return new MenuRow
        {
            Label = $"Recipe: {result.Name}",
            Value = $"have {satchel.Count(recipe.Result)}",
            Icon = result.Icon,
            Enabled = satchel.Has(recipe.Ingredients),
            Detail = result.Description,
            Needs = Needs(workshop, satchel, recipe.Ingredients),
            Action = "Brew",
            Sound = Sound.Brew,
            Choose = () =>
            {
                pot.Clear();
                return workshop.Brew(recipe.Ingredients) is null ? string.Empty : $"You brewed: {result.Name}.";
            },
        };
    }

    private string Boil()
    {
        int before = workshop.Book.Brews.Count(workshop.Knows);
        string? made = workshop.Brew(pot);
        pot.Clear();
        if (made is null)
        {
            return "A murky sludge. The ingredients are lost.";
        }

        string name = workshop.Book.Items[made].Name;
        return workshop.Book.Brews.Count(workshop.Knows) > before ? $"A new recipe! You brewed: {name}." : $"You brewed: {name}.";
    }

    private string Empty()
    {
        pot.Clear();
        return "You empty the pot.";
    }
}
