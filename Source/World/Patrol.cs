namespace Markwardt.PixelSidescroller;

/// <summary>Walks back and forth between a starting point and a point to its right, resting at each end.</summary>
internal interface IPatrol
{
    /// <summary>Advances the walk.</summary>
    /// <param name="distance">How far to the right of the start to walk, in pixels.</param>
    /// <param name="speed">Walking speed in pixels per second.</param>
    /// <param name="delta">Seconds since the previous update.</param>
    /// <returns>Where the walker now is.</returns>
    PatrolStep Advance(float distance, float speed, double delta);
}

/// <inheritdoc cref="IPatrol" />
[Transient]
internal sealed class Patrol : IPatrol
{
    private float offset;
    private double resting;
    private bool facingRight = true;

    /// <inheritdoc />
    public PatrolStep Advance(float distance, float speed, double delta)
    {
        if (resting > 0)
        {
            resting -= delta;
            return new PatrolStep(offset, facingRight, false);
        }

        offset = Mathf.MoveToward(offset, facingRight ? distance : 0, speed * (float)delta);
        if (offset == (facingRight ? distance : 0))
        {
            facingRight = !facingRight;
            resting = 1.5;
            return new PatrolStep(offset, facingRight, false);
        }

        return new PatrolStep(offset, facingRight, true);
    }
}
