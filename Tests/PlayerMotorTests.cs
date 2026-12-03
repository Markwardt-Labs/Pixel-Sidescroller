namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the player's movement rules.</summary>
internal sealed class PlayerMotorTests(Node testScene) : TestClass(testScene)
{
    private readonly PlayerSettings settings = new();
    private readonly Movement sprinting = new() { SpeedFactor = 1.5f, Sprinting = true };

    private float SprintSpeed => settings.RunSpeed * sprinting.SpeedFactor;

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

    /// <summary>A jump at a sprint rises faster and holds the sprint's speed until it lands.</summary>
    [Test]
    public void LeapsFartherAndHigherFromASprint()
    {
        PlayerMotor motor = Motor();

        Vector2 velocity = motor.Step(Command(1, jump: true, held: true), new Vector2(SprintSpeed, 0), true, 0.016, sprinting);

        velocity.ShouldBe(new Vector2(SprintSpeed, -settings.JumpSpeed * settings.SprintJumpFactor));
        for (int i = 0; i < 30; i++)
        {
            velocity = motor.Step(Command(1, held: true), velocity, false, 1.0 / 60);
        }

        velocity.X.ShouldBe(SprintSpeed);
        motor.Step(Command(1), velocity, true, 0.016).X.ShouldBeLessThan(SprintSpeed);
        motor.Step(Command(1), velocity, false, 0.1).X.ShouldBeLessThan(SprintSpeed);
    }

    /// <summary>Holding sprint without yet outpacing a run, as from a standstill or against a wall, jumps as usual.</summary>
    [Test]
    public void JumpsAsUsualUntilTheSprintIsUnderWay()
    {
        foreach (float speed in new[] { 0, settings.RunSpeed, -SprintSpeed })
        {
            Motor().Step(Command(1, jump: true, held: true), new Vector2(speed, 0), true, 0.016, sprinting).Y.ShouldBe(-settings.JumpSpeed);
        }

        Motor().Step(Command(1, jump: true, held: true), new Vector2(SprintSpeed, 0), true, 0.016).Y.ShouldBe(-settings.JumpSpeed);
    }

    /// <summary>A sprint off a ledge can still be turned into a leap for a moment.</summary>
    [Test]
    public void LeapsJustAfterSprintingOffALedge()
    {
        PlayerMotor motor = Motor();
        Vector2 velocity = motor.Step(Command(1), new Vector2(SprintSpeed, 0), true, 0.016, sprinting);
        velocity = motor.Step(Command(1), velocity, false, 0.05);
        velocity.X.ShouldBeLessThan(SprintSpeed);

        Vector2 leapt = motor.Step(Command(1, jump: true, held: true), velocity, false, 0.016);

        leapt.ShouldBe(new Vector2(SprintSpeed, -settings.JumpSpeed * settings.SprintJumpFactor));
    }

    /// <summary>Letting go, turning back or slowing for an action gives up a leap's speed for good.</summary>
    [Test]
    public void GivesUpALeapsSpeedWhenNotKeptUp()
    {
        (PlayerCommand Command, Movement? Movement)[] breaks =
        [
            (Command(), null),
            (Command(-1), null),
            (Command(1), new Movement { SpeedFactor = 0.3f }),
            (Command(1), new Movement { Push = 100 }),
        ];

        foreach ((PlayerCommand command, Movement? movement) in breaks)
        {
            PlayerMotor motor = Motor();
            Vector2 velocity = motor.Step(Command(1, jump: true, held: true), new Vector2(SprintSpeed, 0), true, 0.016, sprinting);
            velocity = motor.Step(command, velocity, false, 0.05, movement);

            for (int i = 0; i < 30; i++)
            {
                velocity = motor.Step(Command(1), velocity, false, 1.0 / 60);
            }

            velocity.X.ShouldBe(settings.RunSpeed, $"{command.Move} {movement}");
        }
    }

    /// <summary>A leap goes higher than a jump, yet not onto a ledge three tiles up.</summary>
    [Test]
    public void LeapsHigherButShortOfThreeTiles()
    {
        float jump = Height(0, null);
        float leap = Height(SprintSpeed, sprinting);

        leap.ShouldBeGreaterThan(jump + 8);
        leap.ShouldBeLessThan(96);
    }

    // How far a held jump rises, stepped at the physics rate.
    private float Height(float speed, Movement? movement)
    {
        PlayerMotor motor = Motor();
        float delta = 1f / 60;
        Vector2 velocity = motor.Step(Command(1, jump: true, held: true), new Vector2(speed, 0), true, delta, movement);
        float height = 0;
        while (velocity.Y < 0)
        {
            height -= velocity.Y * delta;
            velocity = motor.Step(Command(1, held: true), velocity, false, delta);
        }

        return height;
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
