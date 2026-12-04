namespace Markwardt.PixelSidescroller;

/// <summary>The bestiary, as the page that lists it.</summary>
internal interface IBestiaryMenu : IMenu;

/// <inheritdoc cref="IBestiaryMenu" />
internal sealed class BestiaryMenu(IBestiary bestiary) : MenuBase, IBestiaryMenu
{
    /// <inheritdoc />
    public override string Title => "Bestiary";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows => [.. bestiary.Entries.Where(entry => bestiary.Slain(entry.Kind) > 0).Select(Line)];

    private MenuRow Line(BestiaryEntry entry)
    {
        int slain = bestiary.Slain(entry.Kind);
        MasterySet mastery = bestiary.Mastery;
        int rank = mastery.Rank(entry.Kind);
        int bonus = Mathf.RoundToInt((mastery.Share(entry.Kind) - 1) * 100);
        string standing = rank == 0
            ? string.Empty
            : $"\n\n{entry.Weakness}\n\n{(rank < MasterySet.Highest ? "Studied" : "Mastered")}: you hurt it {bonus}% more.";
        return new MenuRow
        {
            Label = entry.Name,
            Value = rank == 0 ? $"{slain}" : rank < MasterySet.Highest ? $"{slain} studied" : $"{slain} mastered",
            Detail = $"{entry.Lore}{standing}",
        };
    }
}
