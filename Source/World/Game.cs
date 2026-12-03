namespace Markwardt.PixelSidescroller;

/// <summary>
/// The playable scene: moves the player between locations through their doors, brings them back after a fall and
/// dresses them as they choose.
/// Locations stay loaded once visited, so they are as the player left them.
/// </summary>
internal sealed partial class Game : Node2D
{
    private readonly Dictionary<Location, Level> levels = new();
    private Level level = null!;
    private Player player = null!;
    private CanvasItem background = null!;
    private ColorRect shade = null!;
    private Label prompt = null!;
    private CustomizeScreen customize = null!;
    private Door? entering;
    private Appearance appearance = new();
    private Texture2D? sheet;
    private int dressings;
    private bool resuming;
    private Vector2 respawnPoint;
    private float previousX;

    /// <summary>Gets or sets the cottage's scene.</summary>
    [Inject(SceneKeys.Cottage)]
    public IAsset<PackedScene>? CottageScene { get; set; }

    /// <summary>Gets or sets the tavern's scene.</summary>
    [Inject(SceneKeys.Tavern)]
    public IAsset<PackedScene>? TavernScene { get; set; }

    /// <summary>Gets or sets the cave's scene.</summary>
    [Inject(SceneKeys.Cave)]
    public IAsset<PackedScene>? CaveScene { get; set; }

    /// <summary>Gets or sets the input that uses a door.</summary>
    [Inject(ActionKeys.Interact)]
    public IInput? Interact { get; set; }

    /// <summary>Gets or sets the fade shown while going through a door.</summary>
    [Inject]
    public IFade? Fade { get; set; }

    /// <summary>Gets or sets the input that opens the customization screen.</summary>
    [Inject(ActionKeys.Customize)]
    public IInput? Customize { get; set; }

    /// <summary>Gets or sets where the player's appearance is kept.</summary>
    [Inject]
    public IAppearanceStore? Store { get; set; }

    /// <summary>Gets or sets what turns an appearance into the player's art.</summary>
    [Inject]
    public IOutfitter? Outfitter { get; set; }

    /// <summary>Gets the location the player is in.</summary>
    public Level Level => level;

    /// <inheritdoc />
    public override async void _Ready()
    {
        level = GetNode<Level>("Level");
        levels[Location.Village] = level;
        player = GetNode<Player>("Player");
        background = GetNode<CanvasItem>("Background");
        shade = GetNode<ColorRect>("Hud/Shade");
        prompt = GetNode<Label>("Hud/Prompt");
        respawnPoint = level.SpawnPoint;
        previousX = respawnPoint.X;
        player.LimitCamera(level.Size);
        player.Respawn(respawnPoint);
        customize = GetNode<CustomizeScreen>("Hud/Customize");
        customize.Changed += OnAppearanceChanged;
        customize.Closed += OnCustomizeClosed;

        if (Store is not null)
        {
            appearance = await Store.Load();
        }

        await Dress();
        await Load(Location.Cottage, CottageScene);
        await Load(Location.Tavern, TavernScene);
        await Load(Location.Cave, CaveScene);
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (customize.Visible)
        {
            return;
        }

        // One step late, so the press that closed the screen is not also read as a jump or a swing.
        if (resuming)
        {
            resuming = false;
            player.SetPhysicsProcess(true);
            return;
        }

        if (Fade is { Running: true })
        {
            AdvanceFade(Fade, delta);
            return;
        }

        respawnPoint = level.Checkpoint(previousX, player.Position.X, respawnPoint);
        previousX = player.Position.X;
        if (player.Position.Y > level.KillHeight)
        {
            player.Respawn(respawnPoint);
            previousX = respawnPoint.X;
        }

        UseDoors();
        if (Fade is not { Running: true } && player.IsOnFloor() && Customize?.IsJustPressed() == true)
        {
            OpenCustomization();
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        foreach (Level other in levels.Values.Where(other => other.GetParent() is null))
        {
            other.Free();
        }

        levels.Clear();
    }

    private async Task Load(Location location, IAsset<PackedScene>? scene)
    {
        if (scene is null)
        {
            return;
        }

        PackedScene packed = await scene.Load();
        if (IsInstanceValid(this) && IsInsideTree())
        {
            levels[location] = packed.Instantiate<Level>();
        }
    }

    private void OpenCustomization()
    {
        player.Velocity = Vector2.Zero;
        player.SetPhysicsProcess(false);
        prompt.Visible = false;
        customize.Open(appearance);
        if (sheet is not null)
        {
            customize.Preview(sheet);
        }
    }

    private async void OnAppearanceChanged(Appearance chosen)
    {
        appearance = chosen;
        await Dress();
    }

    private async void OnCustomizeClosed()
    {
        resuming = true;
        if (Store is not null)
        {
            await Store.Save(appearance);
        }
    }

    private async Task Dress()
    {
        if (Outfitter is null)
        {
            return;
        }

        // Choices can change faster than art loads; only the latest one is worn.
        int dressing = ++dressings;
        Texture2D dressed = await Outfitter.Dress(appearance);
        if (dressing == dressings && IsInstanceValid(this) && IsInsideTree())
        {
            sheet = dressed;
            player.Wear(dressed);
            customize.Preview(dressed);
        }
    }

    private void UseDoors()
    {
        Door? door = player.IsOnFloor() ? level.DoorAt(player.Position) : null;
        bool usable = door is not null && levels.ContainsKey(door.Destination) && Fade is not null;
        prompt.Visible = usable;
        if (!usable)
        {
            return;
        }

        prompt.Text = $"E: {door!.Prompt}";
        if (Interact?.IsJustPressed() == true)
        {
            entering = door;
            prompt.Visible = false;
            player.SetPhysicsProcess(false);
            Fade!.Start();
        }
    }

    private void AdvanceFade(IFade fade, double delta)
    {
        if (fade.Advance(delta) && entering is not null)
        {
            Enter(entering);
            entering = null;
        }

        shade.Color = new Color(0, 0, 0, fade.Opacity);
        if (!fade.Running)
        {
            player.SetPhysicsProcess(true);
        }
    }

    private void Enter(Door door)
    {
        Level next = levels[door.Destination];
        RemoveChild(level);
        AddChild(next);
        MoveChild(next, background.GetIndex() + 1);
        level = next;
        level.ResetPhysicsInterpolation();
        background.Visible = level.Outdoors;
        respawnPoint = level.Door(door.DestinationDoor).Position;
        previousX = respawnPoint.X;
        player.LimitCamera(level.Size);
        player.Respawn(respawnPoint);
    }
}
