namespace Markwardt.PixelSidescroller;

/// <summary>The record of what has been felled, and what has been learned from felling it.</summary>
internal interface IBestiary
{
    /// <summary>Gets every entry, in the order they are listed.</summary>
    IReadOnlyList<BestiaryEntry> Entries { get; }

    /// <summary>Gets how well each sort of enemy is known.</summary>
    MasterySet Mastery { get; }

    /// <summary>Gets how many of a sort have fallen.</summary>
    /// <param name="kind">The sort.</param>
    /// <returns>The count.</returns>
    int Slain(EnemyKind kind);

    /// <summary>Records one as fallen.</summary>
    /// <param name="kind">The sort.</param>
    /// <returns>The rank just reached, or null when it did not rise.</returns>
    int? Record(EnemyKind kind);
}

/// <inheritdoc cref="IBestiary" />
internal sealed class Bestiary(ISatchel satchel) : IBestiary
{
    /// <inheritdoc />
    public IReadOnlyList<BestiaryEntry> Entries { get; } =
    [
        Common(EnemyKind.Slime, "Slime", "Drips of the deep that learned to hop. Its touch carries venom.", "Slow to leap. Strike as it lands."),
        Common(EnemyKind.Bat, "Great bat", "Hangs on the dark and swoops at whoever passes.", "Hit it at the bottom of its swoop, or shoot it from below."),
        Common(EnemyKind.Skeleton, "Skeleton", "The old dead of the Wilds, still holding their swords.", "It raises its blade high before it strikes. Step back, then in."),
        Common(EnemyKind.Bandit, "Bandit", "Hooded archers who work the east road.", "Slow to draw. Close the distance while the string is back."),
        Common(EnemyKind.Briar, "Briar", "A rooted thorn that spits its seeds.", "Dry wood: fire does double. Seeds can be struck back."),
        Common(EnemyKind.Shellback, "Shellback", "A beetle the size of a cart wheel, armoured in front and slow to turn.", "Get behind it, or flip it with a heavy blow."),
        Common(EnemyKind.Spider, "Cave spider", "Waits on a thread and drops on whoever walks beneath. Its web holds fast.", "Look up. A shot brings it down before it is ready."),
        Common(EnemyKind.EmberSlime, "Ember slime", "A slime with a coal for a heart.", "Water or frost cools its crust. Then it breaks easily."),
        Common(EnemyKind.Wisp, "Wisp", "A cold light that throws sparks from afar.", "Frail. One good shot ends it."),
        Common(EnemyKind.FrostWolf, "Frost wolf", "White hunters of the pass. One howl brings the pack.", "Jump its pounce. Fire sears it."),
        Common(EnemyKind.Imp, "Snow imp", "Small, spiteful and a very good shot with a snowball.", "Fire melts it. It will not stand its ground."),
        Common(EnemyKind.Toad, "Mire toad", "A toad grown to the size of a hound, and as patient as the mud.", "Its tongue drags you in. Dodge or block it, then strike while it gathers itself."),
        Common(EnemyKind.Sapper, "Goblin sapper", "A goblin who has found the powder stores of the Windspire.", "Strike a bomb to bat it back. Frost or water snuffs it."),
        Tough(EnemyKind.Drowned, "Drowned", "One who walked into the mire and has not stopped walking.", "A skull showing above the bog is not a stone. Strike it first, or step back as it climbs out."),
        Tough(EnemyKind.Shieldbearer, "Shieldbearer", "A guard of the old king who never laid down their shield.", "Blows from the front glance off. Get behind it, break its guard with a heavy blow, or answer as it follows through."),
        Tough(EnemyKind.Brute, "Brute", "An orc with a club and no patience.", "A long windup. Dodge through it and punish the back."),
        Tough(EnemyKind.Golem, "Stone golem", "Boulders that got up and walked.", "Blades glance off. Use magic, and jump the wave."),
        Tough(EnemyKind.Mimic, "Mimic", "A chest that bites.", "Watch the lid of a chest before opening it."),
        Boss(EnemyKind.SlimeQueen, "The Slime Queen", "Mother of every slime in the cave.", "Mind the brood when she calls it."),
        Boss(EnemyKind.BarrowKing, "The Barrow King", "He has ruled his mound long past his death.", "Jump the shockwave. Clear what he calls up."),
        Boss(EnemyKind.Troll, "The Rime Troll", "A troll that wears the winter as armour.", "Melt its coat with fire, then strike while it is bare."),
        Boss(EnemyKind.Gulper, "Old Gulper", "The oldest thing in the Mirefen, with reeds growing on its back.", "Leap the waves its belly sends out. Gas will burn under it as under anything."),
        Boss(EnemyKind.Warden, "The Brass Warden", "Built to guard the great bell, and never told to stop.", "Brass turns every blow. Ring a bell beside it, and strike while it reels."),
    ];

    /// <inheritdoc />
    public MasterySet Mastery => Entries.Aggregate(default(MasterySet), (set, entry) => set.With(entry.Kind, Rank(entry)));

    /// <inheritdoc />
    public int Slain(EnemyKind kind)
        => satchel.Level(Key(kind));

    /// <inheritdoc />
    public int? Record(EnemyKind kind)
    {
        if (Entries.FirstOrDefault(entry => entry.Kind == kind) is not BestiaryEntry entry)
        {
            return null;
        }

        int before = Rank(entry);
        satchel.Raise(Key(kind));
        int after = Rank(entry);
        return after > before ? after : null;
    }

    private static BestiaryEntry Common(EnemyKind kind, string name, string lore, string weakness)
        => new() { Kind = kind, Name = name, Lore = lore, Weakness = weakness, Studied = 5, Mastered = 20 };

    private static BestiaryEntry Tough(EnemyKind kind, string name, string lore, string weakness)
        => new() { Kind = kind, Name = name, Lore = lore, Weakness = weakness, Studied = 3, Mastered = 10 };

    private static BestiaryEntry Boss(EnemyKind kind, string name, string lore, string weakness)
        => new() { Kind = kind, Name = name, Lore = lore, Weakness = weakness, Studied = 1, Mastered = 3 };

    private string Key(EnemyKind kind)
        => $"slain:{kind}";

    private int Rank(BestiaryEntry entry)
    {
        int slain = Slain(entry.Kind);
        return slain >= entry.Mastered ? 2 : slain >= entry.Studied ? 1 : 0;
    }
}
