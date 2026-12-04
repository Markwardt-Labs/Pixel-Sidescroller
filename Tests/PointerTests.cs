namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks when the mouse is something to aim with.</summary>
internal sealed class PointerTests(Node testScene) : TestClass(testScene)
{
    /// <summary>The mouse is pointed with until a gamepad is picked up, and again once it is touched.</summary>
    [Test]
    public void GivesWayToAGamepad()
    {
        Node2D world = new();
        TestScene.AddChild(world);
        Pointer pointer = new();
        pointer.Locate(world).ShouldBe(world.GetGlobalMousePosition());

        // A stick at rest wanders, and keys say nothing of how aiming is done.
        pointer.Notice(new InputEventJoypadMotion { AxisValue = 0.2f });
        pointer.Notice(new InputEventKey());
        pointer.Locate(world).ShouldNotBeNull();

        pointer.Notice(new InputEventJoypadMotion { AxisValue = -0.8f });
        pointer.Notice(new InputEventKey());
        pointer.Locate(world).ShouldBeNull();

        pointer.Notice(new InputEventMouseMotion());
        pointer.Locate(world).ShouldNotBeNull();
        pointer.Notice(new InputEventJoypadButton());
        pointer.Locate(world).ShouldBeNull();
        pointer.Notice(new InputEventMouseButton());
        pointer.Locate(world).ShouldNotBeNull();
        world.Free();
    }
}
