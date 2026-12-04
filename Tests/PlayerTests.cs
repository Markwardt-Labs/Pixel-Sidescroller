namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the instant's stop and the jolt a blow gives the player.</summary>
internal sealed class PlayerTests(Node testScene) : TestClass(testScene)
{
    private Player player = null!;
    private bool attack;
    private bool held;
    private float move;

    /// <summary>Adds a player in empty space, taking steps by hand.</summary>
    [Setup]
    public void Add()
    {
        attack = false;
        held = false;
        move = 0;
        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        Mock<IInputAxis> axis = new Mock<IInputAxis>();
        axis.Setup(a => a.Value).Returns(() => move);
        player.Move = axis.Object;
        player.Jump = new Mock<IInput>().Object;
        Mock<IInput> press = new Mock<IInput>();
        press.Setup(i => i.IsJustPressed()).Returns(() => attack);
        press.Setup(i => i.IsPressed()).Returns(() => held);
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

    /// <summary>An archer turns to the pointer and points the bow at it, whichever way they walk, and shoots that way.</summary>
    [Test]
    public void AimsWhereThePointerIs()
    {
        Vector2 toward = new(-80, -32);
        Mock<IPointer> pointer = new Mock<IPointer>();
        pointer.Setup(p => p.Locate(The<CanvasItem>.IsAnyValue)).Returns(() => player.Position + toward);
        List<BowShot> shots = [];
        Mock<IArcher> archer = new Mock<IArcher>();
        archer.Setup(a => a.Picture(The<BowShot>.IsAnyValue)).Returns<BowShot>(shot =>
        {
            shots.Add(shot);
            return new PlaceholderTexture2D();
        });
        player.Pointer = pointer.Object;
        player.Arm(archer.Object);
        player.Style = PlayStyle.Ranger;
        player.Weapon = Weapon.Bow;
        Sprite2D figure = player.GetNode<Sprite2D>("Sprite");
        ArcherSprite aiming = player.GetNode<ArcherSprite>("Aiming");

        attack = held = true;
        move = 1;
        Step();
        attack = false;
        Step();

        player.FacingRight.ShouldBeFalse();
        player.Pose.Aim!.Value.ShouldBe(0, 2);
        (figure.Visible, aiming.Visible, aiming.FlipH).ShouldBe((false, true, true));
        shots[^1].Near.ShouldBeFalse();

        toward = new Vector2(60, -92);
        move = -1;
        for (int i = 0; i < 20; i++)
        {
            Step();
        }

        player.FacingRight.ShouldBeTrue();
        player.Pose.Aim!.Value.ShouldBe(Mathf.RadToDeg(MathF.Atan2(60, 63)), 2);
        (aiming.FlipH, shots[^1].Near, shots[^1].Stage).ShouldBe((false, true, 1));

        held = false;
        Step();
        CombatEvent arrow = player.TakeEvents().ShouldHaveSingleItem();
        arrow.Angle.ShouldBe(player.Pose.Aim!.Value);
        shots[^1].Stage.ShouldBe(3);
        for (int i = 0; i < 20; i++)
        {
            Step();
        }

        (figure.Visible, aiming.Visible, player.Pose.Aim).ShouldBe((true, false, null));
    }

    private void Step() => player._PhysicsProcess(1.0 / 60);
}
