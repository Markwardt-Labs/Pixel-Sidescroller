namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the player's movement rules.</summary>
internal sealed class PlayerMotorTests(Node testScene) : TestClass(testScene)
{
    private readonly PlayerSettings settings = new();

    private PlayerMotor Motor() => new(settings);

    private PlayerCommand Command(float move = 0, bool jump = false, bool held = false) => new(move, jump, held, false);

    /// <summary>Holding a direction speeds up to the run speed and no further.</summary>
    [Test]
    public void AcceleratesToRunSpeed()
    {
        PlayerMotor motor = Motor();
        Vector2 velocity = Vector2.Zero;
        for (int i = 0; i < 60; i++)
        {
            velocity = motor.Step(Command(1), velocity, true, 1.0 / 60);
        }

        velocity.X.ShouldBe(settings.RunSpeed);
    }

    /// <summary>A jump pressed on the floor goes up.</summary>
    [Test]
    public void JumpsFromFloor()
        => Motor().Step(Command(jump: true, held: true), Vector2.Zero, true, 1.0 / 60).Y.ShouldBe(-settings.JumpSpeed);

    /// <summary>A jump is still allowed just after leaving a ledge, but not long after.</summary>
    [Test]
    public void AllowsCoyoteJumpOnlyBriefly()
    {
        PlayerMotor early = Motor();
        early.Step(Command(), Vector2.Zero, true, 0.016);
        early.Step(Command(jump: true, held: true), Vector2.Zero, false, 0.05).Y.ShouldBe(-settings.JumpSpeed);

        PlayerMotor late = Motor();
        late.Step(Command(), Vector2.Zero, true, 0.016);
        late.Step(Command(jump: true, held: true), Vector2.Zero, false, 0.2).Y.ShouldBeGreaterThan(0);
    }

    /// <summary>A jump pressed just before landing happens on landing.</summary>
    [Test]
    public void RemembersEarlyJumpPress()
    {
        PlayerMotor motor = Motor();
        motor.Step(Command(jump: true, held: true), new Vector2(0, 100), false, 0.016);

        motor.Step(Command(held: true), Vector2.Zero, true, 0.016).Y.ShouldBe(-settings.JumpSpeed);
    }

    /// <summary>Letting go of jump while rising shortens the jump.</summary>
    [Test]
    public void ReleasingJumpCutsTheRise()
    {
        PlayerMotor motor = Motor();
        Vector2 velocity = motor.Step(Command(jump: true, held: true), Vector2.Zero, true, 0.016);

        Vector2 released = motor.Step(Command(), velocity, false, 0.016);

        released.Y.ShouldBeGreaterThan(velocity.Y * 0.6f);
    }

    /// <summary>Falling never exceeds the fastest fall speed.</summary>
    [Test]
    public void CapsFallSpeed()
        => Motor().Step(Command(), new Vector2(0, 5000), false, 0.016).Y.ShouldBe(settings.MaxFallSpeed);

    /// <summary>An action can slow, hold, push or turn-lock the player and forbid jumping.</summary>
    [Test]
    public void ObeysTheLimitsOfAnAction()
    {
        PlayerMotor motor = Motor();
        Vector2 slowed = Vector2.Zero;
        for (int i = 0; i < 60; i++)
        {
            slowed = motor.Step(Command(1), slowed, true, 1.0 / 60, new Movement { SpeedFactor = 0.5f });
        }

        slowed.X.ShouldBe(settings.RunSpeed / 2);
        Vector2 held = motor.Step(Command(-1, jump: true), slowed, true, 1, new Movement { Rooted = true, CanJump = false, CanTurn = false });
        held.X.ShouldBe(0);
        held.Y.ShouldBeGreaterThanOrEqualTo(0);
        motor.FacingRight.ShouldBeTrue();
        motor.Step(Command(), Vector2.Zero, true, 0.016, new Movement { Push = 200 }).X.ShouldBe(200);
    }

    /// <summary>The player can be turned without moving.</summary>
    [Test]
    public void TurnsOnRequest()
    {
        PlayerMotor motor = Motor();

        motor.Face(false);

        motor.FacingRight.ShouldBeFalse();
        motor.Step(Command(), Vector2.Zero, true, 0.016);
        motor.FacingRight.ShouldBeFalse();
    }

    /// <summary>The player faces where they steer, and resetting faces them right again.</summary>
    [Test]
    public void FacesTheSteeredDirection()
    {
        PlayerMotor motor = Motor();
        motor.Step(Command(-1), Vector2.Zero, true, 0.016);
        motor.FacingRight.ShouldBeFalse();

        motor.Reset();

        motor.FacingRight.ShouldBeTrue();
    }
}
