namespace Markwardt.PixelSidescroller;

/// <summary>What can be planted in a bare bed.</summary>
internal interface IGardenMenu : IMenu
{
    /// <summary>Sets which bed is being planted, before the menu is shown.</summary>
    /// <param name="bed">The bed.</param>
    void Offer(string bed);
}

/// <inheritdoc cref="IGardenMenu" />
internal sealed class GardenMenu(IGarden garden, IWorkshop workshop, ISatchel satchel) : MenuBase, IGardenMenu
{
    private string bed = string.Empty;

    /// <inheritdoc />
    public override string Title => "Garden bed";

    /// <inheritdoc />
    public override string Header => "Plant one, and harvest more when it is ripe. Rain hurries it along.";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows => [.. garden.Crops.Select(Seed), new MenuRow { Label = "Close", Action = "Close" }];

    /// <inheritdoc />
    public void Offer(string bed) => this.bed = bed;

    private MenuRow Seed(Crop crop)
    {
        ItemInfo item = workshop.Book.Items[crop.Item];
        int carried = satchel.Count(crop.Item);
        return new MenuRow
        {
            Label = $"Plant {item.Name.ToLowerInvariant()}",
            Value = $"x{carried}",
            Icon = item.Icon,
            Detail = $"{item.Description}\n\nRipens in {crop.Seconds / 60:0.#} minutes and gives {crop.Yield}.",
            Enabled = carried > 0,
            Action = "Plant",
            Sound = Sound.Gather,
            Closes = true,
            Choose = () =>
            {
                garden.Sow(bed, crop.Item);
                return string.Empty;
            },
        };
    }
}
