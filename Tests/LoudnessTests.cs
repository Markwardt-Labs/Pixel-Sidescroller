namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks stepping, saving and loading the volume, with a real file.</summary>
internal sealed class LoudnessTests(Node testScene) : TestClass(testScene)
{
    private string path = string.Empty;

    /// <summary>Picks a fresh file.</summary>
    [Setup]
    public void ChooseFile() => path = Path.Combine(Path.GetTempPath(), $"volume-{Guid.NewGuid()}.txt");

    /// <summary>Removes the file.</summary>
    [Cleanup]
    public void Delete() => File.Delete(path);

    /// <summary>The volume steps down to silence, comes round to full and is remembered.</summary>
    [Test]
    public async Task StepsAndRemembers()
    {
        Loudness loudness = Make();
        await loudness.Load();
        loudness.Level.ShouldBe(0.7f);
        List<float> heard = [];

        for (int i = 0; i < 4; i++)
        {
            await loudness.Next();
            heard.Add(loudness.Level);
        }

        heard.ShouldBe([0.4f, 0, 1, 0.7f]);
        await loudness.Next();
        Loudness again = Make();
        await again.Load();
        again.Level.ShouldBe(0.4f);
    }

    /// <summary>A file that makes no sense is passed over, and one out of range is brought into it.</summary>
    [Test]
    public async Task ToleratesADamagedFile()
    {
        foreach ((string text, float expected) in new[] { ("loud", 0.7f), ("NaN", 0.7f), ("7", 1f), ("-1", 0f) })
        {
            await File.WriteAllTextAsync(path, text);
            Loudness loudness = Make();

            await loudness.Load();

            loudness.Level.ShouldBe(expected, text);
        }
    }

    private Loudness Make() => new(new LoudnessFile { Path = path });
}
