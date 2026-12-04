namespace Markwardt.PixelSidescroller;

/// <summary>The mouse as something to aim with, for as long as it is the mouse that is being played with.</summary>
internal interface IPointer
{
    /// <summary>Takes note of what was last played with.</summary>
    /// <param name="event">Anything the player did.</param>
    void Notice(InputEvent @event);

    /// <summary>Finds the point of the world the mouse is over.</summary>
    /// <param name="world">Something standing in that world.</param>
    /// <returns>The point, or null while a gamepad is in use.</returns>
    Vector2? Locate(CanvasItem world);
}

/// <inheritdoc cref="IPointer" />
[Transient]
internal sealed class Pointer : IPointer
{
    // A stick at rest wanders, which must not take the aim away from the mouse.
    private readonly float push = 0.5f;
    private bool pad;

    /// <inheritdoc />
    public void Notice(InputEvent @event)
        => pad = @event switch
        {
            InputEventMouse => false,
            InputEventJoypadButton => true,
            InputEventJoypadMotion motion when Math.Abs(motion.AxisValue) > push => true,
            _ => pad,
        };

    /// <inheritdoc />
    public Vector2? Locate(CanvasItem world) => pad ? null : world.GetGlobalMousePosition();
}
