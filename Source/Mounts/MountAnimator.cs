namespace Markwardt.PixelSidescroller;

/// <summary>Picks the frame of a mount's sheet to show.</summary>
internal interface IMountAnimator
{
    /// <summary>Advances the animation.</summary>
    /// <param name="speed">How fast it is moving across the ground.</param>
    /// <param name="onFloor">Whether it is on the ground.</param>
    /// <param name="attackProgress">How far through its attack it is, or null when not attacking.</param>
    /// <param name="delta">Seconds since the previous update.</param>
    /// <returns>The frame index in a sheet of <see cref="MountSheet.Columns"/> columns.</returns>
    int Update(float speed, bool onFloor, float? attackProgress, double delta);
}

/// <inheritdoc cref="IMountAnimator" />
[Transient]
internal sealed class MountAnimator : IMountAnimator
{
    private readonly float gallopSpeed = 220;
    private double clock;

    /// <inheritdoc />
    public int Update(float speed, bool onFloor, float? attackProgress, double delta)
    {
        clock += delta;
        if (attackProgress is float progress)
        {
            return Frame(3, Math.Clamp((int)(progress * 6), 0, 5));
        }

        if (!onFloor)
        {
            return Frame(2, 2);
        }

        if (speed < 10)
        {
            return Frame(0, (int)(clock * 5) % 6);
        }

        return speed >= gallopSpeed ? Frame(2, (int)(clock * 13) % 6) : Frame(1, (int)(clock * 9) % 6);
    }

    private int Frame(int row, int column) => (row * MountSheet.Columns) + column;
}
