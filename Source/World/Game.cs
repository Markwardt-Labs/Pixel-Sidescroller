namespace Markwardt.PixelSidescroller;

/// <summary>
/// The playable scene: moves the player between locations through their doors, lets them talk to characters and
/// change how they fight and look, and brings them back after a fall or a defeat.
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
    private Battlefield battlefield = null!;
    private CombatHud hud = null!;
    private Label fallenNotice = null!;
    private PlayStyle style;
    private bool dying;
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

    /// <summary>Gets or sets the ruins' scene.</summary>
    [Inject(SceneKeys.Wilds)]
    public IAsset<PackedScene>? WildsScene { get; set; }

    /// <summary>Gets or sets the player's health, stamina and mana.</summary>
    [Inject]
    public IVitals? Vitals { get; set; }

    /// <summary>Gets or sets the input that chooses the warrior.</summary>
    [Inject(ActionKeys.StyleWarrior)]
    public IInput? StyleWarrior { get; set; }

    /// <summary>Gets or sets the input that chooses the mage.</summary>
    [Inject(ActionKeys.StyleMage)]
    public IInput? StyleMage { get; set; }

    /// <summary>Gets or sets the input that chooses the ranger.</summary>
    [Inject(ActionKeys.StyleRanger)]
    public IInput? StyleRanger { get; set; }

    /// <summary>Gets or sets the input that chooses the rogue.</summary>
    [Inject(ActionKeys.StyleRogue)]
    public IInput? StyleRogue { get; set; }

    /// <summary>Gets or sets the input that changes to the next style.</summary>
    [Inject(ActionKeys.StyleNext)]
    public IInput? StyleNext { get; set; }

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
        battlefield = GetNode<Battlefield>("Battlefield");
        battlefield.PlayerFell += OnPlayerFell;
        hud = GetNode<CombatHud>("Hud/Combat");
        fallenNotice = GetNode<Label>("Hud/Fallen");
        battlefield.Enter(level, player);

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
        await Load(Location.Wilds, WildsScene);
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        bool screened = customize.Visible || dialogue.Visible;
        battlefield.Paused = screened || resuming || Fade?.Running == true;
        hud.Visible = !screened;
        hud.Refresh(style, player.Combat);
        if (screened)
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

        // Nothing else can be done mid-swing or while defeated.
        if (player.Combat?.Busy == true)
        {
            prompt.Visible = false;
            return;
        }

        ChooseStyle();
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

    private async void OpenCustomization()
    {
        player.Velocity = Vector2.Zero;
        player.SetPhysicsProcess(false);
        prompt.Visible = false;
        customize.Open(appearance);
        await Dress();
    }

    private void ChooseStyle()
    {
        PlayStyle? chosen = StyleWarrior?.IsJustPressed() == true ? PlayStyle.Warrior
            : StyleMage?.IsJustPressed() == true ? PlayStyle.Mage
            : StyleRanger?.IsJustPressed() == true ? PlayStyle.Ranger
            : StyleRogue?.IsJustPressed() == true ? PlayStyle.Rogue
            : StyleNext?.IsJustPressed() == true ? (PlayStyle)(((int)style + 1) % Enum.GetValues<PlayStyle>().Length)
            : null;
        if (chosen is PlayStyle next && next != style)
        {
            SetStyle(next);
        }
    }

    private async void SetStyle(PlayStyle next)
    {
        style = next;
        player.Style = next;
        await Dress();
    }

    private Weapon Held()
        => style switch
        {
            PlayStyle.Mage => Weapon.Staff,
            PlayStyle.Ranger => Weapon.Bow,
            PlayStyle.Rogue => Weapon.Dagger,
            _ => appearance.Weapon,
        };

    private void OnPlayerFell()
    {
        if (Fade is { Running: false })
        {
            dying = true;
            entering = null;
            prompt.Visible = false;
            Fade.Start();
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
        player.Weapon = appearance.Weapon;
        Texture2D dressed = await Outfitter.Dress(appearance with { Weapon = Held() });

        // The customization screen shows the melee weapon being chosen, whatever the style in use carries.
        Texture2D portrait = customize.Visible && Held() != appearance.Weapon ? await Outfitter.Dress(appearance) : dressed;
        if (dressing == dressings && IsInstanceValid(this) && IsInsideTree())
        {
            sheet = dressed;
            player.Wear(dressed);
            customize.Preview(portrait);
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
        if (Outfitter is not null && Held() != Weapon.None)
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
        if (fade.Advance(delta))
        {
            if (dying)
            {
                Revive();
            }
            else if (entering is not null)
            {
                Enter(entering);
                entering = null;
            }
        }

        shade.Color = new Color(0, 0, 0, fade.Opacity);
        fallenNotice.Visible = dying && fade.Running;
        if (!fade.Running)
        {
            player.Held = false;
            dying = false;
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
        battlefield.Enter(level, player);

        // Anywhere without enemies is a place to rest.
        if (!level.Hostile)
        {
            Vitals?.Restore();
            player.Combat?.Reset();
        }
    }

    private void Revive()
    {
        Vitals?.Restore();
        player.Combat?.Reset();
        player.Held = true;
        player.Respawn(respawnPoint);
        previousX = respawnPoint.X;
        battlefield.Enter(level, player);
    }
}
