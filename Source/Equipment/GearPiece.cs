namespace Markwardt.PixelSidescroller;

/// <summary>One thing that can be owned and equipped.</summary>
/// <param name="Kind">Where it goes.</param>
/// <param name="Number">Its value among the weapons, outfits, hats or shields.</param>
internal readonly record struct GearPiece(GearKind Kind, int Number)
{
    /// <summary>Gets the piece that is a weapon.</summary>
    /// <param name="weapon">The weapon.</param>
    /// <returns>The piece.</returns>
    public static GearPiece Of(Weapon weapon) => new(GearKind.Weapon, (int)weapon);

    /// <summary>Gets the piece that is an outfit.</summary>
    /// <param name="outfit">The outfit.</param>
    /// <returns>The piece.</returns>
    public static GearPiece Of(Outfit outfit) => new(GearKind.Outfit, (int)outfit);

    /// <summary>Gets the piece that is a hat.</summary>
    /// <param name="hat">The hat.</param>
    /// <returns>The piece.</returns>
    public static GearPiece Of(Hat hat) => new(GearKind.Hat, (int)hat);

    /// <summary>Gets the piece that is a shield.</summary>
    /// <param name="shield">The shield.</param>
    /// <returns>The piece.</returns>
    public static GearPiece Of(Shield shield) => new(GearKind.Shield, (int)shield);

    /// <summary>Gets the name it is saved under.</summary>
    /// <returns>The kind and the name of the weapon, outfit, hat or shield.</returns>
    public override string ToString()
        => Kind switch
        {
            GearKind.Weapon => $"{Kind}:{(Weapon)Number}",
            GearKind.Outfit => $"{Kind}:{(Outfit)Number}",
            GearKind.Hat => $"{Kind}:{(Hat)Number}",
            _ => $"{Kind}:{(Shield)Number}",
        };
}
