namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Saving campaigns to disk, and taking up the saved game of earlier versions.</summary>
internal sealed class CampaignStoreTests(Node testScene) : TestClass(testScene)
{
    private string root = null!;
    private CampaignFolder folder = null!;
    private CampaignStore store = null!;

    /// <summary>Gives each test an empty place to save in.</summary>
    [Setup]
    public void Prepare()
    {
        root = Path.Combine(Path.GetTempPath(), $"campaigns-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        folder = new CampaignFolder
        {
            Path = Path.Combine(root, "saves"),
            Visits = Path.Combine(root, "joined"),
            EarlierSatchel = Path.Combine(root, "satchel.json"),
            EarlierAppearance = Path.Combine(root, "appearance.json"),
        };
        store = new CampaignStore(folder);
    }

    /// <summary>Removes what was saved.</summary>
    [Cleanup]
    public void Remove() => Directory.Delete(root, true);

    /// <summary>There is nothing to continue before anything is saved, and listing makes nothing.</summary>
    [Test]
    public async Task StartsWithNothing()
    {
        (await store.List()).ShouldBeEmpty();
        Directory.Exists(folder.Path).ShouldBeFalse();
    }

    /// <summary>Each campaign begun is its own.</summary>
    [Test]
    public void BeginsDistinctCampaigns() => store.Begin().Id.ShouldNotBe(store.Begin().Id);

    /// <summary>Everything saved is read back, the latest save first.</summary>
    [Test]
    public async Task KeepsCampaignsNewestFirst()
    {
        Campaign older = store.Begin() with { Saved = DateTimeOffset.Now.AddDays(-1) };
        Campaign newer = store.Begin() with
        {
            Saved = DateTimeOffset.Now,
            Location = Location.Cave,
            Position = new SavedPoint { X = 12, Y = 34 },
            Style = PlayStyle.Rogue,
            Health = 55,
            Mount = MountKind.Wolf,
            MountLocation = Location.Village,
            Met = ["smith"],
            Appearance = new Appearance { Hat = Hat.Crown },
            Satchel = new SatchelState { Coins = 7, Completed = ["herbs"] },
        };

        await store.Save(older);
        await store.Save(newer);
        IReadOnlyList<Campaign> read = await new CampaignStore(folder).List();

        read.Select(campaign => campaign.Id).ShouldBe([newer.Id, older.Id]);
        Campaign latest = read[0];
        (latest.Location, latest.Position, latest.Style, latest.Health).ShouldBe((Location.Cave, newer.Position, PlayStyle.Rogue, 55));
        (latest.Mount, latest.MountLocation, latest.Appearance).ShouldBe((MountKind.Wolf, Location.Village, newer.Appearance));
        latest.Met.ShouldBe(["smith"]);
        (latest.Satchel.Coins, latest.Satchel.Completed[0]).ShouldBe((7, "herbs"));
    }

    /// <summary>Saving again replaces the earlier save and leaves nothing half written behind.</summary>
    [Test]
    public async Task SavesOverTheSameCampaign()
    {
        Campaign campaign = store.Begin();

        await Task.WhenAll(store.Save(campaign with { Health = 10 }), store.Save(campaign with { Health = 20 }));

        (await store.List()).ShouldHaveSingleItem().Health.ShouldBe(20);
        Directory.GetFiles(folder.Path).ShouldHaveSingleItem().ShouldEndWith($"{campaign.Id}.json");
    }

    /// <summary>A deleted campaign is gone, and the others stay.</summary>
    [Test]
    public async Task Deletes()
    {
        Campaign kept = store.Begin();
        Campaign dropped = store.Begin();
        await store.Save(kept);
        await store.Save(dropped);

        await store.Delete(dropped.Id);

        (await store.List()).ShouldHaveSingleItem().Id.ShouldBe(kept.Id);
    }

    /// <summary>A damaged save is passed over, and one is known by its file's name.</summary>
    [Test]
    public async Task PassesOverDamagedSaves()
    {
        Campaign campaign = store.Begin();
        await store.Save(campaign);
        File.Move(Path.Combine(folder.Path, $"{campaign.Id}.json"), Path.Combine(folder.Path, "renamed.json"));
        await File.WriteAllTextAsync(Path.Combine(folder.Path, "damaged.json"), "{ not json");

        (await store.List()).ShouldHaveSingleItem().Id.ShouldBe("renamed");
    }

    /// <summary>Failures to write or remove are only warned about.</summary>
    [Test]
    public async Task SurvivesAnUnusableFolder()
    {
        await File.WriteAllTextAsync(folder.Path, "in the way");

        await store.Save(store.Begin());
        await store.Delete("anything");

        (await store.List()).ShouldBeEmpty();
    }

    /// <summary>The satchel and look of earlier versions become a campaign, once.</summary>
    [Test]
    public async Task TakesUpTheEarlierSavedGame()
    {
        await File.WriteAllTextAsync(folder.EarlierSatchel, """{ "Coins": 42, "Looted": ["village"] }""");
        await File.WriteAllTextAsync(folder.EarlierAppearance, """{ "Hat": "Wizard" }""");

        Campaign imported = (await store.List()).ShouldHaveSingleItem();

        (imported.Satchel.Coins, imported.Appearance.Hat, imported.Location).ShouldBe((42, Hat.Wizard, Location.Village));
        await store.Delete(imported.Id);
        (await store.List()).ShouldBeEmpty();
    }

    /// <summary>The earlier game is taken up even when something is saved before anything is listed.</summary>
    [Test]
    public async Task TakesUpTheEarlierGameBeforeSaving()
    {
        await File.WriteAllTextAsync(folder.EarlierSatchel, """{ "Coins": 5 }""");

        await store.Save(store.Begin() with { Saved = DateTimeOffset.Now.AddDays(1) });

        (await store.List()).Count.ShouldBe(2);
    }

    /// <summary>A character played in another's world is kept apart from the campaigns, and found again.</summary>
    [Test]
    public async Task KeepsCharactersOfOtherWorldsApart()
    {
        Campaign fresh = await store.Visit("their-world");
        (fresh.Id, fresh.World, fresh.Satchel.Coins).ShouldBe(("their-world", "their-world", 0));

        await store.Save(fresh with { Satchel = new SatchelState { Coins = 9 } });

        (await store.List()).ShouldBeEmpty();
        (await store.Visit("their-world")).Satchel.Coins.ShouldBe(9);
        File.Exists(Path.Combine(folder.Visits, "their-world.json")).ShouldBeTrue();
    }

    /// <summary>An id from elsewhere never names a file outside the folder.</summary>
    [Test]
    public async Task RefusesAWorldThatIsNotAnId()
    {
        foreach (string world in new[] { "", "../escape", "a/b", new string('a', 65) })
        {
            await Should.ThrowAsync<ArgumentException>(() => store.Visit(world));
        }

        await store.Save(store.Begin() with { World = "../escape" });
        File.Exists(Path.Combine(root, "escape.json")).ShouldBeFalse();
    }
}
