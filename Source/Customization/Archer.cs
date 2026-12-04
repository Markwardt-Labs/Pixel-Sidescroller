namespace Markwardt.PixelSidescroller;

/// <summary>A dressed character's pictures of taking aim, made as they are asked for.</summary>
internal interface IArcher
{
    /// <summary>Gets the picture of one aim.</summary>
    /// <param name="shot">The aim.</param>
    /// <returns>One cell of <see cref="PlayerSheet"/>'s size, anchored as its frames are. The same texture is redrawn by the next call.</returns>
    Texture2D Picture(BowShot shot);
}

/// <inheritdoc cref="IArcher" />
internal sealed class Archer(IHeroComposer composer, Appearance appearance, HeroLayers standing, HeroLayers seated) : IArcher
{
    // A degree or two moves nothing by a whole pixel, so the picture is only drawn again for more.
    private readonly float step = 2;
    private ImageTexture? texture;
    private BowShot? shown;

    /// <inheritdoc />
    public Texture2D Picture(BowShot shot)
    {
        shot = shot with { Elevation = Mathf.Snapped(shot.Elevation, step) };
        if (texture is not null && shown == shot)
        {
            return texture;
        }

        PixelImage picture = composer.Aim(appearance, shot.Mounted ? seated : standing, shot);
        using Image image = Image.CreateFromData(picture.Width, picture.Height, false, Image.Format.Rgba8, picture.Pixels.ToArray());
        if (texture is null)
        {
            texture = ImageTexture.CreateFromImage(image);
        }
        else
        {
            texture.Update(image);
        }

        shown = shot;
        return texture;
    }
}
