namespace Markwardt.PixelSidescroller.Tests;

/// <summary>The Windspire: its works, the goblins in it and their brass master, walked and fought in the real scene.</summary>
internal sealed class SpireTests(Node testScene) : TestClass(testScene)
{
    private readonly List<Sound> heard = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Vitals vitals = null!;
    private float walk;
    private bool jumping;
    private bool leapt;
    private bool low;

    private Enemy Warden => level.Enemies.Single(enemy => enemy.Kind == EnemyKind.Warden);

    private Gate Yard => level.GetNode<Gate>("Gates/Yard");

    private Block Step => level.GetNode<Block>("Blocks/Step");

    /// <summary>Loads the tower and stands the player just inside its door.</summary>
    [Setup]
    public async Task Load()
    {
        heard.Clear();
        walk = 0;
        (jumping, leapt, low) = (false, false, false);
        vitals = new Vitals();
        level = GD.Load<PackedScene>("res://Scenes/Spire.tscn").Instantiate<Level>();
        foreach (Enemy enemy in level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        Mock<IInputAxis> move = new();
        move.Setup(axis => axis.Value).Returns(() => walk);
        player.Move = move.Object;
        Mock<IInput> jump = new();
        jump.Setup(input => input.IsPressed()).Returns(() => jumping);
        jump.Setup(input => input.IsJustPressed()).Returns(() => jumping && !leapt && (leapt = true));
        player.Jump = jump.Object;
        Mock<IInput> crouch = new();
        crouch.Setup(input => input.IsPressed()).Returns(() => low);
        player.Crouch = crouch.Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(vitals);
        Sounds sounds = new();
        sounds.Played += heard.Add;
        field = new Battlefield { Perception = new Perception(), Sounds = sounds };
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(level.Door("Out").Position);
        await Frames(5);
    }

    /// <summary>Removes the scene.</summary>
    [Cleanup]
    public void Unload()
    {
        field.Free();
        player.Free();
        level.Free();
    }

    /// <summary>It is a tower of floors with a way in, a way down from the top, someone to talk to and a waystone.</summary>
    [Test]
    public void IsATowerWithItsWorks()
    {
        (level.Storeyed, level.Outdoors, level.Hostile).ShouldBe((true, false, true));
        level.Door("Out").Destination.ShouldBe(Location.Village);
        (level.Door("Rope").Destination, level.Door("Rope").DestinationDoor).ShouldBe((Location.Spire, "Out"));
        level.Npcs.Select(npc => npc.Character).ShouldBe(["ansel"]);
        level.Waystones.Single().Id.ShouldBe("spire");
        (level.Levers.Count(), level.Gates.Count(), level.Chimes.Count(), level.Blocks.Count()).ShouldBe((6, 3, 3, 2));
        (level.Plates.Count(), level.Lifts.Count(), level.Updrafts.Count()).ShouldBe((1, 1, 4));
    }

    /// <summary>Whichever side of a gate someone is caught on, a lever or a bell there raises it.</summary>
    [Test]
    public void LeavesNobodyShutIn()
    {
        foreach (Gate gate in level.Gates)
        {
            List<Node2D> own =
            [
                .. level.Levers.Where(lever => lever.Link == gate.Link),
                .. level.Chimes.Where(chime => chime.Link == gate.Link),
            ];
            own.ShouldContain(work => Mathf.Abs(work.Position.Y - gate.Position.Y) < 8 && work.Position.X < gate.Position.X, gate.Name);
            own.ShouldContain(work => Mathf.Abs(work.Position.Y - gate.Position.Y) < 8 && work.Position.X > gate.Position.X, gate.Name);
        }
    }

    /// <summary>Every creature stands on ground, and none walks through a gate.</summary>
    [Test]
    public async Task PlacesItsEnemies()
    {
        await Frames(30);

        foreach (Enemy enemy in level.Enemies.Where(enemy => !enemy.Brain!.Stats.Flies))
        {
            (float minimum, float maximum) = level.GroundSpan(enemy.Position, enemy.Footing);
            maximum.ShouldBeGreaterThan(minimum, enemy.Name);
            foreach (Gate gate in level.Gates.Where(gate => Mathf.Abs(gate.Position.Y - enemy.Position.Y) < 16))
            {
                (maximum < gate.Position.X || minimum > gate.Position.X).ShouldBeTrue($"{enemy.Name} and {gate.Name}");
            }
        }

        Warden.Title.ShouldBe("The Brass Warden");
        (Warden.Warded(800), Warden.Warded(500)).ShouldBe((true, false));
    }

    /// <summary>A lever raises its gate, moves its partner with it and puts everything back on a second pull.</summary>
    [Test]
    public async Task RaisesAGateByItsLever()
    {
        Alone(null);
        Gate gate = level.GetNode<Gate>("Gates/Foot");
        Lever near = level.GetNode<Lever>("Levers/FootNear");
        gate.Bars.ShouldBeTrue();
        level.Solid(gate.Position + new Vector2(0, -20)).ShouldBeTrue();
        level.LeverAt(near.Position).ShouldBe(near);

        field.Pull(near);
        await Until(() => !gate.Bars, 120);

        level.GetNode<Lever>("Levers/FootFar").Thrown.ShouldBeTrue();
        level.Solid(gate.Position + new Vector2(0, -20)).ShouldBeFalse();
        heard.ShouldContain(Sound.Lever);
        heard.ShouldContain(Sound.Gate);

        field.Pull(level.GetNode<Lever>("Levers/FootFar"));
        await Until(() => gate.Bars, 120);
    }

    /// <summary>A gate waits rather than come down on whoever stands under it.</summary>
    [Test]
    public async Task NeverShutsOnAnyone()
    {
        Alone(null);
        Gate gate = level.GetNode<Gate>("Gates/Foot");
        field.Pull(level.GetNode<Lever>("Levers/FootNear"));
        await Until(() => gate.Raised >= 1, 120);
        player.Respawn(gate.Position);
        await Frames(5);

        field.Pull(level.GetNode<Lever>("Levers/FootNear"));
        await Frames(60);
        gate.Raised.ShouldBe(1);

        player.Respawn(gate.Position + new Vector2(-60, 0));
        await Until(() => gate.Bars, 120);
    }

    /// <summary>Walking into a block slides it along, and on the plate it holds the gate open.</summary>
    [Test]
    public async Task PushesABlockOntoThePlate()
    {
        Alone(null);
        Block block = level.GetNode<Block>("Blocks/Yard");
        PressurePlate plate = level.GetNode<PressurePlate>("Plates/Yard");
        float from = block.Position.X;
        player.Respawn(block.Position + new Vector2(30, 0));
        await Frames(10);
        Yard.Bars.ShouldBeTrue();

        walk = -1;
        await Until(() => block.Position.X <= block.Minimum, 600);
        walk = 0;

        block.Position.X.ShouldBeLessThan(from);
        plate.Pressed.ShouldBeTrue();
        await Until(() => !Yard.Bars, 120);

        field.Enter(level, player);
        block.Position.X.ShouldBe(from);
        (plate.Pressed, Yard.Bars).ShouldBe((false, true));
    }

    /// <summary>The ledge is out of reach of a jump from the floor, and within it from the top of the block.</summary>
    [Test]
    public async Task ReachesTheLedgeFromTheBlock()
    {
        Alone(null);
        Lever vent = level.GetNode<Lever>("Levers/Vent");
        float floor = Step.Position.Y;
        player.Respawn(new Vector2(vent.Position.X + 56, floor));
        await Frames(10);
        await Leap();
        player.Position.Y.ShouldBe(floor, 2);

        Step.Slide(vent.Position.X + 56);
        player.Respawn(Step.Position + new Vector2(0, -33));
        await Frames(15);
        await Leap();

        player.Position.Y.ShouldBe(vent.Position.Y, 4);
    }

    /// <summary>A bell struck holds its gate open for as long as it sounds.</summary>
    [Test]
    public async Task HoldsAGateWhileTheBellSounds()
    {
        Alone(null);
        Chime gong = level.GetNode<Chime>("Chimes/Gong");
        Gate gate = level.GetNode<Gate>("Gates/Gong");
        player.Respawn(gong.Position + new Vector2(-60, 0));
        await Frames(10);

        Bolt();
        await Until(() => gong.Ringing, 40);
        await Until(() => !gate.Bars, 60);
        heard.ShouldContain(Sound.Chime);

        gong.Advance(gong.Rings);
        gong.Ringing.ShouldBeFalse();
        await Until(() => gate.Bars, 60);
    }

    /// <summary>Rising air carries whoever steps into it, and keeping low sinks back through it.</summary>
    [Test]
    public async Task RidesTheUpdraft()
    {
        Alone(null);
        Updraft foot = level.GetNode<Updraft>("Updrafts/Foot");
        player.Respawn(foot.Position);
        await Frames(120);

        player.Position.Y.ShouldBeLessThan(foot.Position.Y - 180);

        low = true;
        await Until(() => player.Position.Y > foot.Position.Y - 8, 240);
    }

    /// <summary>The updraft over the western stair waits for its lever.</summary>
    [Test]
    public async Task BlowsOnlyWhenWorked()
    {
        Updraft vent = level.GetNode<Updraft>("Updrafts/Vent");
        await Frames(3);
        vent.Blowing.ShouldBeFalse();

        field.Pull(level.GetNode<Lever>("Levers/Vent"));
        await Frames(3);

        vent.Blowing.ShouldBeTrue();
        vent.Carries(vent.Position + new Vector2(0, -100)).ShouldBeTrue();
    }

    /// <summary>The lift takes its rider up a whole floor.</summary>
    [Test]
    public async Task RidesTheLift()
    {
        Alone(null);
        Lift lift = level.GetNode<Lift>("Lifts/Yard");
        float floor = lift.Position.Y;
        (lift.HeightAt(0), lift.HeightAt(lift.Period / 2), lift.HeightAt(lift.Period)).ShouldBe((0, lift.Rise, 0));
        player.Respawn(new Vector2(lift.Position.X, floor));

        await Until(() => player.Position.Y < floor - lift.Rise + 4, (int)(lift.Period * 90));
    }

    /// <summary>Brass turns every blow aside until a bell leaves its wearer reeling.</summary>
    [Test]
    public void TurnsBlowsUntilTolled()
    {
        EnemyBrain warden = new();
        warden.Begin(EnemyKind.Warden, 500, 0, 100, 900, true);
        Hit blade = new(20, HitKind.Heavy, 540, 4);
        Hit bolt = new(20, HitKind.Lightning, 540);

        warden.Meet(blade).Glanced.ShouldBeTrue();
        warden.Meet(bolt).Glanced.ShouldBeTrue();

        warden.Daze(3);

        warden.Helpless.ShouldBeTrue();
        warden.Meet(blade).ShouldBe(blade);
        warden.Take(bolt);
        for (int i = 0; i < 40; i++)
        {
            warden.Step(new EnemyView(540, 0, 4), 0.05);
        }

        warden.Helpless.ShouldBeTrue();
        for (int i = 0; i < 25; i++)
        {
            warden.Step(new EnemyView(540, 0, 4), 0.05);
        }

        warden.Helpless.ShouldBeFalse();
    }

    /// <summary>A bell struck beside the Warden leaves it open, and then has to settle before it will do so again.</summary>
    [Test]
    public async Task TollsTheWarden()
    {
        Enemy warden = Warden;
        Alone(warden);
        Chime bell = level.GetNode<Chime>("Chimes/WestBell");
        player.Respawn(bell.Position + new Vector2(60, 0));
        await Frames(5);
        walk = -1;
        await Frames(2);
        walk = 0;

        Bolt();
        await Until(() => warden.Brain!.Helpless, 60);

        bell.Idle.ShouldBeFalse();
        bell.Advance(bell.Rings);
        (bell.Ringing, bell.Idle).ShouldBe((false, false));
        bell.Advance(bell.Settles);
        bell.Idle.ShouldBeTrue();
    }

    /// <summary>A sapper's bomb lies where it lands and then goes off.</summary>
    [Test]
    public async Task IsBombedByASapper()
    {
        Enemy sapper = level.GetNode<Enemy>("Enemies/Sapper3");
        Alone(sapper);
        player.Respawn(sapper.Position + new Vector2(-110, 0));
        await Frames(5);
        sapper.Brain!.Rouse(player.Position.X);

        await Until(() => vitals.Health < vitals.Max, 360);

        heard.ShouldContain(Sound.Explosion);
    }

    /// <summary>A blade sends a bomb back the way it is swung, and frost puts one out.</summary>
    [Test]
    public async Task BatsAndSnuffsBombs()
    {
        Enemy sapper = level.GetNode<Enemy>("Enemies/Sapper3");
        Alone(sapper);
        player.Respawn(sapper.Position + new Vector2(-110, 0));
        await Frames(5);
        sapper.Brain!.Rouse(player.Position.X);
        await Until(() => Bombs().Count > 0, 240);
        ProjectileUpdate thrown = Bombs()[0];

        // Stood just short of it and swinging back toward the thrower.
        Fighter batter = field.Local() with { Position = new Vector2(thrown.X - 20, thrown.Y + 24), FacingRight = true };
        field.Perform(batter, new Deed { Move = new Move { Kind = (int)CombatEventKind.Strike, Damage = 1, Reach = 40, Hit = (int)HitKind.Light } });

        ProjectileUpdate batted = Bombs().Single(bomb => bomb.Id == thrown.Id);
        batted.VelocityX.ShouldBeGreaterThan(0);

        Fighter caster = field.Local() with { Position = new Vector2(batted.X, sapper.Position.Y) };
        field.Perform(caster, new Deed { Move = new Move { Kind = (int)CombatEventKind.FrostNova, Reach = 80, Hit = (int)HitKind.Frost } });

        Bombs().ShouldBeEmpty();
    }

    /// <summary>Spread feathers slow a fall to a glide, and sprung boots jump higher.</summary>
    [Test]
    public async Task GlidesAndSprings()
    {
        Alone(null);
        field.Boons = new Boons { Gliding = true, Leap = 1.12f };
        await Frames(3);
        float floor = player.Position.Y;

        jumping = true;
        float highest = floor;
        bool glided = false;
        for (int i = 0; i < 120; i++)
        {
            await Frames(1);
            highest = Math.Min(highest, player.Position.Y);
            glided |= player.Gliding;
            if (player.Gliding)
            {
                player.Velocity.Y.ShouldBeLessThanOrEqualTo(60);
            }
        }

        glided.ShouldBeTrue();
        (floor - highest).ShouldBeGreaterThan(88);
    }

    /// <summary>Another machine's pull and push are carried out here, and what it is told shows there.</summary>
    [Test]
    public async Task SharesItsWorks()
    {
        Alone(null);
        Block block = level.GetNode<Block>("Blocks/Yard");
        float from = block.Position.X;
        await Frames(3);

        field.Perform(field.Local(), new Deed { Lever = 1 });
        field.Perform(field.Local(), new Deed { Push = new Push { Block = 0, Direction = -1 } });
        field.Perform(field.Local(), new Deed { Lever = 99 });
        field.Perform(field.Local(), new Deed { Push = new Push { Block = 7, Direction = -1 } });

        level.Levers.First().Thrown.ShouldBeTrue();
        block.Position.X.ShouldBeLessThan(from);

        WorldUpdate world = field.Capture();
        (world.Levers.Count, world.Plates.Count, world.Chimes.Count, world.Blocks.Count).ShouldBe((6, 1, 3, 2));
        field.Enter(level, player);
        List<Deed> asked = [];
        field.Asked += asked.Add;
        field.Mirrored = true;

        field.Pull(level.Levers.First());
        level.Levers.First().Thrown.ShouldBeFalse();
        asked.ShouldContain(deed => deed.Lever == 1);

        field.Reflect(world);

        level.Levers.First().Thrown.ShouldBeTrue();
        block.Position.X.ShouldBe(world.Blocks[0].X, 0.01);
    }

    /// <summary>In a tower, passing a checkpoint's place a floor above or below it is not passing it.</summary>
    [Test]
    public void KeepsCheckpointsToTheirFloors()
    {
        Marker2D hall = level.GetNode<Marker2D>("Checkpoints/Hall");
        Vector2 before = new(64, 1280);

        level.Checkpoint(hall.Position.X + 20, hall.Position.X - 20, before, 1280).ShouldNotBe(hall.Position);
        level.Checkpoint(hall.Position.X + 20, hall.Position.X - 20, before, hall.Position.Y).ShouldBe(hall.Position);
    }

    // Takes every other creature out of the fight.
    private void Alone(Enemy? kept)
    {
        foreach (Enemy other in level.Enemies.Where(enemy => enemy != kept && !enemy.Dormant).ToList())
        {
            other.Free();
        }
    }

    private void Bolt()
        => field.Perform(field.Local(), new Deed { Move = new Move { Kind = (int)CombatEventKind.Firebolt, Damage = 18, Speed = 330, Hit = (int)HitKind.Fire } });

    private List<ProjectileUpdate> Bombs()
        => [.. field.Capture().Projectiles.Where(shot => shot.Kind == (int)ProjectileKind.Bomb)];

    // A whole jump, held to its top, and the landing after it.
    private async Task Leap()
    {
        (jumping, leapt) = (true, false);
        await Frames(40);
        jumping = false;
        await Frames(40);
    }

    private async Task Until(Func<bool> met, int frames)
    {
        for (int i = 0; i < frames && !met(); i++)
        {
            await Frames(1);
        }

        met().ShouldBeTrue();
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
