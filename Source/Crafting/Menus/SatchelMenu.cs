namespace Markwardt.PixelSidescroller;

/// <summary>The satchel: potions to keep at hand, materials, charms to wear and the gear forged so far.</summary>
internal interface ISatchelMenu : IMenu;

/// <inheritdoc cref="ISatchelMenu" />
internal sealed class SatchelMenu(IWorkshop workshop, ISatchel satchel, ICharms charms) : MenuBase, ISatchelMenu
{
    /// <inheritdoc />
    public override string Title => "Satchel";

    /// <inheritdoc />
    public override string Header => workshop.Hand is string item ? $"At hand (X): {workshop.Book.Items[item].Name}" : "Nothing usable at hand.";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows
        =>
        [
            .. workshop.Book.Items.Where(pair => satchel.Count(pair.Key) > 0).OrderBy(pair => pair.Value.Effect == PotionEffect.None).Select(pair => Item(pair.Key, pair.Value)),
            .. Enum.GetValues<Charm>().Where(charms.Owned).Select(Relic),
            .. workshop.Book.Upgrades.Where(upgrade => satchel.Level(upgrade.Id) > 0).Select(upgrade => new MenuRow { Label = $"Gear: {upgrade.Name}", Value = $"level {satchel.Level(upgrade.Id)}", Detail = upgrade.Description, Choose = () => string.Empty }),
            new MenuRow { Label = "Close", Action = "Close" },
        ];

    private MenuRow Relic(Charm charm)
    {
        CharmInfo info = charms.Info(charm);
        bool worn = charms.Worn(charm);
        string room = charms.Slots == 1 ? "One charm can be worn at a time; a second from level 5." : "Two charms can be worn at a time.";
        return new MenuRow
        {
            Label = info.Name,
            Value = worn ? "worn" : "charm",
            Icon = info.Icon,
            Detail = $"{info.Description}\n\n{room}",
            Action = worn ? "Take off" : "Wear",
            Choose = () => charms.Toggle(charm) ? $"You put on the {info.Name}." : $"You take off the {info.Name}.",
        };
    }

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
