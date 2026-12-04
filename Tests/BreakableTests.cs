namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the pots that break, the rock that falls and the mushrooms that throw.</summary>
internal sealed class BreakableTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> down = [];
    private readonly List<(Urn Urn, int Owner)> smashed = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Vitals vitals = null!;
    private float walking;

    /// <summary>Loads the cave without its enemies.</summary>
    [Setup]
    public async Task Load()
    {
        down.Clear();
        smashed.Clear();
        walking = 0;
        level = GD.Load<PackedScene>("res://Scenes/Cave.tscn").Instantiate<Level>();
        foreach (Enemy enemy in level.Enemies.ToList())
        {
            if (enemy.Name == "Slime")
            {
                enemy.Brain = new EnemyBrain();
                continue;
            }

            enemy.Free();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        Mock<IInputAxis> move = new Mock<IInputAxis>();
        move.Setup(axis => axis.Value).Returns(() => walking);
        player.Move = move.Object;
        player.Jump = new Mock<IInput>().Object;
        player.Attack = Held("attack");
        player.Secondary = Held("secondary");
        player.Crouch = Held("crouch");
        vitals = new Vitals();
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(vitals);
        field = new Battlefield { Perception = new Perception() };
        field.Smashed += (urn, owner) => smashed.Add((urn, owner));
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(new Vector2(150, 354));
        await Frames(10);
    }

    /// <summary>Removes the scene.</summary>
    [Cleanup]
    public void Unload()
    {
        field.Free();
        player.Free();
        level.Free();
    }

    /// <summary>A swing breaks a pot, once, and it stands again in time.</summary>
    [Test]
    public async Task BreaksAPotWithABlade()
    {
        Urn urn = level.Urns.First();
        player.Respawn(urn.Position + new Vector2(-24, 0));
        player.Motor!.Face(true);
        await Frames(10);

        down.Add("attack");
        await Frames(40);

        urn.Whole.ShouldBeFalse();
        urn.GetNode<Sprite2D>("Sprite").Frame.ShouldBe((urn.Look * 2) + 1);
        smashed.ShouldHaveSingleItem().ShouldBe((urn, field.Self));
        urn.Mend(urn.Remaining + 1);
        urn.Whole.ShouldBeTrue();
        urn.GetNode<Sprite2D>("Sprite").Frame.ShouldBe(urn.Look * 2);
    }

    /// <summary>An arrow breaks one from across the way.</summary>
    [Test]
    public async Task BreaksAPotWithAnArrow()
    {
        Urn urn = level.Urns.First();
        player.Respawn(urn.Position + new Vector2(-70, 0));
        player.Motor!.Face(true);
        await Frames(10);

        Shoot(0);
        await Frames(40);

        urn.Whole.ShouldBeFalse();
        smashed.ShouldHaveSingleItem().Owner.ShouldBe(field.Self);
    }

    /// <summary>Walking under a loose spike brings it down on whoever lingers, and no guard stops it.</summary>
    [Test]
    public async Task DropsRockOnWhoeverLingers()
    {
        Dripstone drip = Clear();
        player.Respawn(new Vector2(drip.Position.X - 50, 354));
        await Frames(10);

        walking = 1;
        for (int i = 0; i < 60 && player.Position.X < drip.Position.X - 4; i++)
        {
            await Frames(1);
        }

        walking = 0;
        player.Motor!.Face(true);
        down.Add("secondary");
        drip.State.ShouldNotBe(DripState.Hanging);
        await Frames(80);

        drip.State.ShouldBe(DripState.Gone);
        drip.GetNode<Sprite2D>("Sprite").Visible.ShouldBeFalse();
        vitals.Health.ShouldBe(vitals.Max - 22);
        player.Position.X.ShouldBe(drip.Position.X, 12);
        drip.Advance(30);
        drip.State.ShouldBe(DripState.Hanging);
    }

    /// <summary>Someone creeping under it leaves it be.</summary>
    [Test]
    public async Task LeavesTheCreepingAlone()
    {
        Dripstone drip = Clear();
        player.Respawn(new Vector2(drip.Position.X - 40, 354));
        await Frames(10);

        player.Style = PlayStyle.Rogue;
        down.Add("crouch");
        walking = 1;
        await Frames(150);

        player.Position.X.ShouldBeGreaterThan(drip.Position.X);
        drip.State.ShouldBe(DripState.Hanging);
    }

    /// <summary>Shot loose, it comes down on what is beneath it.</summary>
    [Test]
    public async Task ComesDownOnAnEnemy()
    {
        Dripstone drip = level.Dripstones.First();
        Enemy slime = level.Enemies.Single();
        slime.Brain!.Snare(60);
        slime.Position.X.ShouldBe(drip.Position.X, 40);
        drip.Position = new Vector2(slime.Position.X, drip.Position.Y);
        player.Respawn(new Vector2(slime.Position.X - 150, 354));
        await Frames(10);
        float health = slime.Brain.Health;

        drip.Fall();
        await Frames(60);

        drip.State.ShouldBe(DripState.Gone);
        slime.Brain.Health.ShouldBeLessThan(health);
    }

    /// <summary>An arrow knocks it from the roof.</summary>
    [Test]
    public async Task IsShotLoose()
    {
        Dripstone drip = Clear();
        // Standing still under it does not shake it, and straight up the bow is a little behind the middle.
        player.Respawn(new Vector2(drip.Position.X - BowAim.Pivot(true, false).X, 354));
        player.Motor!.Face(true);
        await Frames(10);

        Shoot(90);
        await Frames(40);

        drip.State.ShouldNotBe(DripState.Hanging);
        drip.State.ShouldNotBe(DripState.Loose);
    }

    /// <summary>Coming down on a springcap throws the player higher than they can jump.</summary>
    [Test]
    public async Task ThrowsWhoeverComesDownOnACap()
    {
        Springcap cap = level.Springcaps.First();
        player.Respawn(new Vector2(cap.Position.X, cap.Surface - 20));
        float highest = player.Position.Y;
        bool squashed = false;
        for (int i = 0; i < 50; i++)
        {
            await Frames(1);
            highest = Math.Min(highest, player.Position.Y);
            squashed |= cap.Frame != 0;
        }

        squashed.ShouldBeTrue();
        highest.ShouldBeLessThan(cap.Surface - 100);
    }

    /// <summary>Those mirroring a level are shown its loose rock as the simulating player has it.</summary>
    [Test]
    public void ReportsFallingRock()
    {
        Dripstone drip = level.Dripstones.First();
        drip.Fall();
        drip.Advance(0.2);
        float drop = drip.Drop;

        WorldUpdate world = field.Capture();
        drip.Restore();
        field.Mirrored = true;
        field.Reflect(world);

        world.Drips.Count.ShouldBe(level.Dripstones.Count());
        drip.State.ShouldBe(DripState.Falling);
        drip.Drop.ShouldBe(drop);
    }

    /// <summary>Every pot holds something real, and rock hangs high enough to be walked under.</summary>
    [Test]
    public async Task IsPlacedSensibly()
    {
        CraftingBook book = await Books.Load();
        foreach (string name in new[] { "Wilds", "Cave", "Barrow", "Frostfell", "Mirefen", "Pit", "Spire" })
        {
            Level place = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            List<string> names = [.. place.Urns.Select(urn => (string)urn.Name), .. place.Gatherables.Select(plant => (string)plant.Name)];
            names.ShouldBeUnique(name);
            foreach (Urn urn in place.Urns)
            {
                urn.Coins.ShouldBeGreaterThan(0, $"{name} {urn.Name}");
                (urn.Item.Length == 0 || (book.Items.ContainsKey(urn.Item) && urn.Amount > 0)).ShouldBeTrue($"{name} {urn.Name}");
            }

            foreach (Dripstone drip in place.Dripstones)
            {
                place.Covered(drip.Position + new Vector2(0, -1)).ShouldBeTrue($"{name} {drip.Name}");
                place.Covered(drip.Position + new Vector2(0, 90)).ShouldBeFalse($"{name} {drip.Name}");
            }

            place.Free();
        }
    }

    // The first spike with nothing living under it.
    private Dripstone Clear()
    {
        foreach (Enemy enemy in level.Enemies.ToList())
        {
            enemy.Free();
        }

        return level.Dripstones.First();
    }

    private void Shoot(float angle)
        => field.Perform(field.Local(), new Deed { Move = new Move { Kind = (int)CombatEventKind.Arrow, Damage = 5, Speed = 380, Angle = angle, Hit = (int)HitKind.Arrow } });

    private IInput Held(string name)
    {
        Mock<IInput> input = new Mock<IInput>();
        input.Setup(i => i.IsJustPressed()).Returns(() => down.Contains(name));
        input.Setup(i => i.IsPressed()).Returns(() => down.Contains(name));
        return input.Object;
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
