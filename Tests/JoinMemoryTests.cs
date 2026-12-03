namespace Markwardt.PixelSidescroller.Tests;

/// <summary>The remembered address and ports.</summary>
internal sealed class JoinMemoryTests(Node testScene) : TestClass(testScene)
{
    private JoinFile file = null!;
    private JoinMemory memory = null!;

    /// <summary>Starts with no file.</summary>
    [Setup]
    public void Create()
    {
        file = new JoinFile { Path = Path.Combine(Path.GetTempPath(), $"network-{Guid.NewGuid():N}.json") };
        memory = new JoinMemory(file);
    }

    /// <summary>Removes the file.</summary>
    [Cleanup]
    public void Remove() => File.Delete(file.Path);

    /// <summary>What was used is read back, and before that this machine's own default port is offered.</summary>
    [Test]
    public async Task RemembersWhatWasUsed()
    {
        (await memory.Load()).ShouldBe(new JoinTarget { Address = "127.0.0.1", Port = 24565, Hosting = 24565 });

        JoinTarget used = new() { Address = "example.org", Port = 4000, Hosting = 4001 };
        await memory.Save(used);

        (await new JoinMemory(file).Load()).ShouldBe(used);
    }

    /// <summary>A file that cannot be read or written costs only the memory.</summary>
    [Test]
    public async Task ShrugsOffABrokenFile()
    {
        await File.WriteAllTextAsync(file.Path, "not json");
        (await memory.Load()).ShouldBe(new JoinTarget());

        JoinMemory nowhere = new(new JoinFile { Path = Path.Combine(file.Path, "under-a-file") });
        await nowhere.Save(new JoinTarget());
        (await nowhere.Load()).ShouldBe(new JoinTarget());
    }
}
