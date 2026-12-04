namespace Markwardt.PixelSidescroller;

/// <summary>What a boon stone offers.</summary>
internal interface IDelveMenu : IMenu;

/// <inheritdoc cref="IDelveMenu" />
internal sealed class DelveMenu(IDelve delve) : MenuBase, IDelveMenu
{
    /// <inheritdoc />
    public override string Title => "Boon stone";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows => [.. delve.Offer.Select(Line), new MenuRow { Label = "Close", Action = "Close" }];

    private MenuRow Line(DelveBoon boon)
    {
        BoonInfo info = delve.Info(boon);
        string held = delve.Held.Count > 0 ? $"\n\nHeld: {string.Join(", ", delve.Held.Select(one => delve.Info(one).Name))}." : string.Empty;
        return new MenuRow
        {
            Label = info.Name,
            Detail = $"{info.Description}{held}",
            Action = "Take",
            Sound = Sound.QuestReady,
            Closes = true,
            Choose = () => delve.Take(boon) ? $"{info.Name}: {info.Description}" : string.Empty,
        };
    }
}
