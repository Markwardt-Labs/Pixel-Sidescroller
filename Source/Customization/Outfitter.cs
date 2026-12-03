namespace Markwardt.PixelSidescroller;

/// <summary>Turns an appearance into the player's animation sheet.</summary>
internal interface IOutfitter
{
    /// <summary>Loads the art for an appearance and puts it together.</summary>
    /// <param name="appearance">The choices.</param>
    /// <param name="cancellation">Cancels the work.</param>
    /// <returns>The sheet as a texture.</returns>
    Task<Texture2D> Dress(Appearance appearance, CancellationToken cancellation = default);

    /// <summary>Puts together the sheet of the same character sitting in a saddle.</summary>
    /// <param name="appearance">The choices.</param>
    /// <param name="cancellation">Cancels the work.</param>
    /// <returns>The sheet as a texture.</returns>
    Task<Texture2D> DressRider(Appearance appearance, CancellationToken cancellation = default);
}

/// <inheritdoc cref="IOutfitter" />
internal sealed class Outfitter(IHeroComposer composer, IServiceProvider services) : IOutfitter
{
    /// <inheritdoc />
    public Task<Texture2D> Dress(Appearance appearance, CancellationToken cancellation = default) => Build(appearance, null, cancellation);

    /// <inheritdoc />
    public Task<Texture2D> DressRider(Appearance appearance, CancellationToken cancellation = default) => Build(appearance, Seat(appearance.Outfit), cancellation);

    private async Task<Texture2D> Build(Appearance appearance, string? seat, CancellationToken cancellation = default)
    {
        HeroLayers layers = new()
        {
            Body = await Read(Figure(appearance.Body, appearance.Outfit), cancellation),
            Hair = Hair(appearance.Hair) is string hair ? await Read(hair, cancellation) : null,
            Hat = Headwear(appearance.Hat) is string hat ? await Read(hat, cancellation) : null,
            Weapon = Held(appearance.Weapon) is string weapon ? await Read(weapon, cancellation) : null,
            Stow = Slung(appearance.Weapon) is string stow ? await Read(stow, cancellation) : null,
            Seat = seat is null ? null : await Read(seat, cancellation),
        };

        // Composing is plain pixel work and slow enough to be felt, so it is kept off the main thread.
        PixelImage sheet = await Task.Run(() => composer.Compose(appearance, layers), cancellation);
        using Image image = Image.CreateFromData(sheet.Width, sheet.Height, false, Image.Format.Rgba8, sheet.Pixels.ToArray());
        return ImageTexture.CreateFromImage(image);
    }

    private async Task<PixelImage> Read(string key, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        Texture2D texture = await services.GetRequiredKeyedService<IAsset<Texture2D>>(key).Load();
        using Image image = texture.GetImage();
        if (image.GetFormat() != Image.Format.Rgba8)
        {
            image.Convert(Image.Format.Rgba8);
        }

        return new PixelImage(image.GetWidth(), image.GetHeight(), image.GetData());
    }

    private string Figure(BodyType body, Outfit outfit)
        => (body, outfit) switch
        {
            (BodyType.Masculine, Outfit.Tunic) => TextureKeys.BodyTunic,
            (BodyType.Masculine, Outfit.Armor) => TextureKeys.BodyArmor,
            (BodyType.Masculine, Outfit.Robe) => TextureKeys.BodyRobe,
            (BodyType.Masculine, _) => TextureKeys.BodyDress,
            (_, Outfit.Tunic) => TextureKeys.BodyTunicFeminine,
            (_, Outfit.Armor) => TextureKeys.BodyArmorFeminine,
            (_, Outfit.Robe) => TextureKeys.BodyRobeFeminine,
            _ => TextureKeys.BodyDressFeminine,
        };

    private string Seat(Outfit outfit)
        => outfit switch
        {
            Outfit.Tunic => TextureKeys.SeatTunic,
            Outfit.Armor => TextureKeys.SeatArmor,
            Outfit.Robe => TextureKeys.SeatRobe,
            _ => TextureKeys.SeatDress,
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

    private string? Slung(Weapon weapon)
        => weapon switch
        {
            Weapon.Sword => TextureKeys.StowSword,
            Weapon.Axe => TextureKeys.StowAxe,
            Weapon.Spear => TextureKeys.StowSpear,
            Weapon.Hammer => TextureKeys.StowHammer,
            Weapon.Staff => TextureKeys.StowStaff,
            Weapon.Dagger => TextureKeys.StowDagger,
            Weapon.Bow => TextureKeys.StowBow,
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
