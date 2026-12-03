namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the player's movement rules.</summary>
internal sealed class PlayerMotorTests(Node testScene) : TestClass(testScene)
{
    private readonly PlayerSettings settings = new();

    private PlayerMotor Motor() => new(settings);

    private PlayerCommand Command(float move = 0, bool jump = false, bool held = false, bool attack = false) => new(move, jump, held, attack);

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

    /// <summary>A swing stops the player on the ground, blocks jumping and then ends.</summary>
    [Test]
    public void SwingRootsThePlayerAndEnds()
    {
        PlayerMotor motor = Motor();
        Vector2 velocity = motor.Step(Command(1, jump: true, attack: true), new Vector2(100, 0), true, 0.016);

        motor.AttackProgress.ShouldBe(0);
        velocity.X.ShouldBeLessThan(100);
        velocity.Y.ShouldBeGreaterThanOrEqualTo(0);

        motor.Step(Command(), velocity, true, settings.AttackDuration);

        motor.AttackProgress.ShouldBeNull();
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
        motor.AttackProgress.ShouldBeNull();
    }
}
