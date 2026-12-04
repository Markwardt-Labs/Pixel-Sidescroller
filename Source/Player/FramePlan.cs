namespace Markwardt.PixelSidescroller;

/// <summary>What one frame of the player's sheet is put together from.</summary>
internal readonly record struct FramePlan
{
    /// <summary>Gets the pose of the body art that the frame shows, or its upper half.</summary>
    public required int Pose { get; init; }

    /// <summary>Gets the pose of the body art that gives the legs: the same as <see cref="Pose"/> for a whole figure.</summary>
    public required int Legs { get; init; }

    /// <summary>Gets the pose whose weapon art is in the hand, or null when the weapon is put away.</summary>
    public int? Held { get; init; }

    /// <summary>Gets whether the weapon in hand passes behind the body.</summary>
    public bool Behind { get; init; }

    /// <summary>Gets whether the hand lies over the weapon put away, as it takes hold of it.</summary>
    public bool Gripping { get; init; }

    /// <summary>
    /// Gets whether the blade is only just out of its scabbard, and so lies on whichever side of the figure the
    /// scabbard hangs.
    /// </summary>
    public bool Pulling { get; init; }

    /// <summary>
    /// Gets whether the weapon hand is the near one, as the right hand is facing right, which takes the body art made
    /// for that.
    /// </summary>
    public bool NearHanded { get; init; }

    /// <summary>
    /// Gets whether the other hand is engaged, with a shield on that arm or a hold on a two-handed weapon, which takes
    /// the body art posed for that. Otherwise a shield rides on the back.
    /// </summary>
    public bool Braced { get; init; }
}
