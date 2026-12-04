namespace Markwardt.PixelSidescroller;

/// <summary>The gear owned, to be equipped or taken off.</summary>
internal interface IGearMenu : IMenu;

/// <inheritdoc cref="IGearMenu" />
internal sealed class GearMenu(IEquipment equipment) : MenuBase, IGearMenu
{
    /// <inheritdoc />
    public override string Title => "Gear";

    /// <inheritdoc />
    public override string Header
        => equipment.Weapon == Weapon.None
            ? "Bare handed, you fight as a warrior."
            : $"You fight as a {Called(equipment.Weapon.Style)}, for the weapon in your hand.";

    /// <inheritdoc />
    public override IReadOnlyList<MenuRow> Rows
        => [.. equipment.Pieces.Where(equipment.Owned).Select(Line)];

    private MenuRow Line(GearPiece piece)
    {
        GearInfo info = equipment.Info(piece);
        bool fits = equipment.Fits(piece);
        bool on = equipment.Equipped(piece);
        bool aside = piece == GearPiece.Of(equipment.SetAside);
        string action = !fits ? string.Empty : !on ? "Equip" : piece == GearPiece.Of(Outfit.Tunic) ? string.Empty : "Take off";
        string kind = piece.Kind == GearKind.Weapon ? Called(((Weapon)piece.Number).Style) : Called(piece.Kind);
        string note = piece.Kind == GearKind.Weapon ? $"\n\nFights as a {kind}."
            : fits ? string.Empty
            : piece.Kind == GearKind.Shield ? $"\n\nBoth your hands are on the {Called(equipment.Info(GearPiece.Of(equipment.Weapon)))}."
            : "\n\nIt does not fit your figure.";
        return new MenuRow
        {
            Label = info.Name,
            Value = on ? "equipped" : aside ? "set aside" : kind,
            Icon = info.Icon,
            Detail = info.Description + note,
            Action = action,
            Choose = () =>
            {
                if (action.Length == 0)
                {
                    return string.Empty;
                }

                if (!equipment.Toggle(piece))
                {
                    return $"You take off the {Called(info)}.";
                }

                return equipment.SetAside == Shield.None || piece.Kind != GearKind.Weapon
                    ? $"You equip the {Called(info)}."
                    : $"You equip the {Called(info)}, and set your shield aside.";
            },
        };
    }

    private string Called(PlayStyle style) => style.ToString().ToLowerInvariant();

    private string Called(GearKind kind) => kind.ToString().ToLowerInvariant();

    private string Called(GearInfo info) => info.Name.ToLowerInvariant();
}
