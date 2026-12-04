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
        Common(EnemyKind.Slime, "Slime", "Drips of the deep that learned to hop. Its touch carries venom.", "Slow to leap."),
        Common(EnemyKind.Bat, "Great bat", "Hangs on the dark and swoops at whoever passes.", "In reach at the bottom of its swoop, and to shots from below."),
        Common(EnemyKind.Skeleton, "Skeleton", "The old dead of the Wilds, still holding their swords.", "It raises its blade high before it strikes."),
        Common(EnemyKind.Bandit, "Bandit", "Hooded archers who work the east road.", "Slow to draw."),
        Common(EnemyKind.Briar, "Briar", "A rooted thorn that spits its seeds.", "Dry wood: fire does double. Its seeds can be struck back."),
        Common(EnemyKind.Shellback, "Shellback", "A beetle the size of a cart wheel, armoured in front and slow to turn.", "Open from behind. A heavy blow flips it."),
        Common(EnemyKind.Spider, "Cave spider", "Waits on a thread and drops on whoever walks beneath. Its web holds fast.", "A shot brings it down before it is ready."),
        Common(EnemyKind.EmberSlime, "Ember slime", "A slime with a coal for a heart.", "Water or frost cools its crust, and it breaks easily."),
        Common(EnemyKind.Wisp, "Wisp", "A cold light that throws sparks from afar.", "Frail."),
        Common(EnemyKind.FrostWolf, "Frost wolf", "White hunters of the pass. One howl brings the pack.", "Fire sears it."),
        Common(EnemyKind.Imp, "Snow imp", "Small, spiteful and a very good shot with a snowball.", "Fire melts it."),
        Common(EnemyKind.Toad, "Mire toad", "A toad grown to the size of a hound, and as patient as the mud.", "Open while it gathers itself after its tongue."),
        Common(EnemyKind.Sapper, "Goblin sapper", "A goblin who has found the powder stores of the Windspire.", "Its bombs can be batted back. Frost or water snuffs them."),
        Common(EnemyKind.CinderHound, "Cinder hound", "A hound of banked coals. One bay brings the pack.", "Fire barely marks it. Frost and water bite deep."),
        Common(EnemyKind.PyreImp, "Pyre imp", "Something small that climbed out of the fires with its hands full.", "Fire barely marks it. Frost and water bite deep."),
        Tough(EnemyKind.Drowned, "Drowned", "One who walked into the mire and has not stopped walking.", "A skull showing above the bog is not a stone, and can be struck."),
        Tough(EnemyKind.Shieldbearer, "Shieldbearer", "A guard of the old king who never laid down their shield.", "Open from behind, to a heavy blow, and as it follows through."),
        Tough(EnemyKind.Brute, "Brute", "An orc with a club and no patience.", "A long windup, and an open back after it."),
        Tough(EnemyKind.Golem, "Stone golem", "Boulders that got up and walked.", "Blades glance off; magic does not."),
        Tough(EnemyKind.Mimic, "Mimic", "A chest that bites.", "Its lid gives it away."),
        Boss(EnemyKind.SlimeQueen, "The Slime Queen", "Mother of every slime in the cave.", "She calls up her brood."),
        Boss(EnemyKind.BarrowKing, "The Barrow King", "He has ruled his mound long past his death.", "He drives a shockwave and calls up bats."),
        Boss(EnemyKind.Troll, "The Rime Troll", "A troll that wears the winter as armour.", "Fire melts its coat and leaves it bare."),
        Boss(EnemyKind.Gulper, "Old Gulper", "The oldest thing in the Mirefen, with reeds growing on its back.", "Gas burns under it as under anything."),
        Boss(EnemyKind.Warden, "The Brass Warden", "Built to guard the great bell, and never told to stop.", "Brass turns every blow unless a bell rung beside it has it reeling."),
        Boss(EnemyKind.Colossus, "The Slag Colossus", "What the mountain threw out, standing up and walking.", "Blades glance off until frost or water cools its crust."),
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
