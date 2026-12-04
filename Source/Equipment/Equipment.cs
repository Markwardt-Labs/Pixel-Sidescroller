namespace Markwardt.PixelSidescroller;

/// <summary>The weapons, shields, outfits and hats owned and equipped, and what the equipped ones do.</summary>
internal interface IEquipment
{
    /// <summary>Gets or sets the figure of the wearer, which says what can be worn.</summary>
    BodyType Body { get; set; }

    /// <summary>Gets the weapon in hand.</summary>
    Weapon Weapon { get; }

    /// <summary>Gets the shield carried: none while the weapon takes both hands.</summary>
    Shield Shield { get; }

    /// <summary>Gets the shield that is chosen but set aside while the weapon takes both hands, or none.</summary>
    Shield SetAside { get; }

    /// <summary>Gets the outfit worn.</summary>
    Outfit Outfit { get; }

    /// <summary>Gets the hat worn.</summary>
    Hat Hat { get; }

    /// <summary>Gets every piece there is: weapons, then shields, outfits and hats.</summary>
    IReadOnlyList<GearPiece> Pieces { get; }

    /// <summary>Gets what is said and shown of a piece.</summary>
    /// <param name="piece">The piece.</param>
    /// <returns>Its description.</returns>
    GearInfo Info(GearPiece piece);

    /// <summary>Gets whether a piece is owned.</summary>
    /// <param name="piece">The piece.</param>
    /// <returns>Whether it is.</returns>
    bool Owned(GearPiece piece);

    /// <summary>
    /// Gets whether a piece can be used as things stand: an outfit the figure can wear, or a shield while a hand is
    /// free for it.
    /// </summary>
    /// <param name="piece">The piece.</param>
    /// <returns>Whether it can.</returns>
    bool Fits(GearPiece piece);

    /// <summary>Gets whether a piece is equipped.</summary>
    /// <param name="piece">The piece.</param>
    /// <returns>Whether it is.</returns>
    bool Equipped(GearPiece piece);

    /// <summary>Gives a piece, without equipping it.</summary>
    /// <param name="piece">The piece.</param>
    /// <returns>Whether it was new.</returns>
    bool Grant(GearPiece piece);

    /// <summary>Buys a piece the market sells.</summary>
    /// <param name="piece">The piece.</param>
    /// <returns>Whether it was bought.</returns>
    bool Buy(GearPiece piece);

    /// <summary>
    /// Equips an owned piece in place of whatever was there, or takes it off if it is on. Without a weapon the hands
    /// are bare, and without an outfit the tunic is worn, which therefore cannot be taken off.
    /// </summary>
    /// <param name="piece">The piece.</param>
    /// <returns>Whether it is equipped afterwards.</returns>
    bool Toggle(GearPiece piece);

    /// <summary>
    /// Equips a character who has never equipped anything, with what they were already seen to wear and fight with,
    /// which becomes theirs. Does nothing once something has been equipped.
    /// </summary>
    /// <param name="appearance">How they look, with the melee weapon chosen.</param>
    /// <param name="style">The way they were fighting.</param>
    void Adopt(Appearance appearance, PlayStyle style);

    /// <summary>Puts what is equipped on a look.</summary>
    /// <param name="appearance">The look.</param>
    /// <returns>The look with the equipped weapon, shield, outfit and hat.</returns>
    Appearance Dress(Appearance appearance);

    /// <summary>Adds what the equipped pieces do.</summary>
    /// <param name="boons">What forged upgrades, potions, traits and charms already do.</param>
    /// <returns>All of it together.</returns>
    Boons Enhance(Boons boons);
}

/// <inheritdoc cref="IEquipment" />
internal sealed class Equipment(ISatchel satchel) : IEquipment
{
    private readonly float armorTaken = 0.8f;
    private readonly float helmetTaken = 0.9f;
    private readonly float robeSpells = 1.15f;
    private readonly float robeMana = 1.35f;
    private readonly float wizardSpells = 1.1f;
    private readonly float wizardCost = 0.8f;
    private readonly float featherArrows = 1.15f;
    private readonly float bandanaMelee = 1.1f;
    private readonly float strawStamina = 1.25f;
    private readonly float crownValor = 1.25f;

    private readonly HashSet<GearPiece> starting =
    [
        GearPiece.Of(Weapon.Sword),
        GearPiece.Of(Weapon.Staff),
        GearPiece.Of(Weapon.Bow),
        GearPiece.Of(Weapon.Dagger),
        GearPiece.Of(Shield.Buckler),
        GearPiece.Of(Outfit.Tunic),
    ];

    private readonly Dictionary<GearPiece, GearInfo> infos = new()
    {
        [GearPiece.Of(Weapon.Sword)] = new() { Name = "Longsword", Description = "Quick, even-handed blows.", Icon = 60 },
        [GearPiece.Of(Weapon.Axe)] = new() { Name = "Battle axe", Description = "Harder, slower blows than a sword's.", Icon = 61, Price = 35 },
        [GearPiece.Of(Weapon.Spear)] = new() { Name = "Spear", Description = "A long reach, and a lance from a galloping mount.", Icon = 62, Price = 35 },
        [GearPiece.Of(Weapon.Hammer)] = new() { Name = "War hammer", Description = "The hardest and slowest blows of all.", Icon = 63, Price = 70 },
        [GearPiece.Of(Weapon.Staff)] = new() { Name = "Crystal staff", Description = "Casts firebolts, frost, lightning and healing.", Icon = 64 },
        [GearPiece.Of(Weapon.Dagger)] = new() { Name = "Dagger", Description = "For creeping up and striking from behind.", Icon = 65 },
        [GearPiece.Of(Weapon.Bow)] = new() { Name = "Hunting bow", Description = "Drawn shots, fans of arrows and volleys.", Icon = 66 },
        [GearPiece.Of(Weapon.Greatsword)] = new() { Name = "Greatsword", Description = "Two-handed. Long, heavy cuts that outdo a longsword's.", Icon = 77, Price = 90 },
        [GearPiece.Of(Weapon.Greataxe)] = new() { Name = "Great axe", Description = "Two-handed. The most crushing blows, and the slowest.", Icon = 78, Price = 100 },
        [GearPiece.Of(Weapon.Halberd)] = new() { Name = "Halberd", Description = "Two-handed. The longest reach, and a lance from a galloping mount.", Icon = 79, Price = 80 },
        [GearPiece.Of(Shield.Buckler)] = new() { Name = "Buckler", Description = "Small and quick: much easier to parry with, and blows from the front hurt 5% less.", Icon = 80 },
        [GearPiece.Of(Shield.Kite)] = new() { Name = "Kite shield", Description = "Blocking costs 35% less and lets little through. Blows from the front hurt 10% less.", Icon = 81, Price = 75 },
        [GearPiece.Of(Shield.Tower)] = new() { Name = "Tower shield", Description = "Blocking costs 55% less and lets nothing through. Blows from the front hurt 15% less.", Icon = 82, Price = 130 },
        [GearPiece.Of(Outfit.Tunic)] = new() { Name = "Tunic", Description = "Plain traveling clothes. No special effect.", Icon = 67 },
        [GearPiece.Of(Outfit.Armor)] = new() { Name = "Plate armor", Description = "Heavy defense: you are hurt 20% less.", Icon = 68, Price = 110 },
        [GearPiece.Of(Outfit.Robe)] = new() { Name = "Mage's robe", Description = "Spells hurt 15% more, and mana returns 35% faster.", Icon = 69, Price = 110 },
        [GearPiece.Of(Outfit.Dress)] = new() { Name = "Dress", Description = "A laced bodice and a long skirt, for the feminine figure. No special effect.", Icon = 70, Price = 30 },
        [GearPiece.Of(Hat.Wizard)] = new() { Name = "Wizard hat", Description = "Spells hurt 10% more and cost 20% less mana.", Icon = 71, Price = 65 },
        [GearPiece.Of(Hat.Helmet)] = new() { Name = "Helmet", Description = "You are hurt 10% less.", Icon = 72, Price = 60 },
        [GearPiece.Of(Hat.Straw)] = new() { Name = "Straw hat", Description = "Cool in the sun: stamina returns 25% faster.", Icon = 73, Price = 25 },
        [GearPiece.Of(Hat.Feather)] = new() { Name = "Feather cap", Description = "An archer's cap: arrows hurt 15% more.", Icon = 74, Price = 50 },
        [GearPiece.Of(Hat.Crown)] = new() { Name = "Crown", Description = "Your art's resolve gathers 25% faster.", Icon = 75 },
        [GearPiece.Of(Hat.Bandana)] = new() { Name = "Bandana", Description = "Melee blows hurt 10% more.", Icon = 76, Price = 50 },
    };

    /// <inheritdoc />
    public BodyType Body { get; set; }

    /// <inheritdoc />
    public Weapon Weapon => Owned(GearPiece.Of(Saved.Weapon)) ? Saved.Weapon : Weapon.None;

    /// <inheritdoc />
    public Shield Shield => Weapon.TwoHanded ? Shield.None : Chosen;

    /// <inheritdoc />
    public Shield SetAside => Weapon.TwoHanded ? Chosen : Shield.None;

    /// <inheritdoc />
    public Outfit Outfit => Owned(GearPiece.Of(Saved.Outfit)) && Saved.Outfit.Fits(Body) ? Saved.Outfit : Outfit.Tunic;

    /// <inheritdoc />
    public Hat Hat => Owned(GearPiece.Of(Saved.Hat)) ? Saved.Hat : Hat.None;

    /// <inheritdoc />
    public IReadOnlyList<GearPiece> Pieces { get; } =
    [
        .. Enum.GetValues<Weapon>().Where(weapon => weapon != Weapon.None).Select(GearPiece.Of),
        .. Enum.GetValues<Shield>().Where(shield => shield != Shield.None).Select(GearPiece.Of),
        .. Enum.GetValues<Outfit>().Select(GearPiece.Of),
        .. Enum.GetValues<Hat>().Where(hat => hat != Hat.None).Select(GearPiece.Of),
    ];

    private Loadout Saved => satchel.Equipped ?? new Loadout();

    private Shield Chosen => Owned(GearPiece.Of(Saved.Shield)) ? Saved.Shield : Shield.None;

    /// <inheritdoc />
    public GearInfo Info(GearPiece piece) => infos[piece];

    /// <inheritdoc />
    public bool Owned(GearPiece piece) => starting.Contains(piece) || (infos.ContainsKey(piece) && satchel.Level(Key(piece)) > 0);

    /// <inheritdoc />
    public bool Fits(GearPiece piece)
        => piece.Kind switch
        {
            GearKind.Outfit => ((Outfit)piece.Number).Fits(Body),
            GearKind.Shield => !Weapon.TwoHanded,
            _ => true,
        };

    /// <inheritdoc />
    public bool Equipped(GearPiece piece)
        => piece.Kind switch
        {
            GearKind.Weapon => piece == GearPiece.Of(Weapon),
            GearKind.Outfit => piece == GearPiece.Of(Outfit),
            GearKind.Hat => piece == GearPiece.Of(Hat),
            _ => piece == GearPiece.Of(Shield),
        };

    /// <inheritdoc />
    public bool Grant(GearPiece piece)
    {
        if (!infos.ContainsKey(piece) || Owned(piece))
        {
            return false;
        }

        satchel.Raise(Key(piece));
        return true;
    }

    /// <inheritdoc />
    public bool Buy(GearPiece piece)
        => !Owned(piece) && infos.TryGetValue(piece, out GearInfo? info) && info.Price > 0 && satchel.Pay(info.Price) && Grant(piece);

    /// <inheritdoc />
    public bool Toggle(GearPiece piece)
    {
        if (!Owned(piece) || !Fits(piece))
        {
            return false;
        }

        bool on = !Equipped(piece);
        satchel.Equipped = piece.Kind switch
        {
            GearKind.Weapon => Saved with { Weapon = on ? (Weapon)piece.Number : Weapon.None },
            GearKind.Outfit => Saved with { Outfit = on ? (Outfit)piece.Number : Outfit.Tunic },
            GearKind.Hat => Saved with { Hat = on ? (Hat)piece.Number : Hat.None },
            _ => Saved with { Shield = on ? (Shield)piece.Number : Shield.None },
        };
        return Equipped(piece);
    }

    /// <inheritdoc />
    public void Adopt(Appearance appearance, PlayStyle style)
    {
        if (satchel.Equipped is not null)
        {
            return;
        }

        Grant(GearPiece.Of(appearance.Weapon));
        Grant(GearPiece.Of(appearance.Outfit));
        Grant(GearPiece.Of(appearance.Hat));
        Weapon weapon = style switch
        {
            PlayStyle.Mage => Weapon.Staff,
            PlayStyle.Ranger => Weapon.Bow,
            PlayStyle.Rogue => Weapon.Dagger,
            _ => appearance.Weapon,
        };
        satchel.Equipped = new Loadout { Weapon = weapon, Outfit = appearance.Outfit, Hat = appearance.Hat };
    }

    /// <inheritdoc />
    public Appearance Dress(Appearance appearance)
        => (appearance with { Weapon = Weapon, Shield = Shield, Outfit = Outfit, Hat = Hat }).Fitted();

    /// <inheritdoc />
    public Boons Enhance(Boons boons)
    {
        Outfit outfit = Outfit;
        Hat hat = Hat;
        return boons with
        {
            Melee = boons.Melee * (hat == Hat.Bandana ? bandanaMelee : 1),
            Arrows = boons.Arrows * (hat == Hat.Feather ? featherArrows : 1),
            Spells = boons.Spells * (outfit == Outfit.Robe ? robeSpells : 1) * (hat == Hat.Wizard ? wizardSpells : 1),
            Taken = boons.Taken * (outfit == Outfit.Armor ? armorTaken : 1) * (hat == Hat.Helmet ? helmetTaken : 1),
            Valor = boons.Valor * (hat == Hat.Crown ? crownValor : 1),
            SpellCost = boons.SpellCost * (hat == Hat.Wizard ? wizardCost : 1),
            ManaHaste = boons.ManaHaste * (outfit == Outfit.Robe ? robeMana : 1),
            StaminaHaste = boons.StaminaHaste * (hat == Hat.Straw ? strawStamina : 1),
        };
    }

    private string Key(GearPiece piece) => $"gear:{piece}";
}
