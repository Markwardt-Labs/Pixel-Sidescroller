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

    /// <summary>Gets what draws the same character taking aim, on foot and in the saddle.</summary>
    /// <param name="appearance">The choices.</param>
    /// <param name="cancellation">Cancels the work.</param>
    /// <returns>The pictures of aiming, or null without a bow.</returns>
    Task<IArcher?> Arm(Appearance appearance, CancellationToken cancellation = default);
}

/// <inheritdoc cref="IOutfitter" />
internal sealed class Outfitter(IHeroComposer composer, IServiceProvider services) : IOutfitter
{
    /// <inheritdoc />
    public Task<Texture2D> Dress(Appearance appearance, CancellationToken cancellation = default) => Build(appearance, null, cancellation);

    /// <inheritdoc />
    public Task<Texture2D> DressRider(Appearance appearance, CancellationToken cancellation = default) => Build(appearance, Seat(appearance.Outfit), cancellation);

    /// <inheritdoc />
    public async Task<IArcher?> Arm(Appearance appearance, CancellationToken cancellation = default)
    {
        if (appearance.Weapon != Weapon.Bow)
        {
            return null;
        }

        HeroLayers standing = new()
        {
            Body = await Read(Figure(appearance.Body, appearance.Outfit), cancellation),
            Aim = await Read(Stance(appearance.Body, appearance.Outfit), cancellation),
            Hair = Hair(appearance.Hair) is string hair ? await Read(hair, cancellation) : null,
            Hat = Headwear(appearance.Hat) is string hat ? await Read(hat, cancellation) : null,
        };
        return new Archer(composer, appearance, standing, standing with { Seat = await Read(Seat(appearance.Outfit), cancellation) });
    }

    private async Task<Texture2D> Build(Appearance appearance, string? seat, CancellationToken cancellation = default)
    {
        HeroLayers layers = new()
        {
            Body = await Read(Figure(appearance.Body, appearance.Outfit), cancellation),
            Hair = Hair(appearance.Hair) is string hair ? await Read(hair, cancellation) : null,
            Hat = Headwear(appearance.Hat) is string hat ? await Read(hat, cancellation) : null,
            Weapon = Held(appearance.Weapon) is string weapon ? await Read(weapon, cancellation) : null,
            Stow = Slung(appearance.Weapon) is string stow ? await Read(stow, cancellation) : null,
            Braced = Braced(appearance) is string braced ? await Read(braced, cancellation) : null,
            Shield = Carried(appearance.Shield) is string shield ? await Read(shield, cancellation) : null,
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
            (_, Outfit.Dress) => TextureKeys.BodyDressFeminine,
            (BodyType.Masculine, Outfit.Tunic) => TextureKeys.BodyTunic,
            (BodyType.Masculine, Outfit.Armor) => TextureKeys.BodyArmor,
            (BodyType.Masculine, _) => TextureKeys.BodyRobe,
            (_, Outfit.Tunic) => TextureKeys.BodyTunicFeminine,
            (_, Outfit.Armor) => TextureKeys.BodyArmorFeminine,
            _ => TextureKeys.BodyRobeFeminine,
        };

    private string Stance(BodyType body, Outfit outfit)
        => (body, outfit) switch
        {
            (_, Outfit.Dress) => TextureKeys.BodyDressFeminineAim,
            (BodyType.Masculine, Outfit.Tunic) => TextureKeys.BodyTunicAim,
            (BodyType.Masculine, Outfit.Armor) => TextureKeys.BodyArmorAim,
            (BodyType.Masculine, _) => TextureKeys.BodyRobeAim,
            (_, Outfit.Tunic) => TextureKeys.BodyTunicFeminineAim,
            (_, Outfit.Armor) => TextureKeys.BodyArmorFeminineAim,
            _ => TextureKeys.BodyRobeFeminineAim,
        };

    // The figure with its other arm on a two-handed weapon, or on a shield.
    private string? Braced(Appearance appearance)
    {
        if (!appearance.Weapon.Gripped && appearance.Shield == Shield.None)
        {
            return null;
        }

        bool grip = appearance.Weapon.Gripped;
        return (appearance.Body, appearance.Outfit) switch
        {
            (_, Outfit.Dress) => grip ? TextureKeys.BodyDressFeminineGrip : TextureKeys.BodyDressFeminineShield,
            (BodyType.Masculine, Outfit.Tunic) => grip ? TextureKeys.BodyTunicGrip : TextureKeys.BodyTunicShield,
            (BodyType.Masculine, Outfit.Armor) => grip ? TextureKeys.BodyArmorGrip : TextureKeys.BodyArmorShield,
            (BodyType.Masculine, _) => grip ? TextureKeys.BodyRobeGrip : TextureKeys.BodyRobeShield,
            (_, Outfit.Tunic) => grip ? TextureKeys.BodyTunicFeminineGrip : TextureKeys.BodyTunicFeminineShield,
            (_, Outfit.Armor) => grip ? TextureKeys.BodyArmorFeminineGrip : TextureKeys.BodyArmorFeminineShield,
            _ => grip ? TextureKeys.BodyRobeFeminineGrip : TextureKeys.BodyRobeFeminineShield,
        };
    }

    private string? Carried(Shield shield)
        => shield switch
        {
            Shield.Buckler => TextureKeys.ShieldBuckler,
            Shield.Kite => TextureKeys.ShieldKite,
            Shield.Tower => TextureKeys.ShieldTower,
            _ => null,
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
            Weapon.Greatsword => TextureKeys.StowGreatsword,
            Weapon.Greataxe => TextureKeys.StowGreataxe,
            Weapon.Halberd => TextureKeys.StowHalberd,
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
            Weapon.Greatsword => TextureKeys.WeaponGreatsword,
            Weapon.Greataxe => TextureKeys.WeaponGreataxe,
            Weapon.Halberd => TextureKeys.WeaponHalberd,
            _ => null,
        };
}
