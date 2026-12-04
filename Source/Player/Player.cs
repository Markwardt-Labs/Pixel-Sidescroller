namespace Markwardt.PixelSidescroller;

/// <summary>The character the player controls.</summary>
internal sealed partial class Player : CharacterBody2D
{
    private readonly List<CombatEvent> events = [];
    private readonly Dictionary<MountKind, Texture2D> mountArt = new();
    private Sprite2D sprite = null!;
    private Sprite2D steed = null!;
    private Texture2D? onFoot;
    private Texture2D? riding;
    private Camera2D camera = null!;
    private double clock;
    private double watching;
    private double stopLeft;
    private double shakeLeft;
    private double shakeLength;
    private float shakeSize;
    private float lookAhead;
    private int shakeStep;
    private readonly float webSpeed = 0.45f;
    private readonly float webJump = 0.65f;
    private readonly float bogSpeed = 0.55f;
    private readonly float bogJump = 0.8f;
    private readonly float numbSpeed = 0.8f;
    private readonly float iceGrip = 0.12f;
    private readonly float updraftSpeed = 160;
    private readonly float updraftPull = 1800;
    private readonly float glideFall = 55;
    private readonly float spring = 520;
    private readonly float springHeld = 600;
    private Webbing webbing = null!;
    private Plume feathers = null!;
    private PlayerCommand remembered;
    private (Texture2D Sheet, Texture2D? Saddled, Weapon Held)? changing;
    private ArcherSprite aiming = null!;
    private IArcher? archer;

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

    /// <summary>Gets or sets the mouse as something to aim with.</summary>
    [Inject]
    public IPointer? Pointer { get; set; }

    /// <summary>Gets or sets the dodge input.</summary>
    [Inject(ActionKeys.Dodge)]
    public IInput? Dodge { get; set; }

    /// <summary>Gets or sets the movement rules.</summary>
    [Inject]
    public IPlayerMotor? Motor { get; set; }

    /// <summary>Gets or sets the frame picker.</summary>
    [Inject]
    public IPlayerAnimator? Animator { get; set; }

    /// <summary>Gets or sets the move set.</summary>
    [Inject]
    public IPlayerCombat? Combat { get; set; }

    /// <summary>Gets or sets the input that puts the weapon away or takes it out.</summary>
    [Inject(ActionKeys.Sheathe)]
    public IInput? Sheathe { get; set; }

    /// <summary>Gets or sets the input that uses the style's art.</summary>
    [Inject(ActionKeys.Art)]
    public IInput? Art { get; set; }

    /// <summary>Gets or sets the mount's attack input.</summary>
    [Inject(ActionKeys.MountAttack)]
    public IInput? MountAttack { get; set; }

    /// <summary>Gets or sets the mount.</summary>
    [Inject]
    public IMount? Mount { get; set; }

    /// <summary>Gets or sets the mount's frame picker.</summary>
    [Inject]
    public IMountAnimator? MountAnimator { get; set; }

    /// <summary>Gets or sets the horse's art.</summary>
    [Inject(MountKeys.Horse)]
    public IAsset<Texture2D>? HorseArt { get; set; }

    /// <summary>Gets or sets the wolf's art.</summary>
    [Inject(MountKeys.Wolf)]
    public IAsset<Texture2D>? WolfArt { get; set; }

    /// <summary>Gets or sets the boar's art.</summary>
    [Inject(MountKeys.Boar)]
    public IAsset<Texture2D>? BoarArt { get; set; }

    /// <summary>Gets or sets the input that uses the item at hand.</summary>
    [Inject(ActionKeys.UseItem)]
    public IInput? UseItem { get; set; }

    /// <summary>Gets or sets how the item at hand is used, if there is one.</summary>
    public QuickKind Quick { get; set; }

    /// <summary>Gets or sets the traits that count just now.</summary>
    public TraitSet Traits { get; set; }

    /// <summary>Gets whether the player is in the saddle.</summary>
    public bool Mounted => Mount?.Mounted == true;

    /// <summary>Gets whether the latest step was held still by a blow landing.</summary>
    public bool Frozen { get; private set; }

    /// <summary>Gets or sets whether the player ignores the controls, standing where they are.</summary>
    public bool Held { get; set; }

    /// <summary>Gets or sets the way of fighting in use.</summary>
    public PlayStyle Style { get; set; }

    /// <summary>Gets or sets the weapon equipped.</summary>
    public Weapon Weapon { get; set; } = Weapon.Sword;

    /// <summary>Gets or sets the shield carried.</summary>
    public Shield Shield { get; set; }

    /// <summary>Gets the weapon being shown, which lags behind the one equipped while one is changed for another.</summary>
    public Weapon Shown { get; private set; } = Weapon.Sword;

    /// <summary>Gets or sets what the mana a spell costs is multiplied by.</summary>
    public float SpellCost { get; set; } = 1;

    /// <summary>Gets or sets whether an enemy is open to execution.</summary>
    public bool CanExecute { get; set; }

    /// <summary>Gets or sets whether web clings to the player, who is then slow and cannot sprint or leap high.</summary>
    public bool Webbed { get; set; }

    /// <summary>Gets or sets whether frostbite has slowed the player.</summary>
    public bool Numb { get; set; }

    /// <summary>Gets or sets whether there is ice underfoot.</summary>
    public bool Slick { get; set; }

    /// <summary>Gets or sets whether the player is wading bog water, which is slow going and leaves little spring to leap with.</summary>
    public bool Bogged { get; set; }

    /// <summary>Gets or sets whether rising air is carrying the player up.</summary>
    public bool Lifted { get; set; }

    /// <summary>Gets or sets whether the player can spread a fall out by holding jump.</summary>
    public bool Featherlight { get; set; }

    /// <summary>Gets whether the player is gliding now.</summary>
    public bool Gliding { get; private set; }

    /// <summary>Gets or sets what the height of the player's leaps is helped by.</summary>
    public float Spring { get; set; } = 1;

    /// <summary>Gets which way the player was walking on the ground in the latest step: -1, 0 or 1.</summary>
    public int Heading { get; private set; }

    /// <summary>Gets or sets whether the player is concealed from enemies.</summary>
    public bool Concealed { get; set; }

    /// <summary>Gets the pose of the latest physics step.</summary>
    public PlayerPose Pose { get; private set; }

    /// <summary>Gets how far the saddle moves the rider from where someone standing is drawn, and zero on foot.</summary>
    public Vector2 Seat => Mounted ? sprite.Offset + PlayerSheet.Feet : Vector2.Zero;

    /// <summary>Gets what is drawn of the player now: the frame, where it sits and the mount's frame.</summary>
    public (int Frame, Vector2 Offset, int MountFrame) Picture => (sprite.Frame % PlayerSheet.FarSide, sprite.Offset, steed.Frame);

    /// <summary>Gets whether the player faces right.</summary>
    public bool FacingRight => Motor?.FacingRight ?? true;

    /// <summary>Gets the space the player can be hit in, which shrinks when keeping low.</summary>
    public Rect2 Body
    {
        get
        {
            // Rider and mount together make a much larger target.
            if (Mounted)
            {
                return new Rect2(Position.X - 20, Position.Y - 66, 40, 66);
            }

            float height = Combat?.Crouching == true ? 28 : 42;
            return new Rect2(Position.X - 7, Position.Y - height, 14, height);
        }
    }

    // Web winds round the legs of one on foot, and round the mount's when riding.
    private Vector2I Caught => Mounted ? new Vector2I(44, 30) : new Vector2I(18, 20);

    /// <inheritdoc />
    public override async void _Ready()
    {
        sprite = GetNode<Sprite2D>("Sprite");
        steed = GetNode<Sprite2D>("Mount");
        webbing = new Webbing { Name = "Webbing", Visible = false };
        AddChild(webbing);
        aiming = new ArcherSprite { Name = "Aiming", Visible = false };
        AddChild(aiming);
        MoveChild(aiming, sprite.GetIndex() + 1);
        feathers = new Plume { Name = "Plume", Visible = false };
        AddChild(feathers);
        camera = GetNode<Camera2D>("Camera");
        await Load(MountKind.Horse, HorseArt);
        await Load(MountKind.Wolf, WolfArt);
        await Load(MountKind.Boar, BoarArt);
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event) => Pointer?.Notice(@event);

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (Move is null || Jump is null || Motor is null || Animator is null)
        {
            return;
        }

        PlayerCommand command = Held ? default : Read(Move, Jump);

        // A blow landing holds everything for an instant; what is pressed meanwhile is acted on afterwards.
        Frozen = stopLeft > 0;
        if (Frozen)
        {
            stopLeft -= delta;
            remembered = command.Remembering(remembered);
            Frame();
            return;
        }

        Rearm();
        command = Held ? default : command.Remembering(remembered);
        remembered = default;
        if (Webbed || Bogged)
        {
            command = command with { Sprint = false };
        }

        bool mounted = Mounted;
        CombatStep? step = Combat?.Step(command, new CombatSituation(Style, Weapon, IsOnFloor(), Math.Abs(Velocity.X) > 20, CanExecute, mounted, Quick, Traits, SpellCost, Shield), delta);
        events.AddRange(step?.Events ?? []);
        Movement? movement = step?.Movement;

        // Someone on foot turns to the side the pointer is on, as long as the bow follows it and as it is loosed. A
        // rider's mount keeps its own way, and the rider turns in the saddle.
        bool following = step?.Pose is { Aim: not null } now && (now.Kind == PoseKind.Draw || Pose.Kind != PoseKind.Loose);
        if (following && !mounted && Pointer?.Locate(this) is Vector2 point)
        {
            Motor.Face(Beside(point));
            movement = movement! with { CanTurn = false };
        }

        Pose = (step?.Pose ?? default) with { Mounted = mounted, Stowed = Combat?.Sheathed == true, FacingLeft = !Motor.FacingRight };
        if (mounted)
        {
            MountStep ride = Mount!.Step(command, delta, Traits);
            events.AddRange(ride.Events);
            movement = ride.Movement.With(movement);
        }
        else
        {
            Mount?.Tick(delta);
        }

        if (Webbed)
        {
            movement ??= Movement.Free;
            movement = movement with { SpeedFactor = movement.SpeedFactor * webSpeed, JumpFactor = movement.JumpFactor * webJump };
        }

        if (Bogged)
        {
            movement ??= Movement.Free;
            movement = movement with { SpeedFactor = movement.SpeedFactor * bogSpeed, JumpFactor = movement.JumpFactor * bogJump };
        }

        if (Numb)
        {
            movement ??= Movement.Free;
            movement = movement with { SpeedFactor = movement.SpeedFactor * numbSpeed };
        }

        if (Spring != 1)
        {
            movement ??= Movement.Free;
            movement = movement with { JumpFactor = movement.JumpFactor * Spring };
        }

        if (Slick)
        {
            // Little to push against: slow to get going, and slower to stop.
            movement ??= Movement.Free;
            movement = movement with { AccelerationFactor = movement.AccelerationFactor * iceGrip };
        }

        float falling = Velocity.Y;
        Velocity = Motor.Step(command, Velocity, IsOnFloor(), delta, movement);
        Heading = IsOnFloor() ? Math.Sign(command.Move) : 0;

        // Rising air takes over from gravity, though keeping low sinks through it; otherwise spread feathers only slow a fall.
        bool carried = Lifted && !command.Crouch;
        Gliding = Featherlight && !mounted && !carried && !IsOnFloor() && command.JumpHeld && Velocity.Y >= glideFall;
        if (carried)
        {
            Velocity = new Vector2(Velocity.X, Mathf.MoveToward(falling, -updraftSpeed, updraftPull * (float)delta));
        }
        else if (Gliding)
        {
            Velocity = new Vector2(Velocity.X, glideFall);
        }

        MoveAndSlide();
        bool shown = Motor.FacingRight != Pose.Turned;
        sprite.FlipH = !shown;

        // A rider sits still while the mount does the running and jumping beneath them.
        sprite.Frame = PlayerSheet.Facing(Animator.Update(mounted ? Vector2.Zero : Velocity, mounted || IsOnFloor(), Pose, delta), shown);
        ShowMount(delta);
        aiming.Show(archer, Pose, shown, sprite);

        // Drawing the bow looks ahead, so that distant targets come into view, and a volley is watched until it lands.
        watching = Pose.Kind == PoseKind.Loose && Pose.Variant == 1 ? 1.2 : Math.Max(watching - delta, 0);
        bool forward = Motor.FacingRight != Math.Abs(Pose.Aim ?? 0) > 90;
        float ahead = Pose.Kind == PoseKind.Draw || watching > 0 ? (forward ? 150 : -150) : 0;
        lookAhead = Mathf.MoveToward(lookAhead, ahead, 420 * (float)delta);
        shakeLeft = Math.Max(shakeLeft - delta, 0);
        Frame();
        Tint(delta);
        aiming.SelfModulate = sprite.SelfModulate;
    }

    /// <summary>Holds the player still for an instant, as a blow lands.</summary>
    /// <param name="seconds">For how long.</param>
    public void Stop(double seconds) => stopLeft = Math.Max(stopLeft, seconds);

    /// <summary>Jolts the view.</summary>
    /// <param name="pixels">How far at first.</param>
    /// <param name="seconds">How long it takes to settle.</param>
    public void Shake(float pixels, double seconds)
    {
        if (pixels >= shakeSize || shakeLeft <= 0)
        {
            shakeSize = pixels;
            shakeLength = seconds;
            shakeLeft = seconds;
        }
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

    /// <summary>Throws the player up off something springy, higher while jump is held.</summary>
    public void Bounce()
    {
        float speed = Jump?.IsPressed() == true ? springHeld : spring;
        Velocity = new Vector2(Velocity.X, -speed);
    }

    /// <summary>Changes how the character looks.</summary>
    /// <param name="sheet">An animation sheet laid out as <see cref="PlayerSheet"/> describes.</param>
    /// <param name="saddled">The same character seated, or null to keep the seated look as it is.</param>
    /// <param name="held">The weapon the sheet shows.</param>
    public void Wear(Texture2D sheet, Texture2D? saddled = null, Weapon held = Weapon.Sword)
    {
        changing = null;
        onFoot = sheet;
        riding = saddled ?? riding;
        Shown = held;
        ShowMount(0);
    }

    /// <summary>
    /// Changes how the character looks along with the weapon carried: the old one is put away first, and the new one
    /// taken out. A weapon already put away is simply replaced.
    /// </summary>
    /// <param name="sheet">An animation sheet laid out as <see cref="PlayerSheet"/> describes.</param>
    /// <param name="saddled">The same character seated.</param>
    /// <param name="held">The weapon the sheet shows.</param>
    public void Exchange(Texture2D sheet, Texture2D saddled, Weapon held)
    {
        changing = (sheet, saddled, held);
        Combat?.Exchange();
        Rearm();
    }

    /// <summary>Changes what draws the character taking aim.</summary>
    /// <param name="pictures">The pictures, or null without a bow.</param>
    public void Arm(IArcher? pictures) => archer = pictures;

    /// <summary>Makes a still copy of the figure as it looks now.</summary>
    /// <returns>The copy, placed where the player is.</returns>
    public Sprite2D Silhouette()
        => new() { Texture = sprite.Texture, Hframes = sprite.Hframes, Vframes = sprite.Vframes, Frame = sprite.Frame, FlipH = sprite.FlipH, Centered = false, Offset = sprite.Offset, Position = Position };

    /// <summary>Gets the sheet of a mount, once loaded.</summary>
    /// <param name="kind">Which mount.</param>
    /// <returns>The sheet, or null.</returns>
    public Texture2D? MountTexture(MountKind kind) => mountArt.GetValueOrDefault(kind);

    /// <summary>Brings the picture up to date with whether the player is mounted, without waiting for a step.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    public void ShowMount(double delta = 0)
    {
        bool mounted = Mounted;
        sprite.Texture = mounted && riding is not null ? riding : onFoot;
        steed.Visible = mounted;
        Vector2 standing = -PlayerSheet.Feet;
        if (!mounted)
        {
            sprite.Offset = standing;
            return;
        }

        IMount mount = Mount!;
        int frame = MountAnimator?.Update(Math.Abs(Velocity.X), IsOnFloor(), mount.AttackProgress, delta) ?? 0;
        steed.Texture = mountArt.GetValueOrDefault(mount.Kind);
        steed.Frame = frame;
        steed.FlipH = !FacingRight;

        // The rider's waist goes on the saddle of the frame being shown, mirrored when facing left.
        Vector2I saddle = MountAnchors.Of(mount.Kind)[frame];
        float across = saddle.X - MountSheet.Feet.X;
        float up = saddle.Y - MountSheet.Feet.Y;
        sprite.Offset = standing + new Vector2(FacingRight ? across : -across, up + (PlayerSheet.CellHeight - PlayerSheet.WaistLine) + PlayerSheet.RiderRise + 1);
    }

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
        stopLeft = 0;
        shakeLeft = 0;
        lookAhead = 0;
        remembered = default;
        Frozen = false;
        Slick = false;
        Bogged = false;
        Lifted = false;
        Gliding = false;
        Heading = 0;
        Motor?.Reset();
        ResetPhysicsInterpolation();
        camera.Offset = Vector2.Zero;
        camera.ResetSmoothing();
        camera.ResetPhysicsInterpolation();
    }

    // The new weapon is worn once the old one is out of sight, or once whatever was putting it away was cut short.
    private void Rearm()
    {
        if (changing is (Texture2D next, Texture2D saddled, Weapon held) && (Combat is not { Sheathed: false, Switching: true }))
        {
            Wear(next, saddled, held);
        }
    }

    // Whole pixels, so that a shake never puts the world between them.
    private void Frame()
    {
        Vector2 jolt = Vector2.Zero;
        if (shakeLeft > 0)
        {
            float reach = Mathf.Ceil(shakeSize * (float)(shakeLeft / shakeLength));
            jolt = (shakeStep++ % 4) switch
            {
                0 => new Vector2(reach, 0),
                1 => new Vector2(-reach, 1),
                2 => new Vector2(0, -reach),
                _ => new Vector2(-1, reach),
            };
        }

        camera.Offset = new Vector2(lookAhead, 0) + jolt;
    }

    private async Task Load(MountKind kind, IAsset<Texture2D>? asset)
    {
        if (asset is not null)
        {
            mountArt[kind] = await asset.Load();
        }
    }

    // Straight above or below, the way already faced is kept.
    private bool Beside(Vector2 point) => Math.Abs(point.X - Position.X) < 2 ? FacingRight : point.X > Position.X;

    // Where the pointer is from where the bow would turn, as seen by someone facing the way it will be aimed.
    private Vector2? AimAt()
    {
        if (Pointer?.Locate(this) is not Vector2 point)
        {
            return null;
        }

        bool right = Mounted ? FacingRight : Beside(point);
        Vector2 from = point - Position - Seat - BowAim.Pivot(right, Mounted);
        return new Vector2(right ? from.X : -from.X, -from.Y);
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
            AimAt = AimAt(),
            MountAttackPressed = MountAttack?.IsJustPressed() == true,
            UsePressed = UseItem?.IsJustPressed() == true,
            DodgePressed = Dodge?.IsJustPressed() == true,
            SheathePressed = Sheathe?.IsJustPressed() == true,

            // With no key or button to spare on a gamepad, the second move held and the special pressed ask for it too.
            ArtPressed = Art?.IsJustPressed() == true || (Secondary?.IsPressed() == true && Special?.IsJustPressed() == true),
        };

    private void Tint(double delta)
    {
        clock += delta;
        bool blink = Combat?.Shielded == true && (int)(clock * 14) % 2 == 0;
        float strength = Concealed ? 0.7f : 1;
        sprite.SelfModulate = blink ? new Color(1.6f, 0.6f, 0.6f, strength) : new Color(1, 1, 1, strength);
        steed.SelfModulate = sprite.SelfModulate;
        feathers.Visible = Gliding;
        if (Gliding)
        {
            feathers.QueueRedraw();
        }

        if (webbing.Visible != Webbed || webbing.Size != Caught)
        {
            webbing.Visible = Webbed;
            webbing.Size = Caught;
            webbing.QueueRedraw();
        }
    }
}
