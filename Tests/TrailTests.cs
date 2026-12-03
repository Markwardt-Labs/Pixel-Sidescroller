namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks how a follower comes the way its leader came.</summary>
internal sealed class TrailTests(Node testScene) : TestClass(testScene)
{
    /// <summary>It stops a little way behind its leader.</summary>
    [Test]
    public void KeepsALittleWayBehind()
    {
        Trail trail = new();
        trail.Reset(new Vector2(0, 100));

        Vector2 leader = Lead(trail, new Vector2(0, 100), new Vector2(200, 100));
        Wait(trail, leader, 1);

        trail.At.X.ShouldBe(170, 2);
        trail.At.Y.ShouldBe(100);
    }

    /// <summary>It goes up where its leader went up, and never comes to rest in the air.</summary>
    [Test]
    public void DoesNotRestInMidJump()
    {
        Trail trail = new();
        trail.Reset(new Vector2(0, 100));

        // A hop straight on, landing just beyond where a follower would otherwise stop.
        Vector2 leader = Lead(trail, new Vector2(0, 100), new Vector2(40, 100));
        leader = Lead(trail, leader, new Vector2(52, 60), false);
        leader = Lead(trail, leader, new Vector2(64, 100), false);
        trail.Follow(leader, true, 1.0 / 60);
        Wait(trail, leader, 1);

        trail.At.Y.ShouldBe(100);
        trail.At.X.ShouldBeGreaterThanOrEqualTo(40);
    }

    /// <summary>A leader suddenly elsewhere is joined at once.</summary>
    [Test]
    public void JoinsALeaderWhoLeaps()
    {
        Trail trail = new();
        trail.Reset(new Vector2(0, 100));

        trail.Follow(new Vector2(900, 200), true, 1.0 / 60);

        trail.At.ShouldBe(new Vector2(900, 200));
    }

    /// <summary>Having wandered off, it walks back rather than jumping there.</summary>
    [Test]
    public void WalksBackFromWhereItWandered()
    {
        Trail trail = new();
        trail.Rejoin(new Vector2(0, 100), new Vector2(150, 100));

        trail.Follow(new Vector2(150, 100), true, 0.1);

        trail.At.X.ShouldBeInRange(1, 60);
    }

    // Walks the leader from one spot to another in small steps, the follower keeping up as it may.
    private Vector2 Lead(ITrail trail, Vector2 from, Vector2 to, bool grounded = true)
    {
        Vector2 leader = from;
        while (leader != to)
        {
            leader = leader.MoveToward(to, 2);
            trail.Follow(leader, grounded, 1.0 / 60);
        }

        return leader;
    }

    private void Wait(ITrail trail, Vector2 leader, double seconds)
    {
        for (int i = 0; i < seconds * 60; i++)
        {
            trail.Follow(leader, true, 1.0 / 60);
        }
    }
}
