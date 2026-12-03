namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks that villagers animate and follow their patrol.</summary>
internal sealed class NpcTests(Node testScene) : TestClass(testScene)
{
    /// <summary>A patrolling character moves and faces the way the patrol says.</summary>
    [Test]
    public void FollowsItsPatrol()
    {
        Mock<IPatrol> patrol = new Mock<IPatrol>();
        patrol.Setup(p => p.Advance(10, 26, 0.25)).Returns(new PatrolStep(4, false, true));
        Npc npc = new() { PatrolDistance = 10, Patrol = patrol.Object, FramesPerSecond = 8, Position = new Vector2(100, 50) };
        Sprite2D sprite = new() { Name = "Sprite", Hframes = 6 };
        npc.AddChild(sprite);
        TestScene.AddChild(npc);

        npc._PhysicsProcess(0.25);

        npc.Position.ShouldBe(new Vector2(104, 50));
        sprite.FlipH.ShouldBeTrue();
        sprite.Frame.ShouldBe(2);
        npc.Free();
    }
}
