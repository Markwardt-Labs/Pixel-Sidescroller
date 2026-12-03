namespace Markwardt.PixelSidescroller;

/// <summary>The places that can be travelled to from a waystone.</summary>
internal interface IWaystoneMenu : IMenu
{
    /// <summary>Raised when somewhere is chosen to travel to.</summary>
    event Action<WayPoint>? Chosen;

    /// <summary>Sets what stone is being touched and what stones there are, before the menu is shown.</summary>
    /// <param name="here">The stone being touched.</param>
    /// <param name="stones">Every stone, this one included.</param>
    void Offer(string here, IReadOnlyList<WayPoint> stones);
}

/// <inheritdoc cref="IWaystoneMenu" />
internal sealed class WaystoneMenu(IWaystones waystones) : MenuBase, IWaystoneMenu
{
    private List<WayPoint> stones = [];
    private string here = string.Empty;

    /// <inheritdoc />
    public event Action<WayPoint>? Chosen;

    /// <inheritdoc />
    public override string Title => "Waystone";

    /// <inheritdoc />
    public override string Header
        => stones.FirstOrDefault(stone => stone.Id == here) is WayPoint stone
            ? $"{stone.Title}. {stones.Count(other => waystones.Attuned(other.Id))} of {stones.Count} stones attuned."
            : string.Empty;

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows => [.. stones.Where(stone => stone.Id != here).Select(Line), new MenuRow { Label = "Close", Action = "Close" }];

    /// <inheritdoc />
    public void Offer(string here, IReadOnlyList<WayPoint> stones)
    {
        this.here = here;
        this.stones = [.. stones];
    }

    private MenuRow Line(WayPoint stone)
        => waystones.Attuned(stone.Id)
            ? new MenuRow
            {
                Label = stone.Title,
                Detail = $"Step into the stone here and out of the one at {stone.Title}. A mount comes too, where there is room for it.",
                Action = "Travel",
                Sound = Sound.Heal,
                Closes = true,
                Choose = () =>
                {
                    Chosen?.Invoke(stone);
                    return string.Empty;
                },
            }
            : new MenuRow
            {
                Label = "??? (not yet attuned)",
                Detail = "Find the stone and touch it, and you will be able to travel there.",
                Enabled = false,
            };
}
