namespace Markwardt.PixelSidescroller;

/// <summary>
/// The playable scene: moves the player between locations through their doors and brings them back after a fall.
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
    private Door? entering;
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

        await Load(Location.Cottage, CottageScene);
        await Load(Location.Tavern, TavernScene);
        await Load(Location.Cave, CaveScene);
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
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
