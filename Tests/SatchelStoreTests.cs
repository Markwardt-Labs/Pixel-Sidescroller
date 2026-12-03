namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks saving and loading the satchel, with a real file.</summary>
internal sealed class SatchelStoreTests(Node testScene) : TestClass(testScene)
{
    private string path = string.Empty;

    /// <summary>Picks a fresh file.</summary>
    [Setup]
    public void ChooseFile() => path = Path.Combine(Path.GetTempPath(), $"satchel-{Guid.NewGuid()}.json");

    /// <summary>Removes the file.</summary>
    [Cleanup]
    public void Delete() => File.Delete(path);

    /// <summary>What was saved comes back.</summary>
    [Test]
    public async Task RemembersTheSatchel()
    {
        SatchelStore store = new(new SatchelFile { Path = path });
        Satchel satchel = new();
        satchel.Add("tusk", 2);
        satchel.Raise("blade");
        satchel.Discover("veil");
        satchel.Selected = "veil";
        satchel.Track("bones", 2);
        satchel.Track("pot", 0);
        satchel.Complete("pot");

        await store.Save(satchel.Snapshot());
        SatchelState loaded = await store.Load();

        loaded.Items["tusk"].ShouldBe(2);
        loaded.Upgrades["blade"].ShouldBe(1);
        loaded.Discovered.ShouldBe(["veil"]);
        loaded.Selected.ShouldBe("veil");
        loaded.Quests.ShouldBe(new Dictionary<string, int> { ["bones"] = 2 });
        loaded.Completed.ShouldBe(["pot"]);
    }

    /// <summary>With no file, or an unreadable one, a new satchel is given.</summary>
    [Test]
    public async Task FallsBackToANewSatchel()
    {
        SatchelStore store = new(new SatchelFile { Path = path });
        (await store.Load()).Items.ShouldContainKeyAndValue("healing", 2);
        await File.WriteAllTextAsync(path, "{ nonsense");

        (await store.Load()).Items.ShouldContainKeyAndValue("healing", 2);
    }
}
