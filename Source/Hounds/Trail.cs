namespace Markwardt.PixelSidescroller;

/// <summary>
/// The way someone has come, for a follower to come the same way: it climbs what they climbed and jumps where they
/// jumped, so it needs no sense of the ground at all.
/// </summary>
internal interface ITrail
{
    /// <summary>Gets where the follower is.</summary>
    Vector2 At { get; }

    /// <summary>Starts again with the follower at a spot and nothing walked.</summary>
    /// <param name="at">Where both are.</param>
    void Reset(Vector2 at);

    /// <summary>Takes up following from wherever the follower has wandered to.</summary>
    /// <param name="from">Where the follower is.</param>
    /// <param name="leader">Where the one followed is.</param>
    void Rejoin(Vector2 from, Vector2 leader);

    /// <summary>
    /// Advances one step. The follower keeps a little way behind, hurries when left far behind and never comes to
    /// rest in the air. A leader who is suddenly somewhere else is rejoined at once.
    /// </summary>
    /// <param name="leader">Where the one followed is.</param>
    /// <param name="grounded">Whether they stand on something.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    void Follow(Vector2 leader, bool grounded, double delta);
}

/// <inheritdoc cref="ITrail" />
[Transient]
internal sealed class Trail : ITrail
{
    private readonly float gap = 30;
    private readonly float speed = 150;
    private readonly float urgency = 3;
    private readonly float leap = 80;
    private readonly float lost = 480;
    private readonly List<(Vector2 Point, bool Grounded)> steps = [];
    private Vector2 last;
    private bool standing = true;

    /// <inheritdoc />
    public Vector2 At { get; private set; }

    /// <inheritdoc />
    public void Reset(Vector2 at)
    {
        steps.Clear();
        At = at;
        last = at;
        standing = true;
    }

    /// <inheritdoc />
    public void Rejoin(Vector2 from, Vector2 leader)
    {
        Reset(from);
        steps.Add((leader, true));
        last = leader;
    }

    /// <inheritdoc />
    public void Follow(Vector2 leader, bool grounded, double delta)
    {
        if (leader.DistanceTo(last) > leap)
        {
            Reset(leader);
            return;
        }

        // Landing on the spot last noted tells that the spot can be stood on.
        if (leader.DistanceTo(last) >= 1)
        {
            steps.Add((leader, grounded));
            last = leader;
        }
        else if (grounded && steps.Count > 0)
        {
            steps[^1] = (steps[^1].Point, true);
        }

        float length = Length();
        if (length > lost)
        {
            Reset(leader);
            return;
        }

        float excess = length - gap;
        float stride = excess > 0 ? Math.Min(Math.Max(speed, excess * urgency) * (float)delta, excess) : 0;
        if (!standing)
        {
            // In mid jump there is no stopping.
            stride = Math.Max(stride, speed * (float)delta);
        }

        while (stride > 0 && steps.Count > 0)
        {
            (Vector2 point, bool solid) = steps[0];
            float apart = At.DistanceTo(point);
            if (apart <= stride)
            {
                At = point;
                standing = solid;
                stride -= apart;
                steps.RemoveAt(0);
            }
            else
            {
                At = At.MoveToward(point, stride);
                standing &= solid;
                stride = 0;
            }
        }
    }

    private float Length()
    {
        float length = 0;
        Vector2 from = At;
        foreach ((Vector2 point, bool _) in steps)
        {
            length += from.DistanceTo(point);
            from = point;
        }

        return length;
    }
}
