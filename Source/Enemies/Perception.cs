namespace Markwardt.PixelSidescroller;

/// <summary>Decides how quickly an enemy notices the player.</summary>
internal interface IPerception
{
    /// <summary>Gets the rate of noticing.</summary>
    /// <param name="offset">The player's position relative to the enemy's.</param>
    /// <param name="facingRight">Which way the enemy faces.</param>
    /// <param name="sight">How far the enemy sees ahead.</param>
    /// <param name="stance">How conspicuous the player is.</param>
    /// <param name="hidden">Whether the player is concealed.</param>
    /// <param name="alert">Whether the enemy is already hunting.</param>
    /// <returns>Awareness gained per second, where 1 in total means spotted; 0 when the player goes unnoticed.</returns>
    float Notice(Vector2 offset, bool facingRight, float sight, Stance stance, bool hidden, bool alert);
}

/// <inheritdoc cref="IPerception" />
internal sealed class Perception : IPerception
{
    private readonly float height = 90;

    /// <inheritdoc />
    public float Notice(Vector2 offset, bool facingRight, float sight, Stance stance, bool hidden, bool alert)
    {
        float distance = Math.Abs(offset.X);
        if (hidden || Math.Abs(offset.Y) > height)
        {
            return 0;
        }

        // A hunter keeps track of someone it has already found, whichever way it happens to face.
        if (alert)
        {
            return distance <= sight * 1.3f ? 2 : 0;
        }

        bool ahead = distance < 6 || offset.X > 0 == facingRight;
        if (!ahead)
        {
            return stance switch
            {
                Stance.Sprinting when distance < 120 => 1.6f,
                Stance.Walking when distance < 44 => 1.4f,
                _ => 0,
            };
        }

        float range = sight * stance switch { Stance.Crouching => 0.4f, Stance.Sprinting => 1.25f, _ => 1 };
        if (distance > range)
        {
            return 0;
        }

        float rate = 0.7f + (2.3f * (1 - (distance / range)));
        return stance == Stance.Crouching ? rate * 0.6f : rate;
    }
}
