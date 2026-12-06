namespace Markwardt.PixelSidescroller;

/// <summary>The charms owned and worn, and what the worn ones do.</summary>
internal interface ICharms
{
    /// <summary>Gets how many can be worn at once.</summary>
    int Slots { get; }

    /// <summary>Gets what stamina and mana recovery is multiplied by.</summary>
    float Recovery { get; }

    /// <summary>Gets the health each felled enemy gives back.</summary>
    float Leech { get; }

    /// <summary>Gets the health that comes back each second.</summary>
    float Mending { get; }

    /// <summary>Gets how many more coins fallen enemies leave.</summary>
    float Fortune { get; }

    /// <summary>Gets what is said and shown of a charm.</summary>
    /// <param name="charm">The charm.</param>
    /// <returns>Its description.</returns>
    CharmInfo Info(Charm charm);

    /// <summary>Gets whether a charm is owned.</summary>
    /// <param name="charm">The charm.</param>
    /// <returns>Whether it is.</returns>
    bool Owned(Charm charm);

    /// <summary>Gets whether a charm is being worn.</summary>
    /// <param name="charm">The charm.</param>
    /// <returns>Whether it is.</returns>
    bool Worn(Charm charm);

    /// <summary>Gives a charm, which is put straight on when there is a slot free.</summary>
    /// <param name="charm">The charm.</param>
    /// <returns>Whether it was new.</returns>
    bool Grant(Charm charm);

    /// <summary>Buys a charm the market sells.</summary>
    /// <param name="charm">The charm.</param>
    /// <returns>Whether it was bought.</returns>
    bool Buy(Charm charm);

    /// <summary>
    /// Puts an owned charm on, taking off the one longest worn when no slot is free, or takes it off if it is on.
    /// </summary>
    /// <param name="charm">The charm.</param>
    /// <returns>Whether it is worn afterwards.</returns>
    bool Toggle(Charm charm);

    /// <summary>Adds what the worn charms do for a fight.</summary>
    /// <param name="boons">What gear, potions and traits already do.</param>
    /// <param name="health">The share of health left, from 0 to 1.</param>
    /// <returns>All of it together.</returns>
    Boons Enhance(Boons boons, float health);
}

/// <inheritdoc cref="ICharms" />
internal sealed class Charms(ISatchel satchel, IProgression progression) : ICharms
{
    private readonly int secondSlotLevel = 5;
    private readonly float recovery = 1.35f;
    private readonly float leech = 8;
    private readonly float mending = 1;
    private readonly float ember = 1.25f;
    private readonly float laurel = 0.85f;
    private readonly float pull = 3;
    private readonly float seal = 0.9f;
    private readonly float fortune = 1.2f;
    private readonly float coinPull = 2;
    private readonly float focus = 1.33f;
    private readonly float thrift = 0.9f;
    private readonly Dictionary<Charm, CharmInfo> infos = new()
    {
        [Charm.Toadstone] = new() { Name = "Toadstone", Description = "Poison cannot take hold of you.", Icon = 18, Price = 45 },
        [Charm.Lodestone] = new() { Name = "Lodestone", Description = "Coins fly to you from three times as far.", Icon = 19, Price = 60 },
        [Charm.Wellspring] = new() { Name = "Wellspring Pearl", Description = "Stamina and mana come back a third sooner.", Icon = 20 },
        [Charm.Fang] = new() { Name = "Leech Fang", Description = "Each enemy that falls gives back 8 health.", Icon = 21 },
        [Charm.Ember] = new() { Name = "Last Ember", Description = "Below half health, blows, arrows and spells hurt 25% more.", Icon = 22 },
        [Charm.Jelly] = new() { Name = "Royal Jelly", Description = "Wounds slowly close: 1 health every second.", Icon = 39 },
        [Charm.Winter] = new() { Name = "Winter Heart", Description = "The cold cannot take you, and your feet hold on ice.", Icon = 50 },
        [Charm.Laurel] = new() { Name = "Victor's Laurel", Description = "Whatever strikes you does a sixth less harm.", Icon = 51 },
        [Charm.Heron] = new() { Name = "Heron Plume", Description = "Bog water does not slow you, and no tongue can drag you.", Icon = 56 },
        [Charm.Skylark] = new() { Name = "Skylark Feather", Description = "Hold jump in the air to glide gently down.", Icon = 58 },
        [Charm.Salamander] = new() { Name = "Salamander Scale", Description = "Flame vents and thrown coals cannot burn you.", Icon = 88 },
        [Charm.Seal] = new() { Name = "Warden's Seal", Description = "Whatever strikes you does a tenth less harm.", Icon = 91 },
        [Charm.Coin] = new() { Name = "League Lantern", Description = "Fallen enemies leave a fifth more coins, and coins fly to you from twice as far.", Icon = 92 },
        [Charm.Brand] = new() { Name = "Covenant Brand", Description = "Blades and arrows are set alight.", Icon = 93 },
        [Charm.Lens] = new() { Name = "Circle's Lens", Description = "The Art meter fills a third faster, and spells cost a tenth less mana.", Icon = 94 },
        [Charm.Lamp] = new() { Name = "Foreman's Lamp", Description = "Hauls from the Old Workings hold a quarter more coins, and each trip down opens with a boon.", Icon = 90 },
    };

    /// <inheritdoc />
    public int Slots => progression.Level >= secondSlotLevel ? 2 : 1;

    /// <inheritdoc />
    public float Recovery => Worn(Charm.Wellspring) ? recovery : 1;

    /// <inheritdoc />
    public float Leech => Worn(Charm.Fang) ? leech : 0;

    /// <inheritdoc />
    public float Mending => Worn(Charm.Jelly) ? mending : 0;

    /// <inheritdoc />
    public float Fortune => Worn(Charm.Coin) ? fortune : 1;

    /// <inheritdoc />
    public CharmInfo Info(Charm charm) => infos[charm];

    /// <inheritdoc />
    public bool Owned(Charm charm) => satchel.Level(Key(charm)) > 0;

    /// <inheritdoc />
    public bool Worn(Charm charm) => Wearing().Contains(charm);

    /// <inheritdoc />
    public bool Grant(Charm charm)
    {
        if (Owned(charm))
        {
            return false;
        }

        satchel.Raise(Key(charm));
        if (Wearing().Count < Slots)
        {
            Toggle(charm);
        }

        return true;
    }

    /// <inheritdoc />
    public bool Buy(Charm charm) => !Owned(charm) && infos[charm].Price > 0 && satchel.Pay(infos[charm].Price) && Grant(charm);

    /// <inheritdoc />
    public bool Toggle(Charm charm)
    {
        if (!Owned(charm))
        {
            return false;
        }

        List<Charm> worn = Wearing();
        bool on = !worn.Remove(charm);
        if (on)
        {
            worn.Add(charm);
            worn.RemoveRange(0, Math.Max(worn.Count - Slots, 0));
        }

        satchel.Worn = [.. worn.Select(one => one.ToString())];
        return on;
    }

    /// <inheritdoc />
    public Boons Enhance(Boons boons, float health)
    {
        float fury = Worn(Charm.Ember) && health < 0.5f ? ember : 1;
        return boons with
        {
            Melee = boons.Melee * fury,
            Arrows = boons.Arrows * fury,
            Spells = boons.Spells * fury,
            CoinPull = Worn(Charm.Lodestone) ? pull : Worn(Charm.Coin) ? coinPull : 1,
            Coating = boons.Coating == Coating.None && Worn(Charm.Brand) ? Coating.Cinder : boons.Coating,
            Valor = boons.Valor * (Worn(Charm.Lens) ? focus : 1),
            SpellCost = boons.SpellCost * (Worn(Charm.Lens) ? thrift : 1),
            PoisonProof = Worn(Charm.Toadstone),
            SureFooted = Worn(Charm.Winter),
            Wading = boons.Wading || Worn(Charm.Heron),
            Fireproof = boons.Fireproof || Worn(Charm.Salamander),
            Anchored = Worn(Charm.Heron),
            Gliding = Worn(Charm.Skylark),
            Taken = boons.Taken * (Worn(Charm.Laurel) ? laurel : 1) * (Worn(Charm.Seal) ? seal : 1),
        };
    }

    private string Key(Charm charm) => $"charm:{charm}";

    // A saved file may name what is not owned, or more than can be worn.
    private List<Charm> Wearing()
        => [.. satchel.Worn
            .Select(name => Enum.TryParse(name, out Charm charm) && Enum.IsDefined(charm) ? charm : (Charm?)null)
            .OfType<Charm>()
            .Where(Owned)
            .Distinct()
            .Take(Slots)];
}
