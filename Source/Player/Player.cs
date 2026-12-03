namespace Markwardt.PixelSidescroller;

/// <summary>The character the player controls.</summary>
internal sealed partial class Player : CharacterBody2D
{
    private readonly List<CombatEvent> events = [];
    private Sprite2D sprite = null!;
    private Camera2D camera = null!;
    private double clock;
    private double watching;

    /// <summary>Gets or sets the horizontal movement input.</summary>
    [Inject(ActionKeys.Move)]
    public IInputAxis? Move { get; set; }

    /// <summary>Gets or sets the jump input.</summary>
    [Inject(ActionKeys.Jump)]
    public IInput? Jump { get; set; }

    /// <summary>Gets or sets the attack input.</summary>
    [Inject(ActionKeys.Attack)]
    public IInput? Attack { get; set; }

    /// <summary>Gets or sets the secondary action input.</summary>
    [Inject(ActionKeys.Secondary)]
    public IInput? Secondary { get; set; }

    /// <summary>Gets or sets the special action input.</summary>
    [Inject(ActionKeys.Special)]
    public IInput? Special { get; set; }

    /// <summary>Gets or sets the extra action input.</summary>
    [Inject(ActionKeys.Extra)]
    public IInput? Extra { get; set; }

    /// <summary>Gets or sets the sprint input.</summary>
    [Inject(ActionKeys.Sprint)]
    public IInput? Sprint { get; set; }

    /// <summary>Gets or sets the crouch input.</summary>
    [Inject(ActionKeys.Crouch)]
    public IInput? Crouch { get; set; }

    /// <summary>Gets or sets the aim up input.</summary>
    [Inject(ActionKeys.AimUp)]
    public IInput? AimUp { get; set; }

    /// <summary>Gets or sets the movement rules.</summary>
    [Inject]
    public IPlayerMotor? Motor { get; set; }

    /// <summary>Gets or sets the frame picker.</summary>
    [Inject]
    public IPlayerAnimator? Animator { get; set; }

    /// <summary>Gets or sets the move set.</summary>
    [Inject]
    public IPlayerCombat? Combat { get; set; }

    /// <summary>Gets or sets whether the player ignores the controls, standing where they are.</summary>
    public bool Held { get; set; }

    /// <summary>Gets or sets the way of fighting in use.</summary>
    public PlayStyle Style { get; set; }

    /// <summary>Gets or sets the melee weapon a warrior carries.</summary>
    public Weapon Weapon { get; set; } = Weapon.Sword;

    /// <summary>Gets or sets whether an enemy is open to execution.</summary>
    public bool CanExecute { get; set; }

    /// <summary>Gets or sets whether the player is concealed from enemies.</summary>
    public bool Concealed { get; set; }

    /// <summary>Gets the pose of the latest physics step.</summary>
    public PlayerPose Pose { get; private set; }

    /// <summary>Gets whether the player faces right.</summary>
    public bool FacingRight => Motor?.FacingRight ?? true;

    /// <summary>Gets the space the player can be hit in, which shrinks when keeping low.</summary>
    public Rect2 Body
    {
        get
        {
            float height = Combat?.Crouching == true ? 28 : 42;
            return new Rect2(Position.X - 7, Position.Y - height, 14, height);
        }
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        sprite = GetNode<Sprite2D>("Sprite");
        camera = GetNode<Camera2D>("Camera");
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (Move is null || Jump is null || Motor is null || Animator is null)
        {
            return;
        }

        PlayerCommand command = Held ? default : Read(Move, Jump);
        CombatStep? step = Combat?.Step(command, new CombatSituation(Style, Weapon, IsOnFloor(), Math.Abs(Velocity.X) > 20, CanExecute), delta);
        events.AddRange(step?.Events ?? []);
        Pose = step?.Pose ?? default;
        Velocity = Motor.Step(command, Velocity, IsOnFloor(), delta, step?.Movement);
        MoveAndSlide();
        sprite.FlipH = !Motor.FacingRight;
        sprite.Frame = Animator.Update(Velocity, IsOnFloor(), Pose, delta);

        // Drawing the bow looks ahead, so that distant targets come into view, and a volley is watched until it lands.
        watching = Pose.Kind == PoseKind.Loose && Pose.Variant == 1 ? 1.2 : Math.Max(watching - delta, 0);
        float ahead = Pose.Kind == PoseKind.Draw || watching > 0 ? (Motor.FacingRight ? 150 : -150) : 0;
        camera.Offset = new Vector2(Mathf.MoveToward(camera.Offset.X, ahead, 420 * (float)delta), 0);
        Tint(delta);
    }

    /// <summary>Hands over what the player's moves have done since last asked.</summary>
    /// <returns>The events, oldest first.</returns>
    public IReadOnlyList<CombatEvent> TakeEvents()
    {
        IReadOnlyList<CombatEvent> taken = [.. events];
        events.Clear();
        return taken;
    }

    /// <summary>Stops the player and turns them to look at something.</summary>
    /// <param name="x">Its horizontal position.</param>
    public void StopAndFace(float x)
    {
        Velocity = Vector2.Zero;
        events.Clear();
        Motor?.Reset();
        Motor?.Face(x >= Position.X);
    }

    /// <summary>Pushes the player along the ground.</summary>
    /// <param name="speed">Speed added, negative to the left.</param>
    public void Shove(float speed) => Velocity += new Vector2(speed, 0);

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
        events.Clear();
        watching = 0;
        Motor?.Reset();
        ResetPhysicsInterpolation();
        camera.Offset = Vector2.Zero;
        camera.ResetSmoothing();
        camera.ResetPhysicsInterpolation();
    }

    private PlayerCommand Read(IInputAxis move, IInput jump)
        => new(move.Value, jump.IsJustPressed(), jump.IsPressed(), Attack?.IsJustPressed() == true)
        {
            AttackHeld = Attack?.IsPressed() == true,
            SecondaryPressed = Secondary?.IsJustPressed() == true,
            SecondaryHeld = Secondary?.IsPressed() == true,
            SpecialPressed = Special?.IsJustPressed() == true,
            ExtraPressed = Extra?.IsJustPressed() == true,
            Sprint = Sprint?.IsPressed() == true,
            Crouch = Crouch?.IsPressed() == true,
            AimUp = AimUp?.IsPressed() == true,
        };

    private void Tint(double delta)
    {
        clock += delta;
        bool blink = Combat?.Shielded == true && (int)(clock * 14) % 2 == 0;
        float strength = Concealed ? 0.7f : 1;
        sprite.SelfModulate = blink ? new Color(1.6f, 0.6f, 0.6f, strength) : new Color(1, 1, 1, strength);
    }
}
