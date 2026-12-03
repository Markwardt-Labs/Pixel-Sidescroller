namespace Markwardt.PixelSidescroller;

/// <summary>Turns an appearance into the player's animation sheet.</summary>
internal interface IOutfitter
{
    /// <summary>Loads the art for an appearance and puts it together.</summary>
    /// <param name="appearance">The choices.</param>
    /// <param name="cancellation">Cancels the work.</param>
    /// <returns>The sheet as a texture.</returns>
    Task<Texture2D> Dress(Appearance appearance, CancellationToken cancellation = default);
}

/// <inheritdoc cref="IOutfitter" />
internal sealed class Outfitter(IHeroComposer composer, IServiceProvider services) : IOutfitter
{
    /// <inheritdoc />
    public async Task<Texture2D> Dress(Appearance appearance, CancellationToken cancellation = default)
    {
        HeroLayers layers = new()
        {
            Body = await Read(Body(appearance.Outfit), cancellation),
            Hair = Hair(appearance.Hair) is string hair ? await Read(hair, cancellation) : null,
            Hat = Headwear(appearance.Hat) is string hat ? await Read(hat, cancellation) : null,
            Weapon = Held(appearance.Weapon) is string weapon ? await Read(weapon, cancellation) : null,
        };
        PixelImage sheet = composer.Compose(appearance, layers);
        return ImageTexture.CreateFromImage(Image.CreateFromData(sheet.Width, sheet.Height, false, Image.Format.Rgba8, sheet.Pixels.ToArray()));
    }

    private async Task<PixelImage> Read(string key, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        Texture2D texture = await services.GetRequiredKeyedService<IAsset<Texture2D>>(key).Load();
        Image image = texture.GetImage();
        if (image.GetFormat() != Image.Format.Rgba8)
        {
            image.Convert(Image.Format.Rgba8);
        }

        return new PixelImage(image.GetWidth(), image.GetHeight(), image.GetData());
    }

    private string Body(Outfit outfit)
        => outfit switch
        {
            Outfit.Tunic => TextureKeys.BodyTunic,
            Outfit.Armor => TextureKeys.BodyArmor,
            Outfit.Robe => TextureKeys.BodyRobe,
            _ => TextureKeys.BodyDress,
        };

    private string? Hair(HairStyle style)
        => style switch
        {
            HairStyle.Short => TextureKeys.HairShort,
            HairStyle.Long => TextureKeys.HairLong,
            HairStyle.Ponytail => TextureKeys.HairPonytail,
            HairStyle.Bun => TextureKeys.HairBun,
            HairStyle.Mohawk => TextureKeys.HairMohawk,
            HairStyle.Curly => TextureKeys.HairCurly,
            HairStyle.Bob => TextureKeys.HairBob,
            HairStyle.Braid => TextureKeys.HairBraid,
            _ => null,
        };

    private string? Headwear(Hat hat)
        => hat switch
        {
            Hat.Wizard => TextureKeys.HatWizard,
            Hat.Helmet => TextureKeys.HatHelmet,
            Hat.Straw => TextureKeys.HatStraw,
            Hat.Feather => TextureKeys.HatFeather,
            Hat.Crown => TextureKeys.HatCrown,
            Hat.Bandana => TextureKeys.HatBandana,
            _ => null,
        };

    private string? Held(Weapon weapon)
        => weapon switch
        {
            Weapon.Sword => TextureKeys.WeaponSword,
            Weapon.Axe => TextureKeys.WeaponAxe,
            Weapon.Spear => TextureKeys.WeaponSpear,
            Weapon.Hammer => TextureKeys.WeaponHammer,
            Weapon.Staff => TextureKeys.WeaponStaff,
            Weapon.Dagger => TextureKeys.WeaponDagger,
            Weapon.Bow => TextureKeys.WeaponBow,
            _ => null,
        };
}
