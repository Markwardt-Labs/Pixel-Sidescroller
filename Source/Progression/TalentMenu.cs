namespace Markwardt.PixelSidescroller;

/// <summary>The talents: what each does, what is held of it, and the spending of points.</summary>
internal interface ITalentMenu : IMenu;

/// <inheritdoc cref="ITalentMenu" />
internal sealed class TalentMenu(IProgression progression) : MenuBase, ITalentMenu
{
    /// <inheritdoc />
    public override string Title => "Talents";

    /// <inheritdoc />
    public override string Header
    {
        get
        {
            string next = progression.Needed > 0 ? $"{progression.Into} / {progression.Needed} XP to the next" : "the highest";
            string points = progression.Points == 1 ? "1 point to spend" : $"{progression.Points} points to spend";
            return $"Level {progression.Level}, {next}. {points}.";
        }
    }

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows => [.. Enum.GetValues<Talent>().Select(Line), new MenuRow { Label = "Close", Action = "Close" }];

    private MenuRow Line(Talent talent)
    {
        int rank = progression.Rank(talent);
        bool full = rank >= progression.Ranks;
        return new MenuRow
        {
            Label = talent.ToString(),
            Value = $"{rank} / {progression.Ranks}",
            Enabled = !full && progression.Points > 0,
            Detail = $"{Effect(talent)}\n\n{(full ? "Mastered." : progression.Points > 0 ? "Costs 1 point." : "Gain a level to earn a point.")}",
            Action = "Learn",
            Choose = () => progression.Learn(talent) ? $"{talent} is now rank {progression.Rank(talent)}." : string.Empty,
        };
    }

    private string Effect(Talent talent)
        => talent switch
        {
            Talent.Vigor => "Each rank adds 10 to your most health, stamina and mana.",
            Talent.Might => "Each rank makes blows, arrows and spells hurt 8% more.",
            Talent.Warding => "Each rank makes foes hurt you 7% less.",
            Talent.Fortune => "Each rank makes foes scatter 25% more coins.",
            _ => "Each rank makes potions and flasks 20% stronger and longer lasting.",
        };
}
