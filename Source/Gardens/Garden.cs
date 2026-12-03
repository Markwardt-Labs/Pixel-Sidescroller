namespace Markwardt.PixelSidescroller;

/// <summary>The rules of the garden beds: sowing, growing and harvesting.</summary>
internal interface IGarden
{
    /// <summary>Gets what can be planted, in the order the bed art has them.</summary>
    IReadOnlyList<Crop> Crops { get; }

    /// <summary>Gets what a bed is growing.</summary>
    /// <param name="bed">The bed.</param>
    /// <returns>The crop, or null when the bed is bare.</returns>
    Crop? Growing(string bed);

    /// <summary>Gets how far along a bed is.</summary>
    /// <param name="bed">The bed.</param>
    /// <returns>From 0 to 1, where 1 is ripe; 0 when bare.</returns>
    double Progress(string bed);

    /// <summary>Gets which frame of the bed's art shows it as it is.</summary>
    /// <param name="bed">The bed.</param>
    /// <returns>The frame.</returns>
    int Frame(string bed);

    /// <summary>Plants one of what is carried in a bare bed.</summary>
    /// <param name="bed">The bed.</param>
    /// <param name="item">The item to plant.</param>
    /// <returns>Whether it was planted.</returns>
    bool Sow(string bed, string item);

    /// <summary>Gathers a ripe bed, leaving it bare.</summary>
    /// <param name="bed">The bed.</param>
    /// <returns>How many were gathered, 0 when there was nothing ripe.</returns>
    int Harvest(string bed);

    /// <summary>Lets every bed grow.</summary>
    /// <param name="seconds">How much growing time passes.</param>
    /// <param name="dark">Whether it is night, which hurries what blooms by night.</param>
    void Grow(double seconds, bool dark = false);
}

/// <inheritdoc cref="IGarden" />
internal sealed class Garden(ISatchel satchel) : IGarden
{
    // The bare, sown and sprouting frames come first, then a young and a ripe one for each crop.
    private readonly int shared = 3;
    private readonly double sproutsAt = 0.15;
    private readonly double leavesAt = 0.45;

    /// <inheritdoc />
    public IReadOnlyList<Crop> Crops { get; } =
    [
        new() { Item = "redleaf", Seconds = 150, Yield = 3 },
        new() { Item = "moonflower", Seconds = 240, Yield = 3, Nightblooming = true },
        new() { Item = "glowcap", Seconds = 240, Yield = 3 },
    ];

    /// <inheritdoc />
    public Crop? Growing(string bed) => satchel.Planted(bed) is Planting planting ? Crops.FirstOrDefault(crop => crop.Item == planting.Crop) : null;

    /// <inheritdoc />
    public double Progress(string bed)
        => Growing(bed) is Crop crop ? Math.Clamp(satchel.Planted(bed)!.Grown / crop.Seconds, 0, 1) : 0;

    /// <inheritdoc />
    public int Frame(string bed)
    {
        if (Growing(bed) is not Crop crop)
        {
            return 0;
        }

        double progress = Progress(bed);
        if (progress < sproutsAt)
        {
            return 1;
        }

        return progress < leavesAt ? 2 : shared + (Crops.TakeWhile(other => other != crop).Count() * 2) + (progress < 1 ? 0 : 1);
    }

    /// <inheritdoc />
    public bool Sow(string bed, string item)
    {
        if (satchel.Planted(bed) is not null || Crops.All(crop => crop.Item != item) || !satchel.Spend(new Dictionary<string, int> { [item] = 1 }))
        {
            return false;
        }

        satchel.Plant(bed, new Planting { Crop = item });
        return true;
    }

    /// <inheritdoc />
    public int Harvest(string bed)
    {
        if (Growing(bed) is not Crop crop || Progress(bed) < 1)
        {
            return 0;
        }

        satchel.Clear(bed);
        satchel.Add(crop.Item, crop.Yield);
        return crop.Yield;
    }

    /// <inheritdoc />
    public void Grow(double seconds, bool dark = false)
    {
        foreach (Crop crop in Crops)
        {
            satchel.Nurture(crop.Item, dark && crop.Nightblooming ? seconds * 2 : seconds, crop.Seconds);
        }
    }
}
