namespace Markwardt.PixelSidescroller;

/// <summary>
/// The playable scene: moves the player between locations through their doors, lets them talk to characters, brings
/// them back after a fall and dresses them as they choose.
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
    private DialogueBox dialogue = null!;
    private CanvasItem controls = null!;
    private DialogueScript? script;
    private Npc? listener;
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

    /// <summary>Gets or sets the input that uses a door or starts talking.</summary>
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

    /// <summary>Gets or sets where the characters' dialogue is read from.</summary>
    [Inject]
    public IDialogueLibrary? Dialogue { get; set; }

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
        dialogue = GetNode<DialogueBox>("Hud/Dialogue");
        dialogue.Closed += OnDialogueClosed;
        controls = GetNode<CanvasItem>("Hud/Controls");

        if (Dialogue is not null)
        {
            script = await Dialogue.Load();
        }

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
        if (customize.Visible || dialogue.Visible)
        {
            return;
        }

        // One step late, so the press that closed a screen is not also read as a jump or a swing.
        if (resuming)
        {
            resuming = false;
            player.Held = false;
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

        Offer();
        if (Fade is not { Running: true } && !dialogue.Visible && player.IsOnFloor() && Customize?.IsJustPressed() == true)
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

    // A doorway wins over a character standing in it, so that nobody can block a door by walking past.
    private void Offer()
    {
        bool standing = player.IsOnFloor();
        Door? door = standing ? level.DoorAt(player.Position) : null;
        if (door is not null && levels.ContainsKey(door.Destination) && Fade is not null)
        {
            OfferDoor(door, Fade);
            return;
        }

        Npc? npc = standing ? level.NpcAt(player.Position) : null;
        DialogueSpeaker? speaker = null;
        if (npc is not null)
        {
            script?.Characters.TryGetValue(npc.Character, out speaker);
        }

        prompt.Visible = speaker is not null;
        if (npc is null || speaker is null)
        {
            return;
        }

        prompt.Text = $"E: Talk to {speaker.Name}";
        if (Interact?.IsJustPressed() == true)
        {
            Talk(npc, speaker);
        }
    }

    private void OfferDoor(Door door, IFade fade)
    {
        prompt.Visible = true;
        prompt.Text = $"E: {door.Prompt}";
        if (Interact?.IsJustPressed() == true)
        {
            entering = door;
            prompt.Visible = false;
            player.SetPhysicsProcess(false);
            fade.Start();
        }
    }

    private async void Talk(Npc npc, DialogueSpeaker speaker)
    {
        listener = npc;
        player.Held = true;
        player.StopAndFace(npc.Position.X);
        npc.Attend(player.Position.X);
        prompt.Visible = false;
        controls.Visible = false;
        dialogue.Open(npc.Character, speaker);

        // Nobody chats with a blade pointed at them: the weapon is put away until the conversation ends.
        if (Outfitter is not null && appearance.Weapon != Weapon.None)
        {
            Texture2D unarmed = await Outfitter.Dress(appearance with { Weapon = Weapon.None });
            if (IsInstanceValid(this) && listener == npc)
            {
                player.Wear(unarmed);
            }
        }
    }

    private void OnDialogueClosed()
    {
        resuming = true;
        controls.Visible = true;
        listener?.Dismiss();
        listener = null;
        if (sheet is not null)
        {
            player.Wear(sheet);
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
