namespace Markwardt.PixelSidescroller;

/// <summary>The satchel: potions to keep at hand, materials, and the gear forged so far.</summary>
internal interface ISatchelMenu : IMenu;

/// <inheritdoc cref="ISatchelMenu" />
internal sealed class SatchelMenu(IWorkshop workshop, ISatchel satchel) : MenuBase, ISatchelMenu
{
    /// <inheritdoc />
    public override string Title => "Satchel";

    /// <inheritdoc />
    public override string Header => workshop.Hand is string item ? $"At hand (Q): {workshop.Book.Items[item].Name}" : "Nothing usable at hand.";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows
        =>
        [
            .. workshop.Book.Items.Where(pair => satchel.Count(pair.Key) > 0).OrderBy(pair => pair.Value.Effect == PotionEffect.None).Select(pair => Item(pair.Key, pair.Value)),
            .. workshop.Book.Upgrades.Where(upgrade => satchel.Level(upgrade.Id) > 0).Select(upgrade => new MenuRow { Label = $"Gear: {upgrade.Name}", Value = $"level {satchel.Level(upgrade.Id)}", Detail = upgrade.Description, Choose = () => string.Empty }),
            new MenuRow { Label = "Close", Action = "Close" },
        ];

    private MenuRow Item(string id, ItemInfo info)
    {
        bool usable = info.Effect != PotionEffect.None;
        return new MenuRow
        {
            Label = info.Name,
            Value = $"x{satchel.Count(id)}",
            Icon = info.Icon,
            Detail = info.Description + (usable ? "\n\nChoose to keep it at hand." : string.Empty),
            Action = usable ? "Keep at hand" : string.Empty,
            Choose = () =>
            {
                if (!usable)
                {
                    return string.Empty;
                }

                satchel.Selected = id;
                return $"{info.Name} is at hand. Press X to use it.";
            },
        };
    }
}
