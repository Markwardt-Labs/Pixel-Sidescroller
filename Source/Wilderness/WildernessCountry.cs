namespace Markwardt.PixelSidescroller;

/// <summary>What an area lends to the wilderness beside it: copies are made of whatever is listed.</summary>
internal sealed record WildernessCountry
{
    /// <summary>The area's own level, which the lists point into.</summary>
    public required Level Level { get; init; }

    /// <summary>Trees and ruins that stand behind the road.</summary>
    public required IReadOnlyList<Sprite2D> Scenery { get; init; }

    /// <summary>Small things lying by the road.</summary>
    public required IReadOnlyList<Sprite2D> Decor { get; init; }

    /// <summary>Growth tall enough to hide in.</summary>
    public required IReadOnlyList<Sprite2D> Cover { get; init; }

    /// <summary>The foes that roam it, bosses and the ambushes set for particular spots aside.</summary>
    public required IReadOnlyList<Enemy> Foes { get; init; }

    /// <summary>What can be gathered.</summary>
    public required IReadOnlyList<Gatherable> Plants { get; init; }

    /// <summary>Pots.</summary>
    public required IReadOnlyList<Urn> Urns { get; init; }

    /// <summary>Powder kegs.</summary>
    public required IReadOnlyList<Keg> Kegs { get; init; }

    /// <summary>Sheets of ice.</summary>
    public required IReadOnlyList<IcePatch> Ice { get; init; }

    /// <summary>Bog water.</summary>
    public required IReadOnlyList<BogPatch> Bog { get; init; }

    /// <summary>Gas vents.</summary>
    public required IReadOnlyList<GasVent> Vents { get; init; }

    /// <summary>Flame vents.</summary>
    public required IReadOnlyList<FlameVent> Flames { get; init; }
}
