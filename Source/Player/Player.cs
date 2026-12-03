namespace Markwardt.PixelSidescroller;

/// <summary>The character the player controls.</summary>
internal sealed partial class Player : CharacterBody2D
{
    private Sprite2D sprite = null!;
    private Camera2D camera = null!;

    /// <summary>Gets or sets the horizontal movement input.</summary>
    [Inject(ActionKeys.Move)]
    public IInputAxis? Move { get; set; }

    /// <summary>Gets or sets the jump input.</summary>
    [Inject(ActionKeys.Jump)]
    public IInput? Jump { get; set; }

    /// <summary>Gets or sets the attack input.</summary>
    [Inject(ActionKeys.Attack)]
    public IInput? Attack { get; set; }

    /// <summary>Gets or sets the movement rules.</summary>
    [Inject]
    public IPlayerMotor? Motor { get; set; }

    /// <summary>Gets or sets the frame picker.</summary>
    [Inject]
    public IPlayerAnimator? Animator { get; set; }

    /// <summary>Gets or sets whether the player ignores the controls, standing where they are.</summary>
    public bool Held { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        sprite = GetNode<Sprite2D>("Sprite");
        camera = GetNode<Camera2D>("Camera");
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (Move is null || Jump is null || Attack is null || Motor is null || Animator is null)
        {
            return;
        }

        PlayerCommand command = Held ? default : new(Move.Value, Jump.IsJustPressed(), Jump.IsPressed(), Attack.IsJustPressed());
        Velocity = Motor.Step(command, Velocity, IsOnFloor(), delta);
        MoveAndSlide();
        sprite.FlipH = !Motor.FacingRight;
        sprite.Frame = Animator.Update(Velocity, IsOnFloor(), Motor.AttackProgress, delta);
    }

    /// <summary>Stops the player and turns them to look at something, ending any swing.</summary>
    /// <param name="x">Its horizontal position.</param>
    public void StopAndFace(float x)
    {
        Velocity = Vector2.Zero;
        Motor?.Reset();
        Motor?.Face(x >= Position.X);
    }

    /// <summary>Changes how the character looks.</summary>
    /// <param name="sheet">An animation sheet laid out as <see cref="PlayerSheet"/> describes.</param>
    public void Wear(Texture2D sheet) => sprite.Texture = sheet;

    /// <summary>Keeps the camera inside the level.</summary>
    /// <param name="size">The level's size in pixels.</param>
    public void LimitCamera(Vector2I size)
    {
        camera.LimitLeft = 0;
        camera.LimitTop = 0;
        camera.LimitRight = size.X;
        camera.LimitBottom = size.Y;
    }

    /// <summary>Puts the player somewhere at a standstill.</summary>
    /// <param name="position">Where the player's feet go.</param>
    public void Respawn(Vector2 position)
    {
        Position = position;
        Velocity = Vector2.Zero;
        Motor?.Reset();
        ResetPhysicsInterpolation();
        camera.ResetSmoothing();
        camera.ResetPhysicsInterpolation();
    }
}
