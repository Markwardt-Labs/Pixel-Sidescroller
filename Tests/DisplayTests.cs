namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks how the game fills the screen.</summary>
internal sealed class DisplayTests(Node testScene) : TestClass(testScene)
{
    /// <summary>
    /// The game opens fullscreen, where 1920x1080 is a whole multiple of its 640x360 layout. The interface draws at
    /// the screen's resolution, while snapping keeps the world on the 640x360 grid.
    /// </summary>
    [Test]
    public void FillsA1080pScreenByWholePixels()
    {
        int width = Godot.ProjectSettings.GetSetting("display/window/size/viewport_width").AsInt32();
        int height = Godot.ProjectSettings.GetSetting("display/window/size/viewport_height").AsInt32();

        Godot.ProjectSettings.GetSetting("display/window/size/mode").AsInt32().ShouldBe((int)DisplayServer.WindowMode.Fullscreen);
        Godot.ProjectSettings.GetSetting("display/window/stretch/mode").AsString().ShouldBe("canvas_items");
        Godot.ProjectSettings.GetSetting("rendering/2d/snap/snap_2d_transforms_to_pixel").AsBool().ShouldBeTrue();
        (width * 3, height * 3).ShouldBe((1920, 1080));
    }

    /// <summary>A window of any size is filled as far as the game's shape allows, not only at whole multiples.</summary>
    [Test]
    public void GrowsToFitTheWindowWithoutDistortion()
    {
        Window window = TestScene.GetTree().Root;

        window.ContentScaleStretch.ShouldBe(Window.ContentScaleStretchEnum.Fractional);
        window.ContentScaleAspect.ShouldBe(Window.ContentScaleAspectEnum.Keep);
    }

    /// <summary>Each press switches between fullscreen and a window.</summary>
    [Test]
    public void SwitchesOnEachPress()
    {
        bool pressed = false;
        bool fullscreen = true;
        Mock<IInput> input = new Mock<IInput>();
        input.Setup(toggle => toggle.IsJustPressed()).Returns(() => pressed);
        Mock<IGameWindow> window = new Mock<IGameWindow>();
        window.Setup(view => view.Fullscreen).Returns(() => fullscreen);
        window.ArrangeSetter(view => view.Fullscreen = The<bool>.IsAnyValue).Callback<bool>(value => fullscreen = value);
        FullscreenToggle toggle = new() { Toggle = input.Object, View = window.Object };

        toggle._Process(0);
        fullscreen.ShouldBeTrue();

        pressed = true;
        toggle._Process(0);
        fullscreen.ShouldBeFalse();

        toggle._Process(0);
        fullscreen.ShouldBeTrue();
        toggle.Free();
    }
}
