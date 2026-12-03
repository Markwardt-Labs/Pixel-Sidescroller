namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the turn of day and night, the lights that show in it and the wisps that walk in it.</summary>
internal sealed class NightTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Night comes on and goes off gradually, at the same time for everyone with the same clock.</summary>
    [Test]
    public void FollowsTheClock()
    {
        float At(double seconds) => new Daylight(new Clock { Seconds = seconds }).Night;

        At(0).ShouldBe(0);
        At(359).ShouldBe(0);
        At(375).ShouldBe(0.5f, 0.001f);
        At(450).ShouldBe(1);
        At(585).ShouldBe(0.5f, 0.001f);
        At(600).ShouldBe(0);
        At(1050).ShouldBe(At(450));
    }

    /// <summary>A light stays out by day and shows as far as night has come on.</summary>
    [Test]
    public async Task LightsShineOnlyAfterDark()
    {
        Glow glow = new() { Radius = 20 };
        TestScene.AddChild(glow);
        await Frames(1);
        glow.Enabled.ShouldBeFalse();
        glow.Texture.GetWidth().ShouldBe(40);
        glow.Texture.GetImage().GetPixel(20, 20).A.ShouldBe(1);
        glow.Texture.GetImage().GetPixel(0, 0).A.ShouldBe(0);

        glow.Shine(0.5f);

        glow.Enabled.ShouldBeTrue();
        glow.Energy.ShouldBe(0.5f);
        glow.Shine(0);
        glow.Enabled.ShouldBeFalse();
        glow.Free();
    }

    /// <summary>The outdoor places that have a night have lights for it, and the wilds have wisps that carry their own.</summary>
    [Test]
    public void LightsTheOutdoorLevels()
    {
        foreach ((string name, int fewest) in new[] { ("Level", 11), ("Wilds", 9) })
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            level.Glows.Count.ShouldBeGreaterThanOrEqualTo(fewest, name);
            level.Enemies.Where(enemy => enemy.Kind == EnemyKind.Wisp).ShouldAllBe(wisp => wisp.Nocturnal && wisp.GetNodeOrNull<Glow>("Glow") != null);
            level.Free();
        }
    }

    /// <summary>A wisp keeps its distance, throws from there and never dives in.</summary>
    [Test]
    public void WispsThrowFromAfar()
    {
        EnemyBrain brain = new();
        brain.Begin(EnemyKind.Wisp, 200, 0, 0, 600, true);
        brain.Rouse(300);
        int shots = 0;
        bool struck = false;
        List<float> distances = [];

        for (int i = 0; i < 600; i++)
        {
            EnemyStep step = brain.Step(new EnemyView(300, 0, 5), 1.0 / 60);
            shots += step.Shoots ? 1 : 0;
            struck |= step.Strikes;
            brain.State.ShouldNotBe(EnemyState.Swoop);
            distances.Add(Math.Abs(300 - brain.X));
        }

        shots.ShouldBeGreaterThanOrEqualTo(3);
        struck.ShouldBeFalse();
        distances[^1].ShouldBeInRange(55, 125);
        brain.Height.ShouldBeGreaterThan(25);
    }

    /// <summary>Wisps come out as night falls and are gone with the day, though one that was felled stays felled.</summary>
    [Test]
    public async Task WispsWalkByNight()
    {
        Level level = GD.Load<PackedScene>("res://Scenes/Wilds.tscn").Instantiate<Level>();
        List<Enemy> wisps = [.. level.Enemies.Where(enemy => enemy.Kind == EnemyKind.Wisp)];
        foreach (Enemy enemy in level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        Player player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Move = new Mock<IInputAxis>().Object;
        player.Jump = new Mock<IInput>().Object;
        player.Attack = new Mock<IInput>().Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(new Vitals());
        Battlefield field = new() { Perception = new Perception() };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(new Vector2(80, 350));
        await Frames(5);
        wisps.Count.ShouldBe(4);
        wisps.ShouldAllBe(wisp => wisp.Sleeping && !wisp.Visible);

        field.Night = 1;
        await Frames(5);

        wisps.ShouldAllBe(wisp => !wisp.Sleeping && wisp.Visible);
        wisps[0].Take(new Hit(500, HitKind.Fire, wisps[0].Position.X - 20));
        wisps[0].Brain!.Alive.ShouldBeFalse();
        await Frames(2);
        wisps[0].GetNode<Glow>("Glow").Visible.ShouldBeFalse();

        field.Night = 0;
        await Frames(5);

        wisps[0].Sleeping.ShouldBeFalse();
        wisps.Skip(1).ShouldAllBe(wisp => wisp.Sleeping && !wisp.Visible);
        field.Free();
        player.Free();
        level.Free();
    }

    /// <summary>What blooms by night grows twice as fast in it, and nothing else does.</summary>
    [Test]
    public void HurriesTheMoonflower()
    {
        Satchel satchel = new();
        satchel.Add("moonflower");
        satchel.Add("redleaf");
        Garden garden = new(satchel);
        garden.Sow("a", "moonflower");
        garden.Sow("b", "redleaf");

        garden.Grow(60, true);

        garden.Progress("a").ShouldBe(120.0 / 240, 0.001);
        garden.Progress("b").ShouldBe(60.0 / 150, 0.001);
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
