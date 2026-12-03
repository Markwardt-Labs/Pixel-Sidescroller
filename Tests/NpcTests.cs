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

    /// <summary>Someone talking stops walking and turns to the player, then carries on.</summary>
    [Test]
    public void StopsToAttendAndThenCarriesOn()
    {
        Mock<IPatrol> patrol = new Mock<IPatrol>();
        patrol.Setup(p => p.Advance(10, 26, 0.25)).Returns(new PatrolStep(4, true, true));
        Npc npc = new() { PatrolDistance = 10, Patrol = patrol.Object, FramesPerSecond = 8, Position = new Vector2(100, 50), Character = "someone" };
        Sprite2D sprite = new() { Name = "Sprite", Hframes = 6 };
        npc.AddChild(sprite);
        TestScene.AddChild(npc);
        npc._PhysicsProcess(0.25);

        npc.Attend(60);
        npc._PhysicsProcess(0.25);

        npc.Position.ShouldBe(new Vector2(104, 50));
        sprite.FlipH.ShouldBeTrue();
        sprite.Frame.ShouldBe(0);
        npc.Dismiss();
        sprite.FlipH.ShouldBeFalse();
        npc._PhysicsProcess(0.25);
        sprite.Frame.ShouldBe(2);
        npc.Free();
    }

    /// <summary>Only a named character within arm's reach can be talked to.</summary>
    [Test]
    public void IsReachedOnlyUpCloseAndWhenNamed()
    {
        Npc npc = new() { Position = new Vector2(100, 50) };
        npc.Reaches(new Vector2(100, 50)).ShouldBeFalse();

        npc.Character = "someone";

        npc.Reaches(new Vector2(130, 60)).ShouldBeTrue();
        npc.Reaches(new Vector2(131, 50)).ShouldBeFalse();
        npc.Reaches(new Vector2(100, 80)).ShouldBeFalse();
        npc.Free();
    }

    /// <summary>A mark over the head shows what quest a character has, and goes when there is none.</summary>
    [Test]
    public void ShowsAQuestMark()
    {
        Level level = GD.Load<PackedScene>("res://Scenes/Level.tscn").Instantiate<Level>();
        TestScene.AddChild(level);
        Npc smith = level.GetNode<Npc>("Npcs/Blacksmith");
        smith.Marker.ShouldBe(QuestState.Locked);
        smith.GetNodeOrNull("Badge").ShouldBeNull();

        smith.Marker = QuestState.Offered;

        QuestBadge badge = smith.GetNode<QuestBadge>("Badge");
        badge.Visible.ShouldBeTrue();
        badge.Sign.ShouldBe("!");
        badge.Position.Y.ShouldBeLessThan(-20);
        smith.Marker = QuestState.Ready;
        badge.Sign.ShouldBe("?");
        smith.Marker.ShouldBe(QuestState.Ready);
        smith.Sought = true;
        badge.Sign.ShouldBe("!");
        smith.Sought = false;
        smith.Marker = QuestState.Locked;
        badge.Visible.ShouldBeFalse();
        level.Free();
    }

    /// <summary>The player is drawn in front of every quest mark, so that jumping past one does not hide behind it.</summary>
    [Test]
    public void KeepsQuestMarksUnderThePlayer()
    {
        // Read from the scene's own data: a whole game built but never readied leaks what it holds.
        SceneState game = GD.Load<PackedScene>("res://Scenes/Game.tscn").GetState();
        int player = Enumerable.Range(0, game.GetNodeCount()).First(node => game.GetNodeName(node).ToString() == "Player");
        int depth = Enumerable.Range(0, game.GetNodePropertyCount(player)).First(property => game.GetNodePropertyName(player, property).ToString() == "z_index");
        Level level = GD.Load<PackedScene>("res://Scenes/Level.tscn").Instantiate<Level>();
        TestScene.AddChild(level);
        Npc smith = level.GetNode<Npc>("Npcs/Blacksmith");

        smith.Marker = QuestState.Offered;

        CanvasItem badge = smith.GetNode<CanvasItem>("Badge");
        (badge.ZIndex + smith.ZIndex + smith.GetParent<Node2D>().ZIndex).ShouldBeLessThan(game.GetNodePropertyValue(player, depth).AsInt32());
        level.Free();
    }

    /// <summary>An enemy a quest is after wears an exclamation mark, under the player, until it falls.</summary>
    [Test]
    public void MarksAnEnemyAQuestIsAfter()
    {
        Level level = GD.Load<PackedScene>("res://Scenes/Wilds.tscn").Instantiate<Level>();
        TestScene.AddChild(level);
        Enemy skeleton = level.Enemies.First(enemy => enemy.Kind == EnemyKind.Skeleton);
        skeleton.Brain = new EnemyBrain();
        skeleton.Revive(level);
        skeleton.Sought = false;
        skeleton.GetNodeOrNull("Badge").ShouldBeNull();

        skeleton.Sought = true;

        QuestBadge badge = skeleton.GetNode<QuestBadge>("Badge");
        (badge.Visible, badge.Sign).ShouldBe((true, "!"));
        badge.Position.Y.ShouldBeLessThan(-skeleton.Body.Size.Y);
        (badge.ZIndex + skeleton.GetParent<Node2D>().ZIndex).ShouldBeLessThan(2);
        skeleton.Take(new Hit(1000, HitKind.Heavy, skeleton.Position.X - 20));
        skeleton.Sought = true;
        badge.Visible.ShouldBeFalse();
        level.Free();
    }

    /// <summary>A hovering character keeps flapping while its patrol rests.</summary>
    [Test]
    public void CanKeepAnimatingWhileResting()
    {
        Mock<IPatrol> patrol = new Mock<IPatrol>();
        patrol.Setup(p => p.Advance(10, 26, 0.25)).Returns(new PatrolStep(10, true, false));
        Npc npc = new() { PatrolDistance = 10, Patrol = patrol.Object, FramesPerSecond = 8, AnimatesWhileResting = true };
        Sprite2D sprite = new() { Name = "Sprite", Hframes = 6 };
        npc.AddChild(sprite);
        TestScene.AddChild(npc);

        npc._PhysicsProcess(0.25);

        sprite.Frame.ShouldBe(2);
        npc.Free();
    }
}
