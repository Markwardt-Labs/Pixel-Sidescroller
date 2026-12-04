namespace Markwardt.PixelSidescroller;

/// <summary>The bestiary, as the page that lists it.</summary>
internal interface IBestiaryMenu : IMenu;

/// <inheritdoc cref="IBestiaryMenu" />
internal sealed class BestiaryMenu(IBestiary bestiary) : MenuBase, IBestiaryMenu
{
    /// <inheritdoc />
    public override string Title => "Bestiary";

    /// <inheritdoc />
    public override string Header
    {
        get
        {
            MasterySet mastery = bestiary.Mastery;
            int met = bestiary.Entries.Count(entry => bestiary.Slain(entry.Kind) > 0);
            int mastered = bestiary.Entries.Count(entry => mastery.Rank(entry.Kind) == MasterySet.Highest);
            return $"{met} of {bestiary.Entries.Count} known, {mastered} mastered.";
        }
    }

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows => [.. bestiary.Entries.Select(Line)];

    private MenuRow Line(BestiaryEntry entry)
    {
        int slain = bestiary.Slain(entry.Kind);
        if (slain == 0)
        {
            return new MenuRow { Label = "???", Detail = "Fell one to learn what it is." };
        }

        MasterySet mastery = bestiary.Mastery;
        int rank = mastery.Rank(entry.Kind);
        int bonus = Mathf.RoundToInt((mastery.Share(entry.Kind) - 1) * 100);
        string standing = rank == 0
            ? $"Study it: {slain} of {entry.Studied} felled."
            : rank < MasterySet.Highest
                ? $"Studied: you hurt it {bonus}% more. Master it: {slain} of {entry.Mastered} felled."
                : $"Mastered: you hurt it {bonus}% more.";
        string advice = rank > 0 ? $"\n\n{entry.Weakness}" : string.Empty;
        return new MenuRow
        {
            Label = entry.Name,
            Value = rank == 0 ? $"{slain}" : rank < MasterySet.Highest ? $"{slain} studied" : $"{slain} mastered",
            Detail = $"{entry.Lore}{advice}\n\n{standing}",
        };
    }
}
