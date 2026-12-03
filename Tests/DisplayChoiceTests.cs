namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Remembering fullscreen or window between runs.</summary>
internal sealed class DisplayChoiceTests(Node testScene) : TestClass(testScene)
{
    private readonly List<bool> shown = [];
    private bool fullscreen;
    private DisplayFile file = null!;
    private DisplayChoice choice = null!;

    /// <summary>Gives each test a fullscreen window and no saved choice.</summary>
    [Setup]
    public void Prepare()
    {
        shown.Clear();
        fullscreen = true;
        file = new DisplayFile { Path = Path.Combine(Path.GetTempPath(), $"display-{Guid.NewGuid():N}.txt") };
        Mock<IGameWindow> window = new Mock<IGameWindow>();
        window.Setup(view => view.Fullscreen).Returns(() => fullscreen);
        window.ArrangeSetter(view => view.Fullscreen = The<bool>.IsAnyValue).Callback<bool>(value =>
        {
            fullscreen = value;
            shown.Add(value);
        });
        choice = new DisplayChoice(file, window.Object);
    }

    /// <summary>Removes the saved choice.</summary>
    [Cleanup]
    public void Remove() => File.Delete(file.Path);

    /// <summary>What was remembered is shown again, and a window already so is left alone.</summary>
    [Test]
    public async Task ShowsWhatWasRemembered()
    {
        fullscreen = false;
        await choice.Remember();

        fullscreen = true;
        await choice.Restore();
        await choice.Restore();

        shown.ShouldBe([false]);
    }

    /// <summary>With nothing saved, or nonsense, the window is left as it is.</summary>
    [Test]
    public async Task LeavesTheWindowWithoutAChoice()
    {
        await choice.Restore();
        await File.WriteAllTextAsync(file.Path, "sideways");
        await choice.Restore();

        shown.ShouldBeEmpty();
    }
}
