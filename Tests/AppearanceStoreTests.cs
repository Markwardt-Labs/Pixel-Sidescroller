namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks saving and loading the appearance, with a real file.</summary>
internal sealed class AppearanceStoreTests(Node testScene) : TestClass(testScene)
{
    private string path = string.Empty;

    /// <summary>Picks a fresh file.</summary>
    [Setup]
    public void ChooseFile() => path = Path.Combine(Path.GetTempPath(), $"appearance-{Guid.NewGuid()}.json");

    /// <summary>Removes the file.</summary>
    [Cleanup]
    public void Delete() => File.Delete(path);

    /// <summary>What was saved is what comes back.</summary>
    [Test]
    public async Task RemembersTheAppearance()
    {
        AppearanceStore store = new(new AppearanceFile { Path = path });
        Appearance chosen = new() { Outfit = Outfit.Armor, Hat = Hat.Helmet, Weapon = Weapon.Axe, Skin = SkinTone.Deep };

        await store.Save(chosen);

        (await store.Load()).ShouldBe(chosen);
        (await File.ReadAllTextAsync(path)).ShouldContain("Armor");
    }

    /// <summary>With no file, or an unreadable one, the starting appearance is used.</summary>
    [Test]
    public async Task FallsBackToTheStartingAppearance()
    {
        AppearanceStore store = new(new AppearanceFile { Path = path });
        (await store.Load()).ShouldBe(new Appearance());

        foreach (string damaged in new[] { "not json", "{\"Hat\": 99}", "{\"Hat\": \"Fedora\"}" })
        {
            await File.WriteAllTextAsync(path, damaged);

            (await store.Load()).ShouldBe(new Appearance(), damaged);
        }
    }
}
