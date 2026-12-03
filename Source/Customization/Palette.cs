namespace Markwardt.PixelSidescroller;

/// <summary>The colors behind each color choice, and their shading.</summary>
internal interface IPalette
{
    /// <summary>Gets the color of a skin tone.</summary>
    /// <param name="tone">The choice.</param>
    /// <returns>The mid shade.</returns>
    Color Of(SkinTone tone);

    /// <summary>Gets the color of a hair color.</summary>
    /// <param name="color">The choice.</param>
    /// <returns>The mid shade.</returns>
    Color Of(HairColor color);

    /// <summary>Gets the color of a dye.</summary>
    /// <param name="color">The choice.</param>
    /// <returns>The mid shade.</returns>
    Color Of(ClothColor color);

    /// <summary>Gets one of the shades of a color.</summary>
    /// <param name="color">The mid shade.</param>
    /// <param name="level">From 0 (darkest) to 4 (lightest); 2 is the color itself.</param>
    /// <returns>The shade.</returns>
    Color Shade(Color color, int level);

    /// <summary>Gets a skin color with color rising in it, as in a face.</summary>
    /// <param name="skin">The skin's mid shade.</param>
    /// <param name="level">0 for a blush, 1 for the lips.</param>
    /// <returns>The color.</returns>
    Color Flush(Color skin, int level);
}

/// <inheritdoc cref="IPalette" />
internal sealed class Palette : IPalette
{
    private readonly float[] shades = [0.45f, 0.68f, 1f, 1.12f, 1.28f];

    /// <inheritdoc />
    public Color Of(SkinTone tone)
        => tone switch
        {
            SkinTone.Porcelain => Rgb(250, 214, 188),
            SkinTone.Fair => Rgb(240, 188, 148),
            SkinTone.Tan => Rgb(214, 152, 104),
            SkinTone.Olive => Rgb(184, 134, 90),
            SkinTone.Brown => Rgb(146, 96, 62),
            _ => Rgb(102, 66, 48),
        };

    /// <inheritdoc />
    public Color Of(HairColor color)
        => color switch
        {
            HairColor.Black => Rgb(58, 48, 56),
            HairColor.Brown => Rgb(112, 72, 44),
            HairColor.Auburn => Rgb(156, 68, 38),
            HairColor.Ginger => Rgb(214, 108, 40),
            HairColor.Blonde => Rgb(222, 182, 88),
            HairColor.Silver => Rgb(208, 210, 220),
            HairColor.Blue => Rgb(64, 108, 198),
            _ => Rgb(212, 98, 148),
        };

    /// <inheritdoc />
    public Color Of(ClothColor color)
        => color switch
        {
            ClothColor.White => Rgb(222, 214, 198),
            ClothColor.Red => Rgb(162, 46, 56),
            ClothColor.Orange => Rgb(206, 112, 40),
            ClothColor.Yellow => Rgb(212, 174, 58),
            ClothColor.Green => Rgb(72, 128, 58),
            ClothColor.Teal => Rgb(44, 128, 124),
            ClothColor.Blue => Rgb(56, 82, 168),
            ClothColor.Purple => Rgb(112, 60, 148),
            ClothColor.Brown => Rgb(118, 78, 50),
            _ => Rgb(62, 58, 70),
        };

    /// <inheritdoc />
    public Color Shade(Color color, int level)
    {
        float factor = shades[Math.Clamp(level, 0, shades.Length - 1)];
        return new Color(Math.Min(color.R * factor, 1), Math.Min(color.G * factor, 1), Math.Min(color.B * factor, 1));
    }

    /// <inheritdoc />
    public Color Flush(Color skin, int level)
        => level <= 0 ? skin.Lerp(Rgb(232, 84, 108), 0.32f) : skin.Lerp(Rgb(196, 52, 78), 0.6f);

    private Color Rgb(byte red, byte green, byte blue) => Color.Color8(red, green, blue);
}
