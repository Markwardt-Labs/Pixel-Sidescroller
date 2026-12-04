namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks sowing, growing, harvesting and what the planting menu offers.</summary>
internal sealed class GardenTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Garden garden = null!;

    /// <summary>Starts with bare beds and two redleaf in the satchel.</summary>
    [Setup]
    public void Reset()
    {
        satchel = new Satchel();
        satchel.Add("redleaf", 2);
        garden = new Garden(satchel);
    }

    /// <summary>Sowing takes one from the satchel, and only a bare bed can be sown with something carried.</summary>
    [Test]
    public void SowsABareBed()
    {
        garden.Sow("a", "bone").ShouldBeFalse();
        garden.Sow("a", "moonflower").ShouldBeFalse();
        garden.Growing("a").ShouldBeNull();
        garden.Frame("a").ShouldBe(0);

        garden.Sow("a", "redleaf").ShouldBeTrue();

        garden.Growing("a")!.Item.ShouldBe("redleaf");
        satchel.Count("redleaf").ShouldBe(1);
        garden.Sow("a", "redleaf").ShouldBeFalse();
        satchel.Count("redleaf").ShouldBe(1);
    }

    /// <summary>A bed goes through each of its stages and gives its yield once.</summary>
    [Test]
    public void GrowsAndIsHarvestedOnce()
    {
        garden.Sow("a", "redleaf");
        List<int> frames = [garden.Frame("a")];
        foreach (double seconds in new[] { 30.0, 45, 75 })
        {
            garden.Harvest("a").ShouldBe(0);
            garden.Grow(seconds);
            frames.Add(garden.Frame("a"));
        }

        frames.ShouldBe([1, 2, 3, 4]);
        garden.Progress("a").ShouldBe(1);

        garden.Harvest("a").ShouldBe(3);

        satchel.Count("redleaf").ShouldBe(4);
        garden.Growing("a").ShouldBeNull();
        garden.Harvest("a").ShouldBe(0);
    }

    /// <summary>Each crop has its own young and ripe frames.</summary>
    [Test]
    public void ShowsEachCropItsOwnWay()
    {
        foreach ((Crop crop, int index) in garden.Crops.Select((crop, index) => (crop, index)))
        {
            satchel.Add(crop.Item);
            garden.Sow(crop.Item, crop.Item).ShouldBeTrue();
            garden.Grow(crop.Seconds / 2);
            garden.Frame(crop.Item).ShouldBe(3 + (index * 2));
            garden.Grow(crop.Seconds);
            garden.Frame(crop.Item).ShouldBe(4 + (index * 2));
            garden.Harvest(crop.Item);
        }

        Image art = GD.Load<Texture2D>("res://Assets/Props/GardenBed.png").GetImage();
        art.GetWidth().ShouldBe(32 * (3 + (garden.Crops.Count * 2)));
    }

    /// <summary>Beds are saved with the satchel, and growing alone does not call for a save.</summary>
    [Test]
    public void IsSavedWithTheSatchel()
    {
        garden.Sow("a", "redleaf");
        int revision = satchel.Revision;

        garden.Grow(40);

        satchel.Revision.ShouldBe(revision);
        string saved = JsonSerializer.Serialize(satchel.Snapshot());
        Satchel restored = new();
        restored.Restore(JsonSerializer.Deserialize<SatchelState>(saved)!);
        new Garden(restored).Progress("a").ShouldBe(40.0 / 150, 0.001);
        garden.Grow(1);
        restored.Planted("a")!.Grown.ShouldBe(40);
    }

    /// <summary>The menu offers each crop ever held, if one is carried to plant, and closes once one is planted.</summary>
    [Test]
    public async Task OffersWhatIsCarried()
    {
        Workshop workshop = new(satchel, new Buffs()) { Book = await Books.Load() };
        GardenMenu menu = new(garden, workshop, satchel);
        menu.Offer("a");
        menu.Open();

        menu.Rows.Select(row => (row.Label, row.Enabled)).ShouldBe([("Plant redleaf", true), ("Close", true)]);
        satchel.Add("glowcap");
        satchel.Add("glowcap", -1);
        menu.Rows.Select(row => (row.Label, row.Enabled)).ShouldBe([("Plant redleaf", true), ("Plant glowcap", false), ("Close", true)]);
        menu.Accept().ShouldBeFalse();

        garden.Growing("a")!.Item.ShouldBe("redleaf");
    }
}
