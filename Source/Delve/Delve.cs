namespace Markwardt.PixelSidescroller;

/// <summary>
/// The rules of the Old Workings: how far this trip has gone, the haul that grows with each chamber cleared and the
/// boons chosen along the way. Boons and haul end with the trip; only the haul brought up is kept.
/// </summary>
internal interface IDelve
{
    /// <summary>Gets how many chambers this trip has cleared.</summary>
    int Depth { get; }

    /// <summary>Gets the deepest any trip has cleared.</summary>
    int Deepest { get; }

    /// <summary>Gets what has been gathered and not yet brought up.</summary>
    DelveHaul Haul { get; }

    /// <summary>Gets how many boons are waiting to be chosen.</summary>
    int Picks { get; }

    /// <summary>Gets the boons on offer for the next choice; empty with none waiting.</summary>
    IReadOnlyList<DelveBoon> Offer { get; }

    /// <summary>Gets the boons held, one entry for each time one was taken.</summary>
    IReadOnlyList<DelveBoon> Held { get; }

    /// <summary>Gets the health each fallen enemy gives back.</summary>
    float Leech { get; }

    /// <summary>Gets what a boon is called and does.</summary>
    /// <param name="boon">The boon.</param>
    /// <returns>Its name and effect.</returns>
    BoonInfo Info(DelveBoon boon);

    /// <summary>Sets out afresh, with nothing in the haul and no boons.</summary>
    /// <param name="primed">Whether a boon is waiting from the start.</param>
    void Begin(bool primed);

    /// <summary>Records the next chamber cleared: its share goes in the haul and a boon waits to be chosen.</summary>
    /// <param name="chamber">The chamber, from 1.</param>
    /// <param name="rich">Whether something worn makes the haul richer.</param>
    /// <returns>What it added.</returns>
    DelveHaul Clear(int chamber, bool rich);

    /// <summary>Takes one of the boons on offer.</summary>
    /// <param name="boon">The boon.</param>
    /// <returns>Whether it was on offer.</returns>
    bool Take(DelveBoon boon);

    /// <summary>Ends the trip with the haul brought up, which goes into the satchel.</summary>
    /// <returns>What was brought up.</returns>
    DelveHaul Bank();

    /// <summary>Ends the trip with the haul left behind.</summary>
    /// <returns>What was lost.</returns>
    DelveHaul Lose();

    /// <summary>Adds what the boons held do to a fight.</summary>
    /// <param name="boons">What else is at work.</param>
    /// <returns>Both together.</returns>
    Boons Enhance(Boons boons);

    /// <summary>Gets the trip as it stands, to be saved.</summary>
    /// <returns>The trip.</returns>
    DelveRun Snapshot();

    /// <summary>Takes up a saved trip.</summary>
    /// <param name="run">The trip, or null for none under way.</param>
    void Restore(DelveRun? run);
}

/// <inheritdoc />
internal sealed class Delve(ISatchel satchel, IVitals vitals) : IDelve
{
    private readonly string record = "delve:deepest";
    private readonly int choices = 3;
    private readonly float might = 1.15f;
    private readonly float hide = 0.88f;
    private readonly float haste = 1.4f;
    private readonly float fervour = 1.5f;
    private readonly float thirst = 6;
    private readonly float spring = 1.12f;
    private readonly float greedHarm = 1.15f;
    private readonly float greedShare = 0.5f;
    private readonly float lampShare = 0.25f;

    // What each chamber is worth, the first first. Anything deeper is worth what the last is.
    private readonly IReadOnlyList<DelveHaul> shares =
    [
        new() { Coins = 20, Items = new Dictionary<string, int> { ["iron"] = 1 } },
        new() { Coins = 30, Items = new Dictionary<string, int> { ["crystal"] = 1 } },
        new() { Coins = 45, Items = new Dictionary<string, int> { ["starmetal"] = 1, ["healing"] = 1 } },
        new() { Coins = 65, Items = new Dictionary<string, int> { ["starmetal"] = 2, ["crystal"] = 1 } },
        new() { Coins = 110, Items = new Dictionary<string, int> { ["starmetal"] = 3, ["heartstone"] = 1 } },
    ];

    private readonly Dictionary<DelveBoon, BoonInfo> infos = new()
    {
        [DelveBoon.Whetted] = new() { Name = "Whetted", Description = "Blows, arrows and spells hurt 15% more.", Stacks = true },
        [DelveBoon.Hardened] = new() { Name = "Hardened", Description = "You are hurt 12% less.", Stacks = true },
        [DelveBoon.Tireless] = new() { Name = "Tireless", Description = "Stamina and mana come back 40% faster." },
        [DelveBoon.Fervent] = new() { Name = "Fervent", Description = "The Art meter fills 50% faster." },
        [DelveBoon.Thirsting] = new() { Name = "Thirsting", Description = "Each enemy that falls gives back 6 health.", Stacks = true },
        [DelveBoon.Springheeled] = new() { Name = "Springheeled", Description = "You jump higher." },
        [DelveBoon.Kindled] = new() { Name = "Kindled", Description = "Blades and arrows set alight." },
        [DelveBoon.Greedy] = new() { Name = "Greedy", Description = "Later chambers add half as many coins again. You are hurt 15% more." },
        [DelveBoon.Mended] = new() { Name = "Mended", Description = "All your health comes back now.", Stacks = true },
    };

    private readonly Dictionary<string, int> items = new();
    private readonly List<DelveBoon> held = [];
    private readonly List<DelveBoon> offer = [];
    private int coins;

    /// <summary>Gets or sets what picks a number below the one given, which decides what is offered.</summary>
    public Func<int, int> Roll { get; set; } = Random.Shared.Next;

    /// <inheritdoc />
    public int Depth { get; private set; }

    /// <inheritdoc />
    public int Deepest => satchel.Level(record);

    /// <inheritdoc />
    public DelveHaul Haul => new() { Coins = coins, Items = new Dictionary<string, int>(items) };

    /// <inheritdoc />
    public int Picks { get; private set; }

    /// <inheritdoc />
    public IReadOnlyList<DelveBoon> Offer => offer;

    /// <inheritdoc />
    public IReadOnlyList<DelveBoon> Held => held;

    /// <inheritdoc />
    public float Leech => Count(DelveBoon.Thirsting) * thirst;

    /// <inheritdoc />
    public BoonInfo Info(DelveBoon boon) => infos[boon];

    /// <inheritdoc />
    public void Begin(bool primed)
    {
        Restore(null);
        if (primed)
        {
            Earn();
        }
    }

    /// <inheritdoc />
    public DelveHaul Clear(int chamber, bool rich)
    {
        DelveHaul share = shares[Math.Clamp(chamber, 1, shares.Count) - 1];
        float extra = 1 + (Count(DelveBoon.Greedy) > 0 ? greedShare : 0) + (rich ? lampShare : 0);
        DelveHaul added = share with { Coins = (int)MathF.Round(share.Coins * extra) };
        Depth = Math.Max(Depth, chamber);
        coins += added.Coins;
        foreach ((string item, int amount) in added.Items)
        {
            items[item] = items.GetValueOrDefault(item) + amount;
        }

        while (satchel.Level(record) < Depth)
        {
            satchel.Raise(record);
        }

        Earn();
        return added;
    }

    /// <inheritdoc />
    public bool Take(DelveBoon boon)
    {
        if (Picks <= 0 || !offer.Contains(boon))
        {
            return false;
        }

        held.Add(boon);
        if (boon == DelveBoon.Mended)
        {
            vitals.Heal(vitals.Max);
        }

        Picks--;
        offer.Clear();
        Deal();
        return true;
    }

    /// <inheritdoc />
    public DelveHaul Bank()
    {
        DelveHaul haul = Haul;
        if (haul.Coins > 0)
        {
            satchel.Earn(haul.Coins);
        }

        foreach ((string item, int amount) in haul.Items)
        {
            satchel.Add(item, amount);
        }

        Restore(null);
        return haul;
    }

    /// <inheritdoc />
    public DelveHaul Lose()
    {
        DelveHaul haul = Haul;
        Restore(null);
        return haul;
    }

    /// <inheritdoc />
    public Boons Enhance(Boons boons)
    {
        float harm = MathF.Pow(might, Count(DelveBoon.Whetted));
        return boons with
        {
            Melee = boons.Melee * harm,
            Arrows = boons.Arrows * harm,
            Spells = boons.Spells * harm,
            Taken = boons.Taken * MathF.Pow(hide, Count(DelveBoon.Hardened)) * (Count(DelveBoon.Greedy) > 0 ? greedHarm : 1),
            StaminaHaste = boons.StaminaHaste * (Count(DelveBoon.Tireless) > 0 ? haste : 1),
            ManaHaste = boons.ManaHaste * (Count(DelveBoon.Tireless) > 0 ? haste : 1),
            Valor = boons.Valor * (Count(DelveBoon.Fervent) > 0 ? fervour : 1),
            Leap = boons.Leap * (Count(DelveBoon.Springheeled) > 0 ? spring : 1),

            // An oil already on the blade is not painted over.
            Coating = boons.Coating == Coating.None && Count(DelveBoon.Kindled) > 0 ? Coating.Cinder : boons.Coating,
        };
    }

    /// <inheritdoc />
    public DelveRun Snapshot()
        => new() { Depth = Depth, Coins = coins, Items = new Dictionary<string, int>(items), Boons = [.. held], Picks = Picks, Offer = [.. offer] };

    /// <inheritdoc />
    public void Restore(DelveRun? run)
    {
        Depth = Math.Max(run?.Depth ?? 0, 0);
        coins = Math.Max(run?.Coins ?? 0, 0);
        items.Clear();
        foreach ((string item, int amount) in run?.Items ?? new Dictionary<string, int>())
        {
            items[item] = amount;
        }

        held.Clear();
        held.AddRange((run?.Boons ?? []).Where(Enum.IsDefined));
        Picks = Math.Max(run?.Picks ?? 0, 0);
        offer.Clear();
        offer.AddRange((run?.Offer ?? []).Where(Enum.IsDefined));
        Deal();
    }

    private int Count(DelveBoon boon) => held.Count(one => one == boon);

    private void Earn()
    {
        Picks++;
        Deal();
    }

    // What is offered is settled when a choice is first waiting, so that looking again cannot change it.
    private void Deal()
    {
        if (Picks <= 0)
        {
            offer.Clear();
            return;
        }

        if (offer.Count > 0)
        {
            return;
        }

        List<DelveBoon> left = [.. infos.Keys.Where(boon => infos[boon].Stacks || !held.Contains(boon))];
        while (offer.Count < choices && left.Count > 0)
        {
            int at = Roll(left.Count);
            offer.Add(left[at]);
            left.RemoveAt(at);
        }
    }
}
