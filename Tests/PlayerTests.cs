namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the instant's stop and the jolt a blow gives the player.</summary>
internal sealed class PlayerTests(Node testScene) : TestClass(testScene)
{
    private Player player = null!;
    private bool attack;

    /// <summary>Adds a player in empty space, taking steps by hand.</summary>
    [Setup]
    public void Add()
    {
        attack = false;
        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        player.Move = new Mock<IInputAxis>().Object;
        player.Jump = new Mock<IInput>().Object;
        Mock<IInput> press = new Mock<IInput>();
        press.Setup(i => i.IsJustPressed()).Returns(() => attack);
        player.Attack = press.Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(new Vitals());
        TestScene.AddChild(player);
        player.SetPhysicsProcess(false);
    }

    /// <summary>Removes the player.</summary>
    [Cleanup]
    public void Remove() => player.Free();

    /// <summary>A stopped player holds still, and acts on what was pressed once it is over.</summary>
    [Test]
    public void ActsOnPressesAfterAStop()
    {
        player.Stop(0.05);
        attack = true;
        Step();
        attack = false;
        player.Frozen.ShouldBeTrue();
        player.Combat!.Busy.ShouldBeFalse();

        Step();
        Step();
        Step();
        Step();

        player.Frozen.ShouldBeFalse();
        player.Combat.Busy.ShouldBeTrue();
    }

    /// <summary>A jolt moves the view and settles back, and a weaker one does not cut a stronger one short.</summary>
    [Test]
    public void ShakesAndSettles()
    {
        Camera2D camera = player.GetNode<Camera2D>("Camera");
        Step();
        Vector2 still = camera.Offset;
        player.Shake(4, 0.2);
        player.Shake(1, 0.01);
        List<Vector2> seen = [];

        for (int i = 0; i < 8; i++)
        {
            Step();
            seen.Add(camera.Offset);
        }

        seen.ShouldContain(offset => offset != still);
        for (int i = 0; i < 20; i++)
        {
            Step();
        }

        camera.Offset.ShouldBe(still);
    }

    /// <summary>Presses held over from a stop are added to those of the step that follows.</summary>
    [Test]
    public void RemembersEveryPress()
    {
        PlayerCommand earlier = new(1, true, true, true)
        {
            SecondaryPressed = true,
            SpecialPressed = true,
            ExtraPressed = true,
            MountAttackPressed = true,
            UsePressed = true,
        };

        PlayerCommand later = new PlayerCommand(-1, false, false, false).Remembering(earlier);

        (later.Move, later.JumpHeld).ShouldBe((-1f, false));
        (later.JumpPressed && later.AttackPressed && later.SecondaryPressed && later.SpecialPressed && later.ExtraPressed && later.MountAttackPressed && later.UsePressed).ShouldBeTrue();
    }

    private void Step() => player._PhysicsProcess(1.0 / 60);
}
