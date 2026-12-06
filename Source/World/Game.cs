namespace Markwardt.PixelSidescroller;

/// <summary>
/// The playable scene: moves the player between locations through their doors, lets them talk to characters, ride,
/// gather, forge and brew, and change how they fight and look, and brings them back after a fall or a defeat.
/// Locations stay loaded once visited, so they are as the player left them.
/// </summary>
internal sealed partial class Game : Node2D
{
    private readonly Dictionary<Location, Level> levels = new();
    private Level level = null!;
    private Player player = null!;
    private CanvasItem background = null!;
    private readonly Color nightfall = new(0.34f, 0.39f, 0.66f);
    private readonly Color deepSky = new(0.5f, 0.42f, 0.62f);
    private readonly Color mireHaze = new(0.8f, 0.9f, 0.72f);
    private readonly double blessingSeconds = 150;
    private CanvasModulate shadow = null!;
    private Ambience fireflies = null!;
    private CanvasItem sky = null!;
    private CanvasItem stars = null!;
    private CanvasItem clouds = null!;
    private bool? wasDark;
    private ColorRect shade = null!;
    private PromptBanner prompt = null!;
    private Hound hound = null!;
    private Level? houndLevel;
    private double growlWait;
    private readonly float noseRange = 130;
    private readonly float noseLoses = 170;
    private readonly float growlRange = 96;
    private readonly double growlEvery = 3;
    private readonly float sight = 320;
    private DialogueBox dialogue = null!;
    private DialogueScript? script;
    private Npc? listener;
    private Door? entering;
    private Battlefield battlefield = null!;
    private CombatHud hud = null!;
    private CanvasItem fallenNotice = null!;
    private PauseScreen pauseMenu = null!;
    private Sprite2D waitingMount = null!;
    private MenuScreen menus = null!;
    private TabScreen tabs = null!;
    private Texture2D? portrait;
    private int savedRevision;
    private Level? waitingLevel;
    private Vector2 waitingAt;
    private bool wasMounted;
    private string notice = string.Empty;
    private double noticeLeft;
    private double clock;
    private bool dying;
    private Appearance appearance = new();
    private Weapon shownWeapon;
    private bool stowedForNow;
    private int dressings;
    private bool resuming;
    private bool restyled;
    private Vector2 respawnPoint;
    private float previousX;
    private readonly HashSet<string> reportable = [];
    private readonly Dictionary<Faction, string> stances = [];
    private Faction? sworn;
    private readonly HashSet<int> manned = [];
    private IReadOnlyList<QuestLine> trackedQuests = [];
    private bool questsSeen;
    private int? seenLevel;
    private string? levelWord;
    private readonly float poisonPerSecond = 3;
    private readonly double poisonSeconds = 4;
    private readonly double webSeconds = 3.5;
    private Quest? rewarded;
    private string? taught;
    private readonly Color bountyColor = new(1, 0.85f, 0.35f);
    private Location location;
    private readonly double autosaveSeconds = 15;
    private Campaign? campaign;
    private bool loading;
    private bool leaving;
    private double sinceSaved;
    private Vector2 lastStood;
    private Vector2 savedCheckpoint;
    private CoopSync sync = null!;
    private Ambience rain = null!;
    private Ambience snow = null!;
    private Ambience ashfall = null!;
    private bool frostbitten;
    private readonly float frostbitePerSecond = 2;
    private readonly float frostbiteHaste = 0.4f;
    private readonly int championsFrom = 3;
    private readonly int championPurse = 3;
    private readonly Color lore = new(0.8f, 0.7f, 1);

    private readonly float snowballChill = 0.22f;
    private readonly float flurry = 0.45f;
    private FishingLine line = null!;
    private FishingSpot? fishing;
    private Vector2 fishingFrom;
    private float fishingHealth;
    private string fishingWord = string.Empty;
    private double fishingWordLeft;
    private float promptTop;
    private readonly double prizeSeconds = 5;
    private TrialState trialSeen;
    private Location trialPlace;

    // The area a crossing of the wilderness set out from, while one is under way.
    private Location? origin;

    /// <summary>Gets or sets the cottage's scene.</summary>
    [Inject(SceneKeys.Cottage)]
    public IAsset<PackedScene>? CottageScene { get; set; }

    /// <summary>Gets or sets the tavern's scene.</summary>
    [Inject(SceneKeys.Tavern)]
    public IAsset<PackedScene>? TavernScene { get; set; }

    /// <summary>Gets or sets the cave's scene.</summary>
    [Inject(SceneKeys.Cave)]
    public IAsset<PackedScene>? CaveScene { get; set; }

    /// <summary>Gets or sets the snowbound pass's scene.</summary>
    [Inject(SceneKeys.Frostfell)]
    public IAsset<PackedScene>? FrostfellScene { get; set; }

    /// <summary>Gets or sets the marsh's scene.</summary>
    [Inject(SceneKeys.Mirefen)]
    public IAsset<PackedScene>? MirefenScene { get; set; }

    /// <summary>Gets or sets the Ashlands scene.</summary>
    [Inject(SceneKeys.Ashlands)]
    public IAsset<PackedScene>? AshlandsScene { get; set; }

    /// <summary>Gets or sets the scene of the Old Workings.</summary>
    [Inject(SceneKeys.Workings)]
    public IAsset<PackedScene>? WorkingsScene { get; set; }

    /// <summary>Gets or sets the scene of the garrison.</summary>
    [Inject(SceneKeys.Garrison)]
    public IAsset<PackedScene>? GarrisonScene { get; set; }

    /// <summary>Gets or sets the scene of the exchange.</summary>
    [Inject(SceneKeys.Exchange)]
    public IAsset<PackedScene>? ExchangeScene { get; set; }

    /// <summary>Gets or sets the scene of the kiln.</summary>
    [Inject(SceneKeys.Kiln)]
    public IAsset<PackedScene>? KilnScene { get; set; }

    /// <summary>Gets or sets the scene of the orrery.</summary>
    [Inject(SceneKeys.Orrery)]
    public IAsset<PackedScene>? OrreryScene { get; set; }

    /// <summary>Gets or sets the scene of the belfry.</summary>
    [Inject(SceneKeys.Belfry)]
    public IAsset<PackedScene>? BelfryScene { get; set; }

    /// <summary>Gets or sets the Icefall scene.</summary>
    [Inject(SceneKeys.Icefall)]
    public IAsset<PackedScene>? IcefallScene { get; set; }

    /// <summary>Gets or sets the coast scene.</summary>
    [Inject(SceneKeys.Coast)]
    public IAsset<PackedScene>? CoastScene { get; set; }

    /// <summary>Gets or sets the Glasslands scene.</summary>
    [Inject(SceneKeys.Glasslands)]
    public IAsset<PackedScene>? GlasslandsScene { get; set; }

    /// <summary>Gets or sets the scene of the Icefall's longhouse.</summary>
    [Inject(SceneKeys.Longhouse)]
    public IAsset<PackedScene>? LonghouseScene { get; set; }

    /// <summary>Gets or sets the scene of the coast's lighthouse.</summary>
    [Inject(SceneKeys.Lighthouse)]
    public IAsset<PackedScene>? LighthouseScene { get; set; }

    /// <summary>Gets or sets the scene of the Glasslands' glassworks.</summary>
    [Inject(SceneKeys.Glassworks)]
    public IAsset<PackedScene>? GlassworksScene { get; set; }

    /// <summary>Gets or sets the rules of the Old Workings.</summary>
    [Inject]
    public IDelve? Delve { get; set; }

    /// <summary>Gets or sets the choices made and the factions' regard.</summary>
    [Inject]
    public IStory? Story { get; set; }

    /// <summary>Gets or sets what a boon stone offers.</summary>
    [Inject]
    public IDelveMenu? DelveMenu { get; set; }

    /// <summary>Gets or sets the tower's scene.</summary>
    [Inject(SceneKeys.Spire)]
    public IAsset<PackedScene>? SpireScene { get; set; }

    /// <summary>Gets or sets which areas there are and which are connected.</summary>
    [Inject]
    public IAreaNetwork Network { get; set; } = new AreaNetwork();

    /// <summary>Gets or sets which area each place belongs to.</summary>
    [Inject]
    public IWorldGeography Geography { get; set; } = new WorldGeography(new IsometricGrid(), new MapNoise());

    /// <summary>Gets or sets what generates the wilderness between areas.</summary>
    [Inject]
    public IWildernessBuilder? Wilderness { get; set; }

    /// <summary>Gets or sets the village's scene, which the wilderness beside it takes after.</summary>
    [Inject(SceneKeys.Village)]
    public IAsset<PackedScene>? VillageScene { get; set; }

    /// <summary>Gets or sets the pit under the tavern.</summary>
    [Inject(SceneKeys.Pit)]
    public IAsset<PackedScene>? PitScene { get; set; }

    /// <summary>Gets or sets how the cold works into the player. Without it nowhere is cold.</summary>
    [Inject]
    public IExposure? Exposure { get; set; }

    /// <summary>Gets or sets the input that uses a door or starts talking.</summary>
    [Inject(ActionKeys.Interact)]
    public IInput? Interact { get; set; }

    /// <summary>Gets or sets the fade shown while going through a door.</summary>
    [Inject]
    public IFade? Fade { get; set; }

    /// <summary>Gets or sets the input that opens the wardrobe.</summary>
    [Inject(ActionKeys.Customize)]
    public IInput? Customize { get; set; }

    /// <summary>Gets or sets where campaigns are saved. Without it nothing is saved.</summary>
    [Inject]
    public ICampaignStore? Campaigns { get; set; }

    /// <summary>Gets or sets which campaign was chosen to be played.</summary>
    [Inject]
    public ICampaignSession? Session { get; set; }

    /// <summary>Gets or sets the connection of a shared game.</summary>
    [Inject]
    public ICoopSession? Coop { get; set; }

    /// <summary>Gets or sets who has been talked to.</summary>
    [Inject]
    public IConversation? Talks { get; set; }

    /// <summary>Gets or sets the game's window.</summary>
    [Inject]
    public IGameWindow? View { get; set; }

    /// <summary>Gets or sets the main menu's scene.</summary>
    [Inject(SceneKeys.MainMenu)]
    public ISceneAsset? MenuScene { get; set; }

    /// <summary>Gets or sets what turns an appearance into the player's art.</summary>
    [Inject]
    public IOutfitter? Outfitter { get; set; }

    /// <summary>Gets or sets where the characters' dialogue is read from.</summary>
    [Inject]
    public IDialogueLibrary? Dialogue { get; set; }

    /// <summary>Gets or sets the ruins' scene.</summary>
    [Inject(SceneKeys.Wilds)]
    public IAsset<PackedScene>? WildsScene { get; set; }

    /// <summary>Gets or sets the crypt's scene.</summary>
    [Inject(SceneKeys.Barrow)]
    public IAsset<PackedScene>? BarrowScene { get; set; }

    /// <summary>Gets or sets the player's health, stamina and mana.</summary>
    [Inject]
    public IVitals? Vitals { get; set; }

    /// <summary>Gets or sets the input that calls the mount, or gets off it.</summary>
    [Inject(ActionKeys.Ride)]
    public IInput? Ride { get; set; }

    /// <summary>Gets or sets the player's mount.</summary>
    [Inject]
    public IMount? Mount { get; set; }

    /// <summary>Gets or sets where the items and recipes are read from.</summary>
    [Inject]
    public IRecipeLibrary? Recipes { get; set; }

    /// <summary>Gets or sets the rules of forging, brewing and using things.</summary>
    [Inject]
    public IWorkshop? Workshop { get; set; }

    /// <summary>Gets or sets what the player carries.</summary>
    [Inject]
    public ISatchel? Satchel { get; set; }

    /// <summary>Gets or sets the potion effects running.</summary>
    [Inject]
    public IBuffs? Buffs { get; set; }

    /// <summary>Gets or sets the anvil's menu.</summary>
    [Inject]
    public IForgeMenu? ForgeMenu { get; set; }

    /// <summary>Gets or sets the cauldron's menu.</summary>
    [Inject]
    public IAlchemyMenu? AlchemyMenu { get; set; }

    /// <summary>Gets or sets the inventory's list.</summary>
    [Inject]
    public ISatchelMenu? SatchelMenu { get; set; }

    /// <summary>Gets or sets the recipes' list.</summary>
    [Inject]
    public IRecipesMenu? RecipesMenu { get; set; }

    /// <summary>Gets or sets what tells of the character.</summary>
    [Inject]
    public ICharacterSheet? CharacterSheet { get; set; }

    /// <summary>Gets or sets the market stall's menu.</summary>
    [Inject]
    public IShopMenu? ShopMenu { get; set; }

    /// <summary>Gets or sets the charms owned and worn.</summary>
    [Inject]
    public ICharms? Charms { get; set; }

    /// <summary>Gets or sets the rules of the bounty board.</summary>
    [Inject]
    public IBountyBoard? Bounties { get; set; }

    /// <summary>Gets or sets the bounty board's menu.</summary>
    [Inject]
    public IBountyMenu? BountyMenu { get; set; }

    /// <summary>Gets or sets the rules of the garden beds.</summary>
    [Inject]
    public IGarden? Garden { get; set; }

    /// <summary>Gets or sets the menu of what to plant.</summary>
    [Inject]
    public IGardenMenu? GardenMenu { get; set; }

    /// <summary>Gets or sets the pit's trials and the record at them.</summary>
    [Inject]
    public ITrials? Trials { get; set; }

    /// <summary>Gets or sets the menu of the pit's gong.</summary>
    [Inject]
    public ITrialMenu? TrialMenu { get; set; }

    /// <summary>Gets or sets the record of what has been felled.</summary>
    [Inject]
    public IBestiary? Bestiary { get; set; }

    /// <summary>Gets or sets the page that lists it.</summary>
    [Inject]
    public IBestiaryMenu? BestiaryMenu { get; set; }

    /// <summary>Gets or sets the gear owned and equipped.</summary>
    [Inject]
    public IEquipment? Equipment { get; set; }

    /// <summary>Gets or sets the list of gear owned, where it is equipped.</summary>
    [Inject]
    public IGearMenu? GearMenu { get; set; }

    /// <summary>Gets or sets the input that opens the inventory.</summary>
    [Inject(ActionKeys.Satchel)]
    public IInput? OpenSatchel { get; set; }

    /// <summary>Gets or sets the input that opens the tabbed screens on the tab last shown.</summary>
    [Inject(ActionKeys.Screens)]
    public IInput? OpenScreens { get; set; }

    /// <summary>Gets or sets the input that opens the journal.</summary>
    [Inject(ActionKeys.Journal)]
    public IInput? OpenJournal { get; set; }

    /// <summary>Gets or sets the input that opens the map.</summary>
    [Inject(ActionKeys.Map)]
    public IInput? OpenMap { get; set; }

    /// <summary>Gets or sets the input that puts the next item at hand.</summary>
    [Inject(ActionKeys.NextItem)]
    public IInput? NextItem { get; set; }

    /// <summary>Gets or sets where sound effects are asked for.</summary>
    [Inject]
    public ISounds? Sounds { get; set; }

    /// <summary>Gets or sets where music is asked for.</summary>
    [Inject]
    public ISoundtrack? Soundtrack { get; set; }

    /// <summary>Gets or sets how loud the sound effects and the music are.</summary>
    [Inject]
    public ILoudness? Loudness { get; set; }

    /// <summary>Gets or sets where the quests are read from.</summary>
    [Inject]
    public IQuestLibrary? QuestLibrary { get; set; }

    /// <summary>Gets or sets the rules of the quests.</summary>
    [Inject]
    public IQuestLog? Quests { get; set; }

    /// <summary>Gets or sets the journal's menu.</summary>
    [Inject]
    public IJournalMenu? JournalMenu { get; set; }

    /// <summary>Gets or sets the input that pauses the game.</summary>
    [Inject(ActionKeys.Pause)]
    public IInput? Pause { get; set; }

    /// <summary>Gets or sets what experience adds up to.</summary>
    [Inject]
    public IProgression? Progression { get; set; }

    /// <summary>Gets or sets the trait trees.</summary>
    [Inject]
    public ITraits? Traits { get; set; }

    /// <summary>Gets or sets the input that opens the traits.</summary>
    [Inject(ActionKeys.Traits)]
    public IInput? OpenTraits { get; set; }

    /// <summary>Gets or sets the rules of fishing.</summary>
    [Inject]
    public IAngler? Angler { get; set; }

    /// <summary>Gets or sets the weather. Without it the sky stays clear.</summary>
    [Inject]
    public IWeather? Weather { get; set; }

    /// <summary>Gets or sets the turn of day and night.</summary>
    [Inject]
    public IDaylight? Daylight { get; set; }

    /// <summary>Gets the location the player is in.</summary>
    public Level Level => level;

    private bool Freezing => level.ColdAt(player.Position.X) >= 0.5f;

    // The area whose country is about the player, which in a wilderness is that of the nearer end.
    private Location Country
        => Network.RoadAt(location) is Road road
            ? level.Transition?.Share(player.Position.X) < 0.5f ? road.West : road.East
            : location;

    /// <inheritdoc />
    public override async void _Ready()
    {
        level = GetNode<Level>("Level");
        levels[Location.Village] = level;
        player = GetNode<Player>("Player");
        background = GetNode<CanvasItem>("Background");
        sky = GetNode<CanvasItem>("Background/Sky/Sprite");
        stars = GetNode<CanvasItem>("Background/Stars/Sprite");
        clouds = GetNode<CanvasItem>("Background/Clouds/Sprite");
        shadow = GetNode<CanvasModulate>("Night");
        fireflies = GetNode<Ambience>("Fireflies");
        shade = GetNode<ColorRect>("Hud/Shade");
        prompt = GetNode<PromptBanner>("Hud/Prompt");
        respawnPoint = level.SpawnPoint;
        previousX = respawnPoint.X;
        player.LimitCamera(level.Size);
        player.Respawn(respawnPoint);
        dialogue = GetNode<DialogueBox>("Hud/Dialogue");
        dialogue.Closed += OnDialogueClosed;
        battlefield = GetNode<Battlefield>("Battlefield");
        battlefield.PlayerFell += OnPlayerFell;
        hud = GetNode<CombatHud>("Hud/Combat");
        fallenNotice = GetNode<CanvasItem>("Hud/Fallen");
        pauseMenu = GetNode<PauseScreen>("Hud/Pause");
        pauseMenu.Closed += OnPauseClosed;
        pauseMenu.MainMenuChosen += OnMainMenuChosen;
        pauseMenu.QuitChosen += OnQuitChosen;
        dialogue.Replied += OnReply;
        waitingMount = GetNode<Sprite2D>("WaitingMount");
        hound = GetNode<Hound>("Hound");
        rain = GetNode<Ambience>("Rain");
        snow = GetNode<Ambience>("Snow");
        ashfall = GetNode<Ambience>("Ashfall");
        line = GetNode<FishingLine>("Fishing");
        promptTop = prompt.Position.Y;
        Angler?.Stop();
        menus = GetNode<MenuScreen>("Hud/Menu");
        menus.Closed += OnMenuClosed;
        tabs = GetNode<TabScreen>("Hud/Tabs");
        tabs.Closed += OnTabsClosed;
        tabs.LookChanged += OnAppearanceChanged;
        battlefield.ItemUsed += OnItemUsed;
        battlefield.EnemyDefeated += OnEnemyDefeated;
        battlefield.Poisoned += OnPoisoned;
        battlefield.Webbed += OnWebbed;
        battlefield.Numbed += OnNumbed;
        battlefield.Smashed += OnSmashed;
        battlefield.CoinsCollected += OnCoinsCollected;
        if (TrialMenu is not null)
        {
            TrialMenu.Chosen += OnTrialChosen;
        }

        Muster();
        battlefield.Enter(level, player);
        tabs.Prepare(Chart());
        sync = GetNode<CoopSync>("Coop");
        sync.Bind(player, battlefield, location => levels.GetValueOrDefault(location));
        sync.HoundArt = () => hound.Texture;
        sync.Said += Notice;
        sync.Broke += Spill;
        sync.Ended += OnSharedEnded;
        lastStood = respawnPoint;
        campaign = Campaigns is null ? null : Session?.Current ?? Campaigns.Begin();
        loading = campaign is not null;
        if (loading)
        {
            // Closing the window has to wait for the save, and the village is not to be seen before the saved spot is.
            GetTree().AutoAcceptQuit = false;
            shade.Color = Colors.Black;
            player.SetPhysicsProcess(false);
        }

        if (Dialogue is not null)
        {
            script = await Dialogue.Load();
        }

        if (Recipes is not null && Workshop is not null)
        {
            Workshop.Book = await Recipes.Load();
        }

        if (campaign is not null)
        {
            Satchel?.Restore(campaign.Satchel);
            stances.Clear();
            sworn = Story?.Sworn;
            Clothe(campaign);
            seenLevel = null;
            levelWord = null;
        }

        if (QuestLibrary is not null && Quests is not null)
        {
            Quests.List = await QuestLibrary.Load();
        }

        if (Loudness is not null)
        {
            await Loudness.Load();
        }

        await Dress();
        await Load(Location.Cottage, CottageScene);
        await Load(Location.Tavern, TavernScene);
        await Load(Location.Cave, CaveScene);
        await Load(Location.Wilds, WildsScene);
        await Load(Location.Barrow, BarrowScene);
        await Load(Location.Frostfell, FrostfellScene);
        await Load(Location.Pit, PitScene);
        await Load(Location.Mirefen, MirefenScene);
        await Load(Location.Spire, SpireScene);
        await Load(Location.Ashlands, AshlandsScene);
        await Load(Location.Workings, WorkingsScene);
        await Load(Location.Garrison, GarrisonScene);
        await Load(Location.Exchange, ExchangeScene);
        await Load(Location.Kiln, KilnScene);
        await Load(Location.Orrery, OrreryScene);
        await Load(Location.Belfry, BelfryScene);
        await Load(Location.Icefall, IcefallScene);
        await Load(Location.Coast, CoastScene);
        await Load(Location.Glasslands, GlasslandsScene);
        await Load(Location.Longhouse, LonghouseScene);
        await Load(Location.Lighthouse, LighthouseScene);
        await Load(Location.Glassworks, GlassworksScene);
        await Generate();
        if (campaign is null || !IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        // A joiner arrives by the host, not where their character last was in this world.
        if (Coop is { Role: CoopRole.Guest, Welcome: Welcome welcome })
        {
            SavedPoint arrival = new() { X = welcome.X, Y = welcome.Y };
            campaign = campaign with { Location = (Location)welcome.Location, Origin = null, Position = arrival, Checkpoint = arrival, Riding = false, MountLocation = null, MountPosition = null };
        }

        Resume(campaign);
        loading = false;
        shade.Color = Colors.Transparent;
        player.SetPhysicsProcess(true);

        // At once, so that a campaign just started is there to be continued.
        await SaveGame();
    }

    /// <inheritdoc />
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && campaign is not null)
        {
            Leave(false);
        }
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (loading || leaving)
        {
            battlefield.Paused = true;
            return;
        }

        bool screened = dialogue.Visible || menus.Visible || tabs.Visible || pauseMenu.Visible;
        bool away = screened || resuming || Fade?.Running == true;
        sync.Step(Situation(away), delta);
        if (leaving)
        {
            return;
        }

        // Others do not wait: a shared game goes on while this player is only out of the fight.
        battlefield.Paused = away && !sync.Shared;
        // The water lies along the bottom of the view, behind the display, which someone fishing has no use for.
        hud.Visible = !screened && fishing is null;
        // Where it is cold what falls is snow, which wets nothing and never quite stops. No rain gets through where
        // the country is burning.
        float shower = level.Outdoors ? Weather?.Rain ?? 0 : 0;
        float cold = level.ColdAt(player.Position.X);
        float burnt = level.AshAt(player.Position.X);
        rain.Strength = shower * (1 - Math.Max(cold, burnt));
        ashfall.Strength = burnt;
        ashfall.Blocked = RainStops;
        battlefield.Rainfall = rain.Strength;
        rain.Blocked = RainStops;
        snow.Strength = cold * (flurry + ((1 - flurry) * shower));
        snow.Blocked = RainStops;
        ShowNight();
        hud.Refresh(player.Style, Mount);
        ShowBoss();
        ShowDelve();
        ShowTrial();
        ShowMounts(delta);
        ShowProgress(screened);
        ShowGear();
        ShowBelt();
        ShowChests();
        ShowHound(delta);
        ShowFonts();
        ShowTomes();
        ShowGarden();
        ShowCold(screened);
        ShowQuests();
        ShowStory();
        AutoSave(delta);
        if (screened)
        {
            if (sync.Shared)
            {
                PassTime(delta);
            }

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

        if (fishing is not null)
        {
            PassTime(delta);
            Fish(delta);
            return;
        }

        if (Pause?.IsJustPressed() == true)
        {
            OpenPause();
            return;
        }

        PassTime(delta);

        respawnPoint = level.Checkpoint(previousX, player.Position.X, respawnPoint, player.Position.Y);
        previousX = player.Position.X;
        if (player.Position.Y > level.KillHeight)
        {
            player.Respawn(respawnPoint);
            previousX = respawnPoint.X;
        }

        // Nothing else can be done mid-swing or while defeated, though changing the weapon over holds nothing up.
        if (player.Combat is { Busy: true, Switching: false })
        {
            prompt.Visible = false;
            return;
        }

        ToggleRide();
        Offer();
        bool idle = Fade is not { Running: true } && !dialogue.Visible && !menus.Visible;
        if (idle && NextItem?.IsJustPressed() == true)
        {
            Workshop?.NextHand();
        }

        ScreenTab? last = OpenScreens?.IsJustPressed() == true ? tabs.Current : null;
        ScreenTab? asked = last
            ?? (OpenSatchel?.IsJustPressed() == true ? ScreenTab.Inventory
            : OpenTraits?.IsJustPressed() == true ? ScreenTab.Traits
            : OpenJournal?.IsJustPressed() == true ? ScreenTab.Journal
            : OpenMap?.IsJustPressed() == true ? ScreenTab.Map
            : null);
        if (idle && player.IsOnFloor() && asked is ScreenTab tab)
        {
            // Its own key opens the traits with the keys already on them.
            OpenTabs(tab, last is null && tab == ScreenTab.Traits);
        }

        if (idle && !tabs.Visible && player.IsOnFloor() && Customize?.IsJustPressed() == true)
        {
            if (player.Mounted)
            {
                Notice("Dismount to change your look");
            }
            else
            {
                OpenTabs(ScreenTab.Wardrobe, true);
            }
        }

        // A notice outranks whatever is on offer for as long as it lasts.
        noticeLeft = Math.Max(noticeLeft - delta, 0);

        // Word of a new level waits its turn, so as not to cover what brought it.
        if (noticeLeft <= 0 && levelWord is string word)
        {
            levelWord = null;
            Notice(word);
        }

        if (noticeLeft > 0 && Fade is not { Running: true } && !dialogue.Visible && !menus.Visible && !tabs.Visible)
        {
            prompt.Say(string.Empty, notice);
            prompt.Visible = true;
        }
    }

    private Whereabouts Situation(bool away)
        => new()
        {
            World = campaign?.World ?? campaign?.Id ?? string.Empty,
            Location = location,
            Arrival = level.Hostile ? respawnPoint : lastStood,
            Appearance = appearance,
            Away = away,
        };

    private void OnSharedEnded(string reason)
    {
        if (Coop is not null)
        {
            Coop.Farewell = reason;
        }

        Leave(true);
    }

    // Drops end at the ground, at the water lying in its gaps, and do not show under a roof.
    private bool RainStops(Vector2 point) => point.Y >= level.Size.Y - 24 || level.Solid(point) || level.Sheltered(point);

    private void PassTime(double delta)
    {
        Buffs?.Tick(delta);

        // A dodge tears free of a web.
        if (player.Pose.Kind == PoseKind.Dodge)
        {
            Buffs?.End(Buff.Webbed);
        }

        player.Webbed = Buffs?.Remaining(Buff.Webbed) > 0;

        // Royal jelly mends whoever is still standing.
        if (Charms?.Mending is float mending and > 0 && Vitals is { Health: > 0 })
        {
            Vitals.Heal(mending * (float)delta);
        }

        // Poison wears at health, but never takes the last of it.
        if (Buffs?.Remaining(Buff.Poison) > 0 && Vitals is { Health: > 1 })
        {
            Vitals.Damage(Math.Min(poisonPerSecond * (float)delta, Vitals.Health - 1));
        }

        Freeze(delta);

        // Rain brings on whatever grows under the open sky twice as fast.
        float shower = Weather?.Rain ?? 0;
        Garden?.Grow(delta * (1 + shower), Daylight?.Night >= 0.5f);
        foreach (Level place in levels.Values)
        {
            foreach (Gatherable plant in place.Gatherables)
            {
                plant.Grow(place.Outdoors ? delta * (1 + shower) : delta);
            }

            foreach (Urn urn in place.Urns)
            {
                urn.Mend(delta);
            }
        }
    }

    // The cold creeps in where there is no fire to hand; once all the way in, it wears at health without ever taking
    // the last of it.
    private void Freeze(double delta)
    {
        if (Exposure is null)
        {
            return;
        }

        bool warded = Charms?.Worn(Charm.Winter) == true;
        Exposure.Step(
            new Climate(Freezing, level.WarmthAt(player.Position), Freezing ? Weather?.Rain ?? 0 : 0, Daylight?.Night ?? 0, Buffs?.Remaining(Buff.Warmth) > 0, battlefield.Boons.Insulation, warded),
            delta);
        if (Exposure.Frostbitten && Vitals is { Health: > 1 })
        {
            Vitals.Damage(Math.Min(frostbitePerSecond * (float)delta, Vitals.Health - 1));
        }
    }

    private void ShowCold(bool screened)
    {
        player.Numb = Exposure?.Frostbitten == true;
        if (Exposure is null)
        {
            return;
        }

        hud.ShowCold(Exposure.Chill, Exposure.Frostbitten, Freezing);
        if (Exposure.Frostbitten && !frostbitten && !screened)
        {
            battlefield.Announce(player.Position + new Vector2(0, -26), "FROSTBITTEN", new Color(0.6f, 0.85f, 1));
            Sounds?.Play(Sound.Frost);
            Notice("Frostbitten");
        }

        frostbitten = Exposure.Frostbitten;
    }

    private void OnNumbed() => Exposure?.Numb(snowballChill);

    // The boss's bar and music last as long as it is fighting.
    private void ShowBoss()
    {
        if (battlefield.Boss?.Brain is { } brain)
        {
            hud.ShowBoss(battlefield.Boss.Title, brain.Health, brain.Stats.Health);
        }
        else
        {
            hud.ShowBoss(null);
        }

        if (Soundtrack is not null)
        {
            Soundtrack.Track = battlefield.Boss is not null ? MusicTrack.Boss : battlefield.Trial.Running ? MusicTrack.Pit : Country switch
            {
                Location.Village => MusicTrack.Village,
                Location.Cave => MusicTrack.Cave,
                Location.Wilds => MusicTrack.Wilds,
                Location.Barrow => MusicTrack.Barrow,
                Location.Frostfell or Location.Icefall => MusicTrack.Frost,
                Location.Mirefen or Location.Coast => MusicTrack.Fen,
                Location.Spire => MusicTrack.Spire,
                Location.Ashlands or Location.Glasslands => MusicTrack.Ash,
                Location.Workings => MusicTrack.Workings,
                Location.Belfry => MusicTrack.Spire,
                _ => MusicTrack.Indoors,
            };
        }
    }

    private void OnTrialChosen(int tier) => battlefield.StartTrial(tier);

    // Says how the trial in the pit goes, and pays out when it is won.
    private void ShowTrial()
    {
        TrialState now = battlefield.Trial;
        TrialState before = location == trialPlace ? trialSeen : default;
        trialSeen = now;
        trialPlace = location;
        string name = Trials?.All.FirstOrDefault(trial => trial.Tier == now.Tier)?.Name ?? string.Empty;
        if (now.Running)
        {
            int seconds = (int)now.Seconds;
            string wave = now.Stage == TrialStage.Gathering ? $"Wave {now.Wave + 1} of {now.Waves} is coming" : $"Wave {now.Wave} of {now.Waves}";
            hud.ShowTrial(name, $"{wave}   {seconds / 60}:{seconds % 60:00}");
        }
        else if (location == Location.Workings && Delve is { Depth: > 0 })
        {
            DelveHaul haul = Delve.Haul;
            int goods = haul.Items.Values.Sum();
            hud.ShowTrial("The Old Workings", $"Cleared {Delve.Depth}   Haul: {haul.Coins} coins, {goods} {(goods == 1 ? "find" : "finds")}");
        }
        else
        {
            hud.ShowTrial(null);
        }

        if (!before.Running)
        {
            return;
        }

        if (now.Stage == TrialStage.Fighting && (before.Stage != TrialStage.Fighting || before.Wave != now.Wave))
        {
            battlefield.Announce(player.Position + new Vector2(0, -24), $"WAVE {now.Wave}", bountyColor);
        }

        if (now.Stage == TrialStage.Won && Trials?.Win(now.Tier, now.Seconds) is TrialReward reward)
        {
            Sounds?.Play(Sound.Victory);
            battlefield.Announce(player.Position + new Vector2(0, -40), "TRIAL WON", bountyColor);
            string record = reward.Fastest && !reward.First ? ", your quickest yet" : string.Empty;
            List<string> prizes = [$"{reward.Coins} coins", $"{reward.Experience} XP"];
            foreach ((string item, int amount) in reward.Items)
            {
                if (Workshop?.Book.Items.TryGetValue(item, out ItemInfo? info) == true)
                {
                    prizes.Add($"{amount} {info!.Name}");
                }
            }

            if (reward.Charm is Charm charm && Charms is not null)
            {
                prizes.Add($"the {Charms.Info(charm).Name}");
            }

            if (Trials.All.First(trial => trial.Tier == now.Tier).Trait is Trait won && Traits?.Learn(won) == true)
            {
                prizes.Add($"the {Traits.Info(won).Name} trait");
            }

            Notice($"{name} won{record}: {string.Join(", ", prizes)}");

            // There is more to read than usual.
            noticeLeft = prizeSeconds;
        }
        else if (now.Stage == TrialStage.Idle)
        {
            Notice("The trial is over");
        }
    }

    // Counts the chambers cleared while the player has been there to see them held, so that arriving after one has fallen
    // pays nothing, and keeps the winch and the boon stones saying how things stand.
    private void ShowDelve()
    {
        if (Delve is null || location != Location.Workings)
        {
            manned.Clear();
            return;
        }

        for (int chamber = 1; chamber <= level.Chambers; chamber++)
        {
            if (level.Held(chamber))
            {
                manned.Add(chamber);
            }
            else if (level.Cleared(chamber) && manned.Remove(chamber))
            {
                OnChamberCleared(chamber);
            }
        }

        foreach (Door door in level.Doors.Where(door => door.Destination == Location.Cave))
        {
            door.Prompt = Delve.Haul.Empty ? "Ride the winch up" : "Ride up with the haul";
        }

        foreach (Station stone in level.GetNodeOrNull("Stations")?.GetChildren().OfType<Station>().Where(station => station.Kind == StationKind.Altar) ?? [])
        {
            if (stone.GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D face)
            {
                face.Frame = Delve.Picks > 0 ? 1 : 0;
            }
        }
    }

    private void OnChamberCleared(int chamber)
    {
        if (chamber <= Delve!.Depth)
        {
            return;
        }

        DelveHaul added = Delve.Clear(chamber, Charms?.Worn(Charm.Lamp) == true);
        Quests?.Delved(Delve.Depth);
        Sounds?.Play(Sound.QuestReady);
        battlefield.Announce(player.Position + new Vector2(0, -40), "CHAMBER CLEARED", bountyColor);
        string news = $"Into the haul: {Spoils(added)}";

        // Whoever worked the deepest chamber left their lamp there.
        if (chamber >= level.Chambers && Charms?.Grant(Charm.Lamp) == true)
        {
            news = $"{news}. You found a charm: {Charms.Info(Charm.Lamp).Name}";
        }

        Notice(news);
        noticeLeft = prizeSeconds;
        SaveNow();
    }

    private string Spoils(DelveHaul haul)
        => string.Join(", ", haul.Items
            .Select(pair => $"{pair.Value} {(Workshop?.Book.Items.TryGetValue(pair.Key, out ItemInfo? info) == true ? info!.Name : pair.Key)}")
            .Prepend($"{haul.Coins} coins"));

    // Going down begins a trip, and coming back up by any way but a defeat brings its haul with it.
    private void Crossed(Location from, Location to)
    {
        if (Delve is null || from == to)
        {
            return;
        }

        manned.Clear();
        if (to == Location.Workings)
        {
            Delve.Begin(Charms?.Worn(Charm.Lamp) == true);
        }
        else if (from == Location.Workings && Delve.Bank() is { Empty: false } haul)
        {
            Sounds?.Play(Sound.Coin);
            Notice($"Brought up: {Spoils(haul)}");
            noticeLeft = prizeSeconds;
        }
    }

    private void ShowChests()
    {
        if (Satchel is null)
        {
            return;
        }

        foreach (TreasureChest chest in level.Chests)
        {
            chest.Opened = Satchel.Looted(chest.Id);
        }

        hud.ShowPurse(Satchel.Coins);
    }

    private void OnCoinsCollected(int coins) => Satchel?.Earn(coins);

    // Once befriended the village dog comes everywhere, fetching what falls, warning of what is not what it seems and
    // smelling out what is buried.
    private void ShowHound(double delta)
    {
        if (Satchel is null)
        {
            return;
        }

        bool owned = Satchel.Level(Hounds.Befriended) > 0;
        // The village is already gone for a step taken while the game is on its way out of the tree.
        Level? village = levels.GetValueOrDefault(Location.Village);
        Npc? stray = village?.Npcs.FirstOrDefault(npc => npc.Character == "dog");
        foreach (Cache cache in level.Caches)
        {
            cache.Dug = Satchel.Looted(cache.Id);
        }

        sync.Hound = owned;
        hound.Visible = owned;
        battlefield.Fetcher = owned ? hound.Position : null;
        if (stray is not null && stray.Away != owned)
        {
            // Taken on within sight of it, the dog comes running from where it was.
            if (owned && houndLevel is null && level == village && stray.Position.DistanceTo(player.Position) <= sight)
            {
                hound.Place(stray.Position);
                houndLevel = level;
            }

            stray.Away = owned;
        }

        if (!owned)
        {
            houndLevel = null;
            return;
        }

        if (houndLevel != level)
        {
            houndLevel = level;
            hound.Place(player.Position);
        }

        Cache? scent = level.Caches
            .Where(cache => !cache.Dug && Mathf.Abs(cache.Position.X - player.Position.X) <= (cache.Found ? noseLoses : noseRange) && LevelWay(player.Position, cache.Position))
            .MinBy(cache => Mathf.Abs(cache.Position.X - player.Position.X));
        if (scent is not null && player.IsOnFloor())
        {
            hound.Seek(scent.Position, delta);
            if (hound.Arrived && !scent.Found)
            {
                scent.Found = true;
                Sounds?.Play(Sound.QuestReady);
                battlefield.Announce(hound.Position + new Vector2(0, -4), "WOOF!", new Color(1, 0.86f, 0.4f));
            }
        }
        else
        {
            hound.Follow(player.Position, player.IsOnFloor(), delta);
        }

        growlWait = Math.Max(growlWait - delta, 0);
        if (growlWait <= 0 && level.Enemies.Any(enemy => enemy.Brain is { Alive: true, Disguised: true } && enemy.Position.DistanceTo(hound.Position) <= growlRange))
        {
            growlWait = growlEvery;
            battlefield.Announce(hound.Position + new Vector2(0, -4), "Grrr...", new Color(1, 0.55f, 0.45f));
        }
    }

    // The hound goes straight to what it smells, so there must be level ground all the way: no step, gap or other height.
    private bool LevelWay(Vector2 from, Vector2 to)
        => Mathf.Abs(to.Y - from.Y) <= 8
            && Enumerable.Range(0, ((int)Mathf.Abs(to.X - from.X) / 8) + 1)
                .Select(step => Mathf.MoveToward(from.X, to.X, step * 8))
                .All(x => level.Covered(new Vector2(x, to.Y + 8)) && !level.Covered(new Vector2(x, to.Y - 12)));

    private void OfferCache(Cache cache, ISatchel satchel, IWorkshop workshop)
    {
        prompt.Visible = true;
        prompt.Say(player.Mounted ? "R" : "E", player.Mounted ? "Dismount to dig" : "Dig here");
        if (player.Mounted || Interact?.IsJustPressed() != true)
        {
            return;
        }

        satchel.Loot(cache.Id);
        cache.Dug = true;
        Sounds?.Play(Sound.Chest);
        battlefield.Scatter(cache.Position + new Vector2(0, -10), cache.Coins);
        if (cache.Amount > 0 && workshop.Book.Items.TryGetValue(cache.Item, out ItemInfo? info))
        {
            satchel.Add(cache.Item, cache.Amount);
            battlefield.Announce(player.Position, $"+{cache.Amount} {info.Name}", new Color(0.75f, 0.9f, 1));
        }
    }

    // Only the open sky has a night. The sky itself darkens further than what stands under it, so that stars show.
    private void ShowNight()
    {
        float night = level.Outdoors ? Daylight?.Night ?? 0 : 0;
        battlefield.Night = night;
        // The light of a wilderness goes over from one country's to the other's along the way.
        if (level.Transition is Transition shift && level.Tint is CanvasModulate dusk)
        {
            dusk.Color = shift.Tint(player.Position.X);
        }

        // Only one tint holds on a canvas, so night takes over the level's own and darkens on from it.
        CanvasModulate? own = level.Outdoors ? level.Tint : null;
        shadow.Color = (own?.Color ?? Colors.White).Lerp(nightfall, night);
        shadow.Visible = night > 0;
        if (own is not null)
        {
            own.Visible = night <= 0;
        }

        // What shines of itself is given back what night takes from everything else, but keeps the level's own tint.
        Color tint = own?.Color ?? Colors.White;
        Color undimmed = night > 0 ? new Color(tint.R / shadow.Color.R, tint.G / shadow.Color.G, tint.B / shadow.Color.B) : Colors.White;
        battlefield.Brighten(undimmed);
        foreach (Npc npc in level.Npcs)
        {
            if (npc.GetNodeOrNull<CanvasItem>("Badge") is CanvasItem badge)
            {
                badge.Modulate = undimmed;
            }
        }

        float cold = level.ColdAt(player.Position.X);
        float marsh = level.MarshAt(player.Position.X);
        float burnt = level.AshAt(player.Position.X);
        ShowSeason(cold, marsh, burnt);
        sky.Modulate = Colors.White.Lerp(mireHaze, marsh).Lerp(deepSky, night);
        clouds.Modulate = sky.Modulate;
        foreach (string smoke in new[] { "Sky/Ash", "Clouds/Ash" })
        {
            if (background.GetNodeOrNull<CanvasItem>(smoke) is CanvasItem overhead)
            {
                overhead.Modulate = sky.Modulate;
            }
        }
        stars.Modulate = undimmed with { A = night };
        fireflies.Strength = night * (1 - rain.Strength) * (1 - Math.Max(cold, burnt));
        fireflies.Blocked = RainStops;
        fireflies.Modulate = undimmed;
        snow.Modulate = Colors.White.Lerp(undimmed, 0.6f);
        ashfall.Modulate = undimmed;
        player.GetNodeOrNull<Glow>("Glow")?.Shine(night);
        foreach (Glow glow in level.Glows)
        {
            glow.Shine(night);
        }

        bool dark = Daylight?.Night >= 0.5f;
        if (level.Outdoors && wasDark is bool before && before != dark)
        {
            battlefield.Announce(player.Position + new Vector2(0, -36), dark ? "NIGHT FALLS" : "DAY BREAKS", dark ? new Color(0.65f, 0.78f, 1) : new Color(1, 0.85f, 0.5f));
        }

        wasDark = dark;
    }

    // The far landscape lies under snow as seen from a cold place, has gone to marsh as seen from the mire and is
    // burnt as seen from the Ashlands. Part of the way from one country to another, one shows through the other.
    private void ShowSeason(float cold, float marsh, float burnt)
    {
        foreach (string layer in new[] { "Mountains", "ForestFar", "ForestNear" })
        {
            Veil($"{layer}/Sprite", 1 - Math.Max(burnt, Math.Max(cold, marsh)));
            Veil($"{layer}/Snow", cold);
            Veil($"{layer}/Fen", marsh);
            Veil($"{layer}/Ash", burnt);
        }

        foreach (string layer in new[] { "Sky", "Clouds" })
        {
            Veil($"{layer}/Sprite", 1 - burnt);
            Veil($"{layer}/Ash", burnt);
        }
    }

    // The two sharing a layer are each solid until the other is, so that the sky never shows through between them.
    private void Veil(string path, float weight)
    {
        if (background.GetNodeOrNull<CanvasItem>(path) is CanvasItem land)
        {
            land.Visible = weight > 0;
            land.SelfModulate = new Color(1, 1, 1, Math.Clamp(weight * 2, 0, 1));
        }
    }

    private void ShowGarden()
    {
        if (Garden is null)
        {
            return;
        }

        foreach (GardenBed bed in level.Beds)
        {
            bed.Frame = Garden.Frame(bed.Id);
        }
    }

    private void OfferBed(GardenBed bed, IGarden garden, IGardenMenu menu, IWorkshop workshop)
    {
        Crop? crop = garden.Growing(bed.Id);
        string name = crop is null ? string.Empty : workshop.Book.Items[crop.Item].Name;
        double progress = garden.Progress(bed.Id);
        prompt.Visible = true;
        if (crop is not null && progress < 1)
        {
            prompt.Say(string.Empty, $"{name} growing: {(int)(progress * 100)}%");
            return;
        }

        string offer = crop is null ? "Plant in the garden bed" : $"Harvest {name.ToLowerInvariant()}";
        prompt.Say(player.Mounted ? "R" : "E", player.Mounted ? $"Dismount to {offer.ToLowerInvariant()}" : offer);
        if (player.Mounted || Interact?.IsJustPressed() != true)
        {
            return;
        }

        if (crop is null)
        {
            menu.Offer(bed.Id);
            Open(menu);
            return;
        }

        int found = garden.Harvest(bed.Id);
        Sounds?.Play(Sound.Gather);
        battlefield.Announce(player.Position, $"+{found} {name}", new Color(0.75f, 0.9f, 1));
    }

    // A font stands full for as long as what it called up is about.
    private void ShowFonts()
    {
        bool risen = level.Enemies.Any(enemy => enemy.Kind == EnemyKind.SlimeQueen && enemy.Started && !enemy.Sleeping && enemy.Brain!.Alive);
        foreach (QueensFont font in level.Fonts)
        {
            font.Brimming = risen;
        }
    }

    private void OfferFont(QueensFont font, ISatchel satchel, IWorkshop workshop)
    {
        string name = workshop.Book.Items.TryGetValue(font.Item, out ItemInfo? info) ? info.Name.ToLowerInvariant() : font.Item;
        int held = satchel.Count(font.Item);
        bool enough = held >= font.Amount;
        string offer = $"Fill the font with {font.Amount} {name}";
        prompt.Visible = true;
        prompt.Say(
            !enough ? string.Empty : player.Mounted ? "R" : "E",
            !enough ? $"The font wants {font.Amount} {name} (you have {held})" : player.Mounted ? $"Dismount to {offer.ToLowerInvariant()}" : offer);
        if (enough && !player.Mounted && Interact?.IsJustPressed() == true && satchel.Spend(new Dictionary<string, int> { [font.Item] = font.Amount }))
        {
            battlefield.Summon();
        }
    }

    // A book is there for as long as the player has yet to learn what it holds.
    private void ShowTomes()
    {
        foreach (Tome tome in level.Tomes)
        {
            tome.Visible = Traits?.Known(tome.Trait) != true;
        }
    }

    private void OfferTome(Tome tome, ITraits traits)
    {
        prompt.Visible = true;
        prompt.Say(player.Mounted ? "R" : "E", player.Mounted ? "Dismount to read the book" : "Read the book");
        if (player.Mounted || Interact?.IsJustPressed() != true)
        {
            return;
        }

        traits.Learn(tome.Trait);
        tome.Visible = false;
        Sounds?.Play(Sound.QuestAccept);
        battlefield.Announce(player.Position, "TRAIT LEARNED", lore);
        Notice($"Learned: {traits.Info(tome.Trait).Name}");
    }

    private void ShowBelt()
    {
        if (Workshop is null || Satchel is null)
        {
            return;
        }

        string? hand = Workshop.Hand;
        player.Quick = Workshop.HandKind;
        Boons boons = Traits?.Enhance(Workshop.Boons, player.Style) ?? Workshop.Boons;
        boons = Charms?.Enhance(boons, Vitals is null ? 1 : Vitals.Health / Vitals.Max) ?? boons;
        boons = Equipment?.Enhance(boons) ?? boons;
        boons = location == Location.Workings ? Delve?.Enhance(boons) ?? boons : boons;
        battlefield.Boons = boons with { Mastery = Bestiary?.Mastery ?? default };
        player.Traits = battlefield.Boons.Traits;
        player.SpellCost = battlefield.Boons.SpellCost;
        if (Vitals is not null)
        {
            Vitals.ManaHaste = battlefield.Boons.ManaHaste;
            Vitals.StaminaHaste = battlefield.Boons.StaminaHaste;
            Vitals.Haste = (Charms?.Recovery ?? 1) * (Traits?.Haste ?? 1) * (Exposure?.Frostbitten == true ? frostbiteHaste : 1);
            Vitals.Fervor = battlefield.Boons.Valor;
        }

        hud.ShowBelt(hand is null ? null : Workshop.Book.Items[hand], hand is null ? 0 : Satchel.Count(hand), Buffs);
    }

    // Keeps what traits add in force, and says when a level is reached, once there is nothing in the way of seeing it.
    private void ShowProgress(bool screened)
    {
        if (Progression is null)
        {
            return;
        }

        Vitals?.Strengthen(Traits?.Vigor ?? 0);
        hud.ShowLevel(Progression.Level, Progression.Into, Progression.Needed, Traits?.Points ?? 0);
        if (seenLevel is null)
        {
            seenLevel = Progression.Level;
        }
        else if (Progression.Level > seenLevel && !screened)
        {
            seenLevel = Progression.Level;
            Sounds?.Play(Sound.QuestReady);
            battlefield.Announce(player.Position + new Vector2(0, -14), "LEVEL UP", new Color(0.65f, 1, 0.55f));
            levelWord = $"Level {Progression.Level}";
        }
    }

    // Who is about and what stands in the scene follow the story, and a faction's changed regard is said as it changes.
    private void ShowStory()
    {
        if (Story is null)
        {
            foreach (Npc npc in level.Npcs.Where(npc => npc.Conditions.Count > 0))
            {
                npc.Away = true;
            }

            foreach (Staged scenery in level.Staged)
            {
                scenery.Visible = false;
            }

            foreach (Door door in level.Doors.Where(door => door.Conditions.Count > 0))
            {
                door.Shut = true;
            }

            return;
        }

        foreach (Npc npc in level.Npcs)
        {
            npc.Away = !Story.Holds(npc.Conditions);
        }

        foreach (Staged scenery in level.Staged)
        {
            scenery.Visible = Story.Holds(scenery.Conditions);
        }

        foreach (Door door in level.Doors.Where(door => door.Conditions.Count > 0))
        {
            door.Shut = !Story.Holds(door.Conditions);
        }

        if (Story.Sworn != sworn)
        {
            sworn = Story.Sworn;
            if (sworn is Faction pledged)
            {
                Notice($"Sworn to {Story.Info(pledged).Name}");
            }
        }

        foreach (Faction faction in Story.Known)
        {
            string stance = Story.Stance(faction);
            if (stances.TryGetValue(faction, out string? before) && before != stance)
            {
                Notice($"{Story.Info(faction).Name}: {stance}");
            }

            stances[faction] = stance;
        }
    }

    // Marks over heads, the tracker, and a word the moment something can be reported.
    private void ShowQuests()
    {
        if (Quests is not null)
        {
            foreach (Npc npc in level.Npcs)
            {
                npc.Marker = Quests.Marker(npc.Character);
                npc.Sought = Quests.Sought(npc.Character);
            }

            foreach (Enemy enemy in level.Enemies)
            {
                enemy.Sought = Quests.Hunted(enemy.Kind);
            }

            level.Declutter();
        }

        IReadOnlyList<Quest> current = Quests?.Current() ?? [];
        IReadOnlyList<QuestLine> lines =
        [
            .. BountyLine(),
            .. current.Select(quest => Quests!.State(quest) == QuestState.Ready
                ? new QuestLine { Name = quest.Name, Progress = quest.Report, Ready = true }
                : new QuestLine { Name = quest.Name, Progress = $"{quest.Goal} {Quests.Progress(quest)} / {quest.Objective.Count}" }),
        ];
        if (!lines.SequenceEqual(trackedQuests))
        {
            trackedQuests = lines;
            hud.ShowQuests(lines);
        }

        if (Quests is null || Quests.List.Quests.Count == 0)
        {
            return;
        }

        foreach (Quest quest in current)
        {
            // An errand to someone is ready from the start, and one already ready when the game opens is old news.
            if (Quests.State(quest) != QuestState.Ready)
            {
                reportable.Remove(quest.Id);
            }
            else if (reportable.Add(quest.Id) && questsSeen && quest.Objective.Kind != ObjectiveKind.Visit)
            {
                Notice($"{quest.Name}: {quest.Report.ToLowerInvariant()[0]}{quest.Report[1..]}");
                Sounds?.Play(Sound.QuestReady);
            }
        }

        questsSeen = true;
    }

    // The contract in hand heads the tracker.
    private IReadOnlyList<QuestLine> BountyLine()
        => Bounties?.Active is Contract contract
            ? [new QuestLine { Name = $"Bounty: {contract.Name}", Progress = Bounties.Filled ? "Claim it at the board" : $"{contract.Goal} {Bounties.Progress} / {contract.Count}", Ready = Bounties.Filled }]
            : [];

    private void OnReply(DialogueChoice choice)
    {
        if (choice.Grants is Charm gift && Charms?.Grant(gift) == true)
        {
            Notice($"You were given a charm: {Charms.Info(gift).Name}");
        }

        if (Satchel is not null)
        {
            if (choice.Pays > 0)
            {
                Satchel.Pay(choice.Pays);
            }

            foreach ((string item, int amount) in choice.Gives)
            {
                Satchel.Add(item, amount);
            }
        }

        if (choice.Accepts is string id && Quests?.Accept(id) is Quest quest)
        {
            Sounds?.Play(Sound.QuestAccept);
            Notice($"New quest: {quest.Name}");
        }

        if (Traits is ITraits traits && choice.Teaches.Where(traits.Learn).Select(trait => traits.Info(trait).Name).ToList() is { Count: > 0 } learned)
        {
            Sounds?.Play(Sound.QuestAccept);
            taught = string.Join(", ", learned);
        }
    }

    // Whatever changes the satchel is saved at once, as is a new checkpoint; the rest every so often.
    private void AutoSave(double delta)
    {
        if (player.IsOnFloor())
        {
            lastStood = player.Position;
        }

        sinceSaved += delta;
        if (sinceSaved >= autosaveSeconds || respawnPoint != savedCheckpoint || (Satchel is not null && Satchel.Revision != savedRevision))
        {
            SaveNow();
        }
    }

    private async void SaveNow() => await SaveGame();

    private Task SaveGame()
    {
        // Until the campaign has been taken up, what is on screen is not what is saved.
        if (loading || campaign is null || Campaigns is null)
        {
            return Task.CompletedTask;
        }

        sinceSaved = 0;
        savedRevision = Satchel?.Revision ?? 0;
        savedCheckpoint = respawnPoint;
        campaign = Capture(campaign);
        if (Session is not null)
        {
            Session.Current = campaign;
        }

        return Campaigns.Save(campaign);
    }

    private Campaign Capture(Campaign previous)
    {
        // A defeat is saved as already recovered from, so that closing the game does not undo the return.
        bool fallen = dying || player.Combat?.Defeated == true || Vitals?.Health <= 0;

        // Enemies are all back on resuming, so in their country that is from the checkpoint, not among them.
        Vector2 at = fallen || level.Hostile ? respawnPoint : lastStood;
        Location place = location;
        Vector2 checkpoint = respawnPoint;
        if (fallen && Retreat() is (Location home, Vector2 door))
        {
            place = home;
            at = checkpoint = door;
        }

        bool waiting = !fallen && Mount is { Mounted: false, Out: true } && Mount.Away <= 0 && waitingLevel is not null;
        SatchelState satchel = Satchel?.Snapshot() ?? previous.Satchel;
        return previous with
        {
            Saved = DateTimeOffset.Now,
            Location = place,
            Origin = Network.RoadAt(place) is null ? null : origin,
            Position = SavedPoint.At(at),
            Checkpoint = SavedPoint.At(checkpoint),
            Style = null,
            Health = fallen ? Vitals?.Max ?? previous.Health : Vitals?.Health ?? previous.Health,
            Stamina = fallen ? Vitals?.Max ?? previous.Stamina : Vitals?.Stamina ?? previous.Stamina,
            Mana = fallen ? Vitals?.Max ?? previous.Mana : Vitals?.Mana ?? previous.Mana,
            Mount = Mount?.Kind ?? previous.Mount,
            Riding = !fallen && Mount?.Mounted == true,
            Sheathed = !stowedForNow && player.Combat?.WillBeSheathed == true,
            MountLocation = waiting ? levels.First(pair => pair.Value == waitingLevel).Key : null,
            MountPosition = waiting ? SavedPoint.At(waitingAt) : null,
            Delve = place == Location.Workings ? Delve?.Snapshot() : null,
            Met = Talks?.Met ?? previous.Met,
            Appearance = appearance,

            // Coins still lying about are the player's, and would otherwise be lost with the level.
            Satchel = satchel with { Coins = satchel.Coins + battlefield.Dropped },
        };
    }

    // The look as saved, wearing what is equipped. A character who has never equipped anything starts with what they wore.
    private void Clothe(Campaign saved)
    {
        // A game saved before outfits were fitted to figures may have one its figure no longer wears.
        appearance = saved.Appearance.Fitted();
        if (Equipment is not null)
        {
            Equipment.Body = appearance.Body;
            Equipment.Adopt(appearance, saved.Style ?? PlayStyle.Warrior);
            appearance = Equipment.Dress(appearance);
        }
    }

    // Puts everything that outlives the scene as the campaign has it, whatever was played before.
    private void Resume(Campaign saved)
    {
        bool known = levels.ContainsKey(saved.Location);
        Location place = known ? saved.Location : Location.Village;

        // A save part of the way across says where from; failing that, it is the nearer end.
        origin = Network.RoadAt(place) is not Road road ? null
            : saved.Origin is Location from && (from == road.West || from == road.East) ? from
            : saved.Position?.X < levels[place].Size.X / 2f ? road.West : road.East;
        Show(place);
        Signpost();
        Vector2 start = location == Location.Village ? level.SpawnPoint : level.GetNode("Doors").GetChildren().OfType<Door>().First().Position;
        respawnPoint = known ? Within(saved.Checkpoint) ?? start : start;
        Vector2 at = known ? Within(saved.Position) ?? respawnPoint : start;
        previousX = at.X;
        lastStood = at;
        player.LimitCamera(level.Size);
        player.Respawn(at);
        Muster();
        battlefield.Enter(level, player);
        manned.Clear();
        Delve?.Restore(location == Location.Workings ? saved.Delve : null);
        if (location == Location.Workings)
        {
            battlefield.Settle(Delve?.Depth ?? 0);
        }

        Buffs?.Clear();
        Exposure?.Reset();
        player.Combat?.Reset();
        player.Combat?.Restore(saved.Sheathed);
        stowedForNow = false;
        if (Vitals is not null)
        {
            Vitals.Strengthen(Traits?.Vigor ?? 0);
            Vitals.Restore();
            Vitals.Damage(Vitals.Max - Math.Clamp(saved.Health, 1, Vitals.Max));
            Vitals.DrainStamina(Vitals.Max - Math.Clamp(saved.Stamina, 0, Vitals.Max));
            Vitals.SpendMana(Vitals.Max - Math.Clamp(saved.Mana, 0, Vitals.Max));
        }

        Talks?.Recall(saved.Met);
        Retrace(saved);
        ResumeMount(saved);
    }

    // A game saved before visits were recorded still shows where it has plainly been.
    private void Retrace(Campaign saved)
    {
        Satchel?.Visit(Location.Village.ToString());
        foreach ((Location place, Level there) in levels)
        {
            if (there.Npcs.Any(npc => saved.Met.Contains(npc.Character)))
            {
                Satchel?.Visit(place.ToString());
            }

            if (Satchel?.Visited(place.ToString()) == true)
            {
                Discover(place);
            }
        }
    }

    private void ResumeMount(Campaign saved)
    {
        if (Mount is null)
        {
            return;
        }

        Mount.Choose(saved.Mount);
        waitingLevel = null;
        if (saved.Riding && level.Outdoors)
        {
            Mount.Ride();
        }
        else if (saved.MountLocation is Location parked && saved.MountPosition is SavedPoint spot && levels.TryGetValue(parked, out Level? there))
        {
            Mount.Ride();
            Mount.Dismount();
            waitingLevel = there;
            waitingAt = spot.Position;
        }

        wasMounted = Mount.Mounted;
        player.ShowMount();
    }

    // A spot saved before a level was reshaped may be outside it now.
    private Vector2? Within(SavedPoint? point)
        => point is not null && point.X >= 0 && point.X <= level.Size.X && point.Y >= 0 && point.Y < level.KillHeight ? point.Position : null;

    private void OnMainMenuChosen() => Leave(true);

    private void OnQuitChosen() => Leave(false);

    private async void Leave(bool toMenu)
    {
        if (leaving)
        {
            return;
        }

        leaving = true;
        player.SetPhysicsProcess(false);
        battlefield.Paused = true;

        // Whoever was sharing the game hears at once that this player is gone.
        Coop?.Leave();
        await SaveGame();
        if (!IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        if (!toMenu)
        {
            View?.Close();
        }
        else if (MenuScene is not null)
        {
            await MenuScene.Open();
        }
    }

    private void Open(IMenu menu)
    {
        player.Velocity = Vector2.Zero;
        player.SetPhysicsProcess(false);
        prompt.Visible = false;
        noticeLeft = 0;
        menus.Open(menu);
        Sounds?.Play(Sound.MenuSelect);
    }

    private void OnMenuClosed() => resuming = true;

    // As with pausing, the player is only held where they are.
    private void OpenTabs(ScreenTab tab, bool inside = false)
    {
        player.SetPhysicsProcess(false);
        prompt.Visible = false;
        noticeLeft = 0;
        tabs.Open(TabContents(), tab, inside);
        Sounds?.Play(Sound.MenuSelect);
    }

    private void OnTabsClosed()
    {
        resuming = true;
        if (restyled)
        {
            restyled = false;
            SaveNow();
        }
    }

    private TabContent TabContents()
    {
        ICharacterSheet? sheet = CharacterSheet;
        return new TabContent
        {
            Character = sheet is null ? null : () => sheet.Describe(appearance),
            Portrait = portrait,
            Look = () => appearance,
            CanDress = !player.Mounted,
            Inventory = SatchelMenu,
            Gear = GearMenu,
            Traits = Traits,
            Journal = JournalMenu,
            Recipes = RecipesMenu,
            Map = Chart(),
            Bestiary = BestiaryMenu,
        };
    }

    // Only what has been discovered goes on the map: areas come across or connected to one that has been, the places
    // within them that have been visited, and the ways that have been seen from either end.
    private MapState Chart()
    {
        Road? road = Network.RoadAt(location);
        Location here = road is null ? location : origin ?? road.East;
        List<Location> visited = [.. levels.Keys.Where(place => Network.RoadAt(place) is null && (place == here || Satchel?.Visited(place.ToString()) == true))];
        List<Location> places = [.. visited.Union(Network.Areas.Where(area => Satchel?.Revealed(area.ToString()) == true)).Order()];
        HashSet<Location> reached = [.. visited.Select(place => Geography.SiteOf(place).Place)];
        return new()
        {
            Here = here,
            Places = places,
            Ways = [.. Network.Roads.Where(link => places.Contains(link.West) && places.Contains(link.East) && (reached.Contains(link.West) || reached.Contains(link.East))).Select(link => (link.West, link.East))],
            Crossing = road is null ? null : (road.West, road.East),
        };
    }

    private void OnPoisoned() => Buffs?.Apply(Buff.Poison, poisonSeconds);

    private void OnWebbed() => Buffs?.Apply(Buff.Webbed, webSeconds);

    private void OnFilled()
    {
        Sounds?.Play(Sound.QuestReady);
        battlefield.Announce(player.Position + new Vector2(0, -28), "BOUNTY FILLED", bountyColor);
        Notice("Bounty filled");
    }

    private void OnItemUsed()
    {
        if (Workshop?.Consume() is not ItemInfo consumed)
        {
            return;
        }

        ItemInfo item = Traits?.Brewed(consumed) ?? consumed;

        Color color = new(0.6f, 1, 0.7f);
        Sounds?.Play(item.Effect switch
        {
            PotionEffect.Fire or PotionEffect.Snare or PotionEffect.Water => Sound.Swing,
            PotionEffect.Cinder => Sound.Fire,
            PotionEffect.Rime => Sound.Frost,
            _ => Sound.Drink,
        });
        switch (item.Effect)
        {
            case PotionEffect.Heal:
                Vitals?.Heal(item.Amount);
                break;
            case PotionEffect.Mana:
                Vitals?.Refill(0, item.Amount);
                break;
            case PotionEffect.Stamina:
                Vitals?.Refill(item.Amount, 0);
                break;
            case PotionEffect.Strength:
                Buffs?.Apply(Buff.Strength, item.Seconds);
                break;
            case PotionEffect.Stoneskin:
                Buffs?.Apply(Buff.Stoneskin, item.Seconds);
                break;
            case PotionEffect.Veil:
                Buffs?.Apply(Buff.Veil, item.Seconds);
                battlefield.Vanish();
                break;
            case PotionEffect.Warmth:
                Buffs?.Apply(Buff.Warmth, item.Seconds);
                break;
            case PotionEffect.Wading:
                Buffs?.Apply(Buff.Wading, item.Seconds);
                break;
            case PotionEffect.Fireward:
                Buffs?.Apply(Buff.Fireward, item.Seconds);
                break;
            case PotionEffect.Cinder:
                // One oil wipes off the other.
                Buffs?.End(Buff.Rime);
                Buffs?.Apply(Buff.Cinder, item.Seconds);
                break;
            case PotionEffect.Rime:
                Buffs?.End(Buff.Cinder);
                Buffs?.Apply(Buff.Rime, item.Seconds);
                break;
            case PotionEffect.Cure:
                Buffs?.End(Buff.Poison);
                Vitals?.Heal(item.Amount);
                break;
            case PotionEffect.Fire:
                battlefield.ThrowFlask(item.Amount);
                return;
            case PotionEffect.Snare:
                battlefield.ThrowSnare((float)item.Seconds);
                return;
            case PotionEffect.Water:
                battlefield.ThrowWater();
                return;
        }

        battlefield.Announce(player.Position, item.Name, color);
    }

    private void OnEnemyDefeated(Enemy enemy)
    {
        Quests?.Record(enemy.Kind);
        Story?.Defeated(enemy.Kind);
        if (enemy.Marks.Length > 0)
        {
            Story?.Set(enemy.Marks);
        }

        if (Bounties?.Record(enemy.Kind) == true)
        {
            OnFilled();
        }

        if (Bestiary?.Record(enemy.Kind) is int rank && Bestiary.Entries.First(entry => entry.Kind == enemy.Kind) is BestiaryEntry known)
        {
            Sounds?.Play(Sound.QuestReady);
            Notice($"{known.Name} {(rank < MasterySet.Highest ? "studied" : "mastered")}");
        }

        // The fallen do not drink.
        float leech = (Charms?.Leech ?? 0) + (location == Location.Workings ? Delve?.Leech ?? 0 : 0);
        if (leech > 0 && Vitals is { Health: > 0 })
        {
            Vitals.Heal(leech);
        }

        // What there is to say of it, to which what it taught is added.
        string? news = enemy.Title.Length > 0 ? $"{enemy.Title} has fallen" : null;

        // The queen leaves what she was made of, the first time.
        if (enemy.Kind == EnemyKind.SlimeQueen && Charms?.Grant(Charm.Jelly) == true)
        {
            Sounds?.Play(Sound.QuestReady);
            news = $"The Slime Queen has fallen. You found a charm: {Charms.Info(Charm.Jelly).Name}";
        }

        // The Barrow King's crown is there for the taking, once.
        if (enemy.Kind == EnemyKind.BarrowKing && Equipment?.Grant(GearPiece.Of(Hat.Crown)) == true)
        {
            Sounds?.Play(Sound.QuestReady);
            news = "The Barrow King has fallen. You take the crown";
        }

        // So does the troll leave the cold of its own heart behind.
        if (enemy.Kind == EnemyKind.Troll && Charms?.Grant(Charm.Winter) == true)
        {
            Sounds?.Play(Sound.QuestReady);
            news = $"The Rime Troll has fallen. You found a charm: {Charms.Info(Charm.Winter).Name}";
        }

        // Old Gulper had swallowed more than was good for it.
        if (enemy.Kind == EnemyKind.Gulper && Charms?.Grant(Charm.Heron) == true)
        {
            Sounds?.Play(Sound.QuestReady);
            news = $"Old Gulper has fallen. You found a charm: {Charms.Info(Charm.Heron).Name}";
        }

        // The Warden's crest was a skylark's feather, cast in brass about a real one.
        if (enemy.Kind == EnemyKind.Warden && Charms?.Grant(Charm.Skylark) == true)
        {
            Sounds?.Play(Sound.QuestReady);
            news = $"The Brass Warden has fallen. You found a charm: {Charms.Info(Charm.Skylark).Name}";
        }

        // Something that lived in the fire was at the colossus's heart, and left a scale behind.
        if (enemy.Kind == EnemyKind.Colossus && Charms?.Grant(Charm.Salamander) == true)
        {
            Sounds?.Play(Sound.QuestReady);
            news = $"The Slag Colossus has fallen. You found a charm: {Charms.Info(Charm.Salamander).Name}";
        }

        if (Traits?.From(enemy.Kind) is Trait learned && Traits.Learn(learned))
        {
            Sounds?.Play(Sound.QuestReady);
            news = $"{news}. Learned: {Traits.Info(learned).Name}";
        }

        if (news is not null)
        {
            Notice(news);
        }

        int line = 0;
        bool champion = enemy.Brain?.Champion is not null and not Champion.None;

        // A champion is worth two of its kind, and carries a crest.
        int earned = (Progression?.Defeated(enemy.Kind) ?? 0) + (champion ? Progression?.Defeated(enemy.Kind) ?? 0 : 0);
        if (earned > 0)
        {
            battlefield.Announce(enemy.Position + new Vector2(0, -26 - (12 * line++)), $"+{earned} XP", new Color(0.65f, 1, 0.55f));
        }

        if (Workshop is null)
        {
            return;
        }

        int bounty = Workshop.Bounty(enemy.Kind) * (champion ? championPurse : 1);
        if (champion && Satchel is not null && Workshop.Book.Items.TryGetValue(Champions.Trophy, out ItemInfo? crest))
        {
            Satchel.Add(Champions.Trophy, 1);
            battlefield.Announce(enemy.Position + new Vector2(0, -26 - (12 * line++)), $"+1 {crest.Name}", new Color(1, 0.82f, 0.32f));
        }

        battlefield.Scatter(enemy.Position + new Vector2(0, -20), (int)MathF.Round((Traits?.Fortunate(bounty) ?? bounty) * (Charms?.Fortune ?? 1)));
        foreach ((string item, int amount) in Workshop.Loot(enemy.Kind))
        {
            battlefield.Announce(enemy.Position + new Vector2(0, -26 - (12 * line++)), $"+{amount} {Workshop.Book.Items[item].Name}", new Color(0.75f, 0.9f, 1));
        }
    }

    // Champions are left for those who have found their feet.
    private void Muster() => battlefield.Seasoned = Progression?.Level >= championsFrom;

    private void Notice(string text)
    {
        notice = text;
        noticeLeft = 1.8;
    }

    private void ToggleRide()
    {
        if (Mount is null || Ride?.IsJustPressed() != true || !player.IsOnFloor())
        {
            return;
        }

        if (Mount.Mounted)
        {
            Mount.Dismount();
        }
        else if (!level.Outdoors)
        {
            Notice("There is no room to ride in here");
        }
        else if (!Mount.Ride())
        {
            Notice($"Your mount has bolted: back in {Math.Ceiling(Mount.Away)}s");
        }
        else
        {
            Sounds?.Play(Sound.Whistle);
        }

        player.ShowMount();
    }

    // Keeps the paddock, and the mount left standing where its rider got off, in step with the mount's state.
    private void ShowMounts(double delta)
    {
        if (Mount is null)
        {
            return;
        }

        if (wasMounted && !Mount.Mounted)
        {
            waitingLevel = Mount.Away > 0 ? null : level;
            waitingAt = player.Position;
        }

        wasMounted = Mount.Mounted;
        clock += delta;
        waitingMount.Visible = !Mount.Mounted && Mount.Out && Mount.Away <= 0 && waitingLevel == level;
        if (waitingMount.Visible)
        {
            waitingMount.Texture = player.MountTexture(Mount.Kind);
            waitingMount.Position = waitingAt;
            waitingMount.Frame = (int)(clock * 4) % MountSheet.Columns;
        }

        foreach (Steed steed in level.Steeds)
        {
            steed.Visible = !(Mount.Out && Mount.Kind == steed.Kind);
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        Coop?.Leave();

        // The menu outlives this scene.
        if (TrialMenu is not null)
        {
            TrialMenu.Chosen -= OnTrialChosen;
        }

        if (campaign is not null)
        {
            GetTree().AutoAcceptQuit = true;
        }

        foreach (Level other in levels.Values.Where(other => other.GetParent() is null))
        {
            other.Free();
        }

        levels.Clear();
    }

    // The wilderness takes after the areas as they are made, not as they stand after being played in, so it is built
    // from copies of their own.
    private async Task Generate()
    {
        if (Wilderness is null)
        {
            return;
        }

        Dictionary<Location, IAsset<PackedScene>?> scenes = new()
        {
            [Location.Village] = VillageScene,
            [Location.Wilds] = WildsScene,
            [Location.Frostfell] = FrostfellScene,
            [Location.Mirefen] = MirefenScene,
            [Location.Ashlands] = AshlandsScene,
            [Location.Icefall] = IcefallScene,
            [Location.Coast] = CoastScene,
            [Location.Glasslands] = GlasslandsScene,
        };
        string world = campaign?.World ?? campaign?.Id ?? string.Empty;
        foreach (Road road in Network.Roads)
        {
            if (scenes.GetValueOrDefault(road.West) is not IAsset<PackedScene> west || scenes.GetValueOrDefault(road.East) is not IAsset<PackedScene> east)
            {
                continue;
            }

            PackedScene near = await west.Load();
            PackedScene far = await east.Load();
            if (!IsInstanceValid(this) || !IsInsideTree())
            {
                return;
            }

            Level left = near.Instantiate<Level>();
            Level right = far.Instantiate<Level>();
            levels[road.Way] = Wilderness.Build(road, left, right, world);
            left.Free();
            right.Free();
        }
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

    // Nothing is stopped dead, so that a jump or a swing carries on where it was when the game resumes.
    private void OpenPause()
    {
        player.SetPhysicsProcess(false);
        prompt.Visible = false;
        pauseMenu.Open();
        Sounds?.Play(Sound.MenuSelect);
        SaveNow();
    }

    private void OnPauseClosed() => resuming = true;

    private void OnPlayerFell()
    {
        if (Fade is { Running: false })
        {
            StopFishing();
            dying = true;
            entering = null;
            prompt.Visible = false;
            Fade.Start();
        }
    }

    private async void OnAppearanceChanged(Appearance chosen)
    {
        if (Equipment is not null)
        {
            Equipment.Body = chosen.Body;
        }

        // The wardrobe chooses looks only, so what is equipped stays as it is.
        appearance = Equipment?.Dress(chosen) ?? chosen.Fitted();
        restyled = true;
        await Dress();
    }

    // What is equipped is put on as soon as it changes, wherever it was changed.
    private async void ShowGear()
    {
        if (Equipment?.Dress(appearance) is Appearance equipped && equipped != appearance)
        {
            appearance = equipped;
            await Dress(true);
        }
    }

    // Only a change of gear swaps one weapon for another by hand; a game taken up simply shows what is carried.
    private async Task Dress(bool byHand = false)
    {
        // The weapon in hand says how the player fights, whether or not there is art yet to show it.
        Appearance worn = appearance;
        player.Weapon = worn.Weapon;
        player.Shield = worn.Shield;
        player.Style = worn.Weapon.Style;
        if (Outfitter is null)
        {
            return;
        }

        // Choices can change faster than art loads; only the latest one is worn.
        int dressing = ++dressings;

        // Both are composed at once: a change of weapon is only animated once they are ready.
        Task<Texture2D> standing = Outfitter.Dress(worn);
        Task<Texture2D> sitting = Outfitter.DressRider(worn);
        Task<IArcher?> arming = Outfitter.Arm(worn);
        Texture2D dressed = await standing;
        Texture2D seated = await sitting;
        IArcher? archer = await arming;
        if (dressing == dressings && IsInstanceValid(this) && IsInsideTree())
        {
            if (byHand && worn.Weapon != shownWeapon && worn.Weapon != Weapon.None && shownWeapon != Weapon.None)
            {
                player.Exchange(dressed, seated, worn.Weapon);
            }
            else
            {
                player.Wear(dressed, seated, worn.Weapon);
            }

            player.Arm(archer);
            shownWeapon = worn.Weapon;
            portrait = dressed;
            tabs.Wear(dressed);
        }
    }

    // A doorway wins over a character standing in it, so that nobody can block a door by walking past.
    private void OfferShrine(Shrine shrine, IBuffs buffs)
    {
        prompt.Visible = true;
        prompt.Say(player.Mounted ? "R" : "E", player.Mounted ? "Dismount to pray" : "Pray at the shrine");
        if (player.Mounted || Interact?.IsJustPressed() != true || !shrine.Pray())
        {
            return;
        }

        prompt.Visible = false;
        buffs.Apply(shrine.Blessing, blessingSeconds);
        Sounds?.Play(Sound.QuestReady);
        battlefield.Announce(player.Position + new Vector2(0, -28), shrine.Blessing.ToString().ToUpperInvariant(), new Color(1, 0.9f, 0.55f));
    }

    private void Offer()
    {
        bool standing = player.IsOnFloor();
        Door? door = standing ? level.DoorAt(player.Position) : null;
        if (door is not null && levels.ContainsKey(door.Destination) && Fade is not null)
        {
            OfferDoor(door, Fade);
            return;
        }

        // The gong is not to be struck while a trial is still being fought.
        if (standing && level.StationAt(player.Position) is Station station && (station.Kind != StationKind.Gong || battlefield.CanTrial) && (station.Kind != StationKind.Altar || Delve?.Picks > 0) && MenuFor(station) is IMenu menu)
        {
            OfferStation(station, menu);
            return;
        }

        if (standing && Satchel is not null && Workshop is not null && level.FontAt(player.Position) is QueensFont font && battlefield.CanSummon)
        {
            OfferFont(font, Satchel, Workshop);
            return;
        }

        if (standing && Garden is not null && GardenMenu is not null && Workshop is not null && level.BedAt(player.Position) is GardenBed bed)
        {
            OfferBed(bed, Garden, GardenMenu, Workshop);
            return;
        }

        if (standing && Satchel is not null && Workshop is not null && level.GatherableAt(player.Position) is Gatherable plant && Workshop.Book.Items.ContainsKey(plant.Item))
        {
            OfferGathering(plant, Satchel, Workshop);
            return;
        }

        if (standing && Satchel is not null && Workshop is not null && Angler is not null && level.FishingAt(player.Position) is FishingSpot spot)
        {
            OfferFishing(spot, Angler);
            return;
        }

        if (standing && Satchel is not null && Workshop is not null && level.ChestAt(player.Position) is TreasureChest chest)
        {
            OfferChest(chest, Satchel, Workshop);
            return;
        }

        if (standing && Traits is not null && level.TomeAt(player.Position) is Tome tome)
        {
            OfferTome(tome, Traits);
            return;
        }

        if (standing && Buffs is not null && level.ShrineAt(player.Position) is Shrine shrine)
        {
            OfferShrine(shrine, Buffs);
            return;
        }

        if (standing && Satchel is not null && Workshop is not null && level.CacheAt(player.Position) is Cache buried)
        {
            OfferCache(buried, Satchel, Workshop);
            return;
        }

        if (standing && level.LeverAt(player.Position) is Lever lever)
        {
            OfferLever(lever);
            return;
        }

        if (standing && Mount is not null && level.SteedAt(player.Position) is Steed steed)
        {
            OfferSteed(steed, Mount);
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

        // Nobody chats from the saddle.
        prompt.Say(player.Mounted ? "R" : "E", player.Mounted ? $"Dismount to talk to {speaker.Name}" : $"Talk to {speaker.Name}");
        if (!player.Mounted && Interact?.IsJustPressed() == true)
        {
            Talk(npc, speaker);
        }
    }

    private IMenu? MenuFor(Station station)
        => station.Kind switch
        {
            StationKind.Anvil => ForgeMenu,
            StationKind.Cauldron => AlchemyMenu,
            StationKind.Board => BountyMenu,
            StationKind.Gong => TrialMenu,
            StationKind.Altar => DelveMenu,
            _ => ShopMenu,
        };

    private void OfferStation(Station station, IMenu menu)
    {
        prompt.Visible = true;
        prompt.Say(player.Mounted ? "R" : "E", player.Mounted ? $"Dismount to {station.Prompt.ToLowerInvariant()}" : station.Prompt);
        if (!player.Mounted && Interact?.IsJustPressed() == true)
        {
            Open(menu);
        }
    }

    private void OfferGathering(Gatherable plant, ISatchel satchel, IWorkshop workshop)
    {
        string name = workshop.Book.Items[plant.Item].Name;
        prompt.Visible = true;
        prompt.Say(player.Mounted ? "R" : "E", player.Mounted ? $"Dismount to gather {name}" : $"Gather {name}");
        if (!player.Mounted && Interact?.IsJustPressed() == true)
        {
            int found = plant.Pick();
            satchel.Add(plant.Item, found);
            sync.Gathered(location, plant);
            Sounds?.Play(Sound.Gather);
            battlefield.Announce(player.Position, $"+{found} {name}", new Color(0.75f, 0.9f, 1));
        }
    }

    private void OnSmashed(Urn urn, int breaker)
    {
        if (breaker == battlefield.Self)
        {
            Spill(urn);
        }

        sync.Smashed(location, urn, breaker);
    }

    // What was in a pot the local player broke: coins to be picked up, and whatever else goes to the satchel.
    private void Spill(Urn urn)
    {
        battlefield.Scatter(urn.Position + new Vector2(0, -10), urn.Coins);
        if (urn.Amount > 0 && Satchel is not null && Workshop?.Book.Items.TryGetValue(urn.Item, out ItemInfo? info) == true)
        {
            Satchel.Add(urn.Item, urn.Amount);
            battlefield.Announce(urn.Position, $"+{urn.Amount} {info!.Name}", new Color(0.75f, 0.9f, 1));
        }
    }

    private void OfferChest(TreasureChest chest, ISatchel satchel, IWorkshop workshop)
    {
        prompt.Visible = true;
        prompt.Say(player.Mounted ? "R" : "E", player.Mounted ? "Dismount to open the chest" : "Open the chest");
        if (player.Mounted || Interact?.IsJustPressed() != true)
        {
            return;
        }

        satchel.Loot(chest.Id);
        chest.Opened = true;
        Sounds?.Play(Sound.Chest);
        battlefield.Scatter(chest.Position + new Vector2(0, -22), chest.Coins);
        if (chest.Amount > 0 && workshop.Book.Items.TryGetValue(chest.Item, out ItemInfo? info))
        {
            satchel.Add(chest.Item, chest.Amount);
            battlefield.Announce(player.Position, $"+{chest.Amount} {info.Name}", new Color(0.75f, 0.9f, 1));
        }
    }

    private void OfferFishing(FishingSpot spot, IAngler angler)
    {
        prompt.Visible = true;
        prompt.Say(player.Mounted ? "R" : "E", player.Mounted ? "Dismount to fish" : "Cast a line");
        if (player.Mounted || Interact?.IsJustPressed() != true)
        {
            return;
        }

        fishing = spot;
        player.StopAndFace(spot.Float.X);
        fishingFrom = player.Position;
        fishingHealth = Vitals?.Health ?? 0;
        fishingWordLeft = 0;
        noticeLeft = 0;
        prompt.Visible = false;
        angler.Cast(spot.Waters, level.Outdoors && level.ColdAt(spot.Position.X) < 0.5f && Weather?.Rain > 0.5f);
        Sounds?.Play(Sound.Swing);

        // Both hands are for the rod.
        PutAway();
    }

    // The weapon is put away for as long as the hands are wanted for something else.
    private void PutAway()
    {
        if (player.Combat is { WillBeSheathed: false } combat)
        {
            combat.Stow();
            stowedForNow = true;
        }
    }

    // Only what was put away that way is taken out again: one the player had put away stays there.
    private void TakeBackOut()
    {
        if (stowedForNow)
        {
            stowedForNow = false;
            player.Combat?.Unstow();
        }
    }

    // Moving, being hurt or pressing for the menu brings the line in.
    private void Fish(double delta)
    {
        float health = Vitals?.Health ?? 0;
        bool hurt = health < fishingHealth - 1;
        fishingHealth = health;
        if (Pause?.IsJustPressed() == true || hurt || player.Mounted || !player.IsOnFloor() || player.Position.DistanceTo(fishingFrom) > 1 || (player.Combat?.Busy == true && player.Pose.Kind != PoseKind.Sheathe))
        {
            StopFishing();
            return;
        }

        FishingSpot spot = fishing!;
        FishingStep step = Angler!.Step(delta, Interact?.IsJustPressed() == true);
        fishingWordLeft = Math.Max(fishingWordLeft - delta, 0);
        switch (step.Outcome)
        {
            case FishingOutcome.Caught:
                Keep(step.Item!);
                StopFishing();
                return;
            case FishingOutcome.Scared:
                fishingWord = "Too soon: it swam off";
                fishingWordLeft = 1.4;
                break;
            case FishingOutcome.Escaped:
                fishingWord = "It got away";
                fishingWordLeft = 1.4;
                break;
        }

        line.Hold(player.Position + Hand(), spot.Float, Angler.State);
        prompt.Position = new Vector2(prompt.Position.X, 72);
        prompt.Visible = true;
        if (Angler.State == AnglerState.Bite)
        {
            prompt.Say("E", "Pull!");
        }
        else if (fishingWordLeft > 0)
        {
            prompt.Say(string.Empty, fishingWord);
        }
        else
        {
            prompt.Say(string.Empty, "Waiting for a bite");
        }
    }

    // The weapon hand of the frame being shown, from the player's feet.
    private Vector2 Hand()
    {
        IReadOnlyList<FrameAnchor> anchors = appearance.Outfit switch
        {
            Outfit.Tunic => BodyAnchors.Tunic,
            Outfit.Armor => BodyAnchors.Armor,
            Outfit.Robe => BodyAnchors.Robe,
            _ => BodyAnchors.Dress,
        };
        FrameAnchor anchor = anchors[PlayerSheet.Plan(player.Picture.Frame, appearance.Weapon, player.FacingRight, appearance.Shield != Shield.None).Pose];
        float across = player.FacingRight ? anchor.HandX - PlayerSheet.Feet.X : PlayerSheet.Feet.X - 1 - anchor.HandX;
        return new Vector2(across, anchor.HandY - PlayerSheet.Feet.Y);
    }

    private void Keep(string item)
    {
        ItemInfo info = Workshop!.Book.Items[item];
        bool first = Satchel!.Level($"catch:{item}") == 0;
        Satchel.Add(item);
        Satchel.Raise($"catch:{item}");
        line.Land(info.Icon, player.Position + new Vector2(0, -30));
        Sounds?.Play(first ? Sound.QuestReady : Sound.Gather);
        battlefield.Announce(player.Position + new Vector2(0, -12), $"+1 {info.Name}", new Color(0.75f, 0.9f, 1));
        if (first)
        {
            battlefield.Announce(player.Position + new Vector2(0, -24), "NEW CATCH", bountyColor);
        }
    }

    private void StopFishing()
    {
        if (fishing is null)
        {
            return;
        }

        fishing = null;
        Angler?.Stop();
        line.Reel();
        prompt.Position = new Vector2(prompt.Position.X, promptTop);
        prompt.Visible = false;
        TakeBackOut();
    }

    private void OfferSteed(Steed steed, IMount mount)
    {
        prompt.Visible = true;
        prompt.Say("E", $"Ride the {steed.Animal}");
        if (Interact?.IsJustPressed() == true)
        {
            mount.Choose(steed.Kind);
            mount.Ride();
            waitingLevel = null;
            wasMounted = true;
            player.ShowMount();
        }
    }

    private void OfferLever(Lever lever)
    {
        prompt.Visible = true;
        prompt.Say(player.Mounted ? "R" : "E", player.Mounted ? "Dismount to pull the lever" : "Pull the lever");
        if (!player.Mounted && Interact?.IsJustPressed() == true)
        {
            battlefield.Pull(lever);
        }
    }

    private void OfferDoor(Door door, IFade fade)
    {
        prompt.Visible = true;
        prompt.Say("E", door.Prompt);
        if (Interact?.IsJustPressed() == true)
        {
            entering = door;
            prompt.Visible = false;
            player.SetPhysicsProcess(false);
            fade.Start();
            Sounds?.Play(Sound.Door);
        }
    }

    private void Talk(Npc npc, DialogueSpeaker speaker)
    {
        listener = npc;
        player.Held = true;
        player.StopAndFace(npc.Position.X);
        npc.Attend(player.Position.X);
        prompt.Visible = false;
        DialogueSpeaker offering = Traits is null ? speaker : speaker.Teaching(Traits.Known);
        QuestGreeting? greeting = Quests?.Greet(npc.Character, offering);
        rewarded = greeting?.Completed;
        if (rewarded is not null)
        {
            Sounds?.Play(Sound.QuestComplete);
            Progression?.Completed();
        }

        dialogue.Open(npc.Character, greeting?.Speaker ?? offering, npc.Portrait());

        // Nobody chats with a blade pointed at them: the weapon is put away until the conversation ends.
        PutAway();
    }

    private void OnDialogueClosed()
    {
        resuming = true;
        listener?.Dismiss();
        listener = null;

        // Shown once the talking is over, when it can be seen to float up.
        List<string> news = [];
        if (rewarded is not null && Quests is not null)
        {
            news.Add($"Reward: {Quests.Describe(rewarded)}");
            battlefield.Announce(player.Position, "QUEST COMPLETE", new Color(1, 0.85f, 0.35f));
            rewarded = null;
        }

        if (taught is not null)
        {
            news.Add($"Learned: {taught}");
            taught = null;
        }

        if (news.Count > 0)
        {
            Notice(string.Join(". ", news));
        }

        TakeBackOut();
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

    private void Enter(Door door) => Arrive(door.Destination, levels[door.Destination].Door(door.DestinationDoor).Position);

    private void Arrive(Location destination, Vector2 at)
    {
        StopFishing();
        Level next = levels[destination];

        // A mount goes where there is room for it; at an indoor doorway it is left waiting outside.
        if (Mount?.Mounted == true && !next.Outdoors)
        {
            Mount.Dismount();
            waitingLevel = level;
            waitingAt = player.Position;
            wasMounted = false;
        }

        Location left = location;

        // A defeat on the road leads back to the end it was set out from.
        origin = Network.RoadAt(destination) is null ? null : Geography.SiteOf(location).Place;
        Show(destination);
        Signpost();
        respawnPoint = at;
        lastStood = respawnPoint;
        previousX = respawnPoint.X;
        player.LimitCamera(level.Size);
        player.Respawn(respawnPoint);
        noticeLeft = 0;
        Muster();
        battlefield.Enter(level, player);
        player.ShowMount();
        sync.Moved(Situation(true));

        // Anywhere without enemies is a place to rest.
        if (!level.Hostile)
        {
            Vitals?.Restore();
            Buffs?.End(Buff.Poison);
            Buffs?.End(Buff.Webbed);
            Mount?.Rest();
            player.Combat?.Reset();
        }

        Crossed(left, destination);
        SaveNow();
    }

    private void Show(Location place)
    {
        location = place;
        if (Network.RoadAt(place) is null)
        {
            Satchel?.Visit(place.ToString());
            Discover(place);
        }

        Level next = levels[place];
        if (next == level)
        {
            return;
        }

        RemoveChild(level);
        AddChild(next);
        MoveChild(next, background.GetIndex() + 1);
        level = next;
        level.ResetPhysicsInterpolation();
        background.Visible = level.Outdoors;
    }

    // Setting foot in an area puts it on the map, along with every area connected to it.
    private void Discover(Location place)
    {
        Location area = Geography.SiteOf(place).Place;
        foreach (Location known in Network.Neighbors(area).Prepend(area))
        {
            Satchel?.Reveal(known.ToString());
        }
    }

    // The doors of a wilderness say whether they lead on or back.
    private void Signpost()
    {
        if (Network.RoadAt(location) is not Road road)
        {
            return;
        }

        Location home = origin ?? road.East;
        foreach (Door door in level.Doors)
        {
            door.Prompt = $"{(door.Destination == home ? "Turn back to" : "Go on to")} {Network.Name(door.Destination)}";
        }
    }

    // Where a defeat in the wilderness leads back to: the door it was entered by, in the area it was entered from.
    private (Location Place, Vector2 Door)? Retreat()
    {
        // Nor is there any getting up below: it is back to the head of the winch.
        if (location == Location.Workings)
        {
            return levels.TryGetValue(Location.Cave, out Level? cave) && cave.GetNodeOrNull<Door>("Doors/Workings") is Door winch ? (Location.Cave, winch.Position) : null;
        }

        if (location == Location.Belfry)
        {
            return levels.TryGetValue(Location.Spire, out Level? tower) && tower.GetNodeOrNull<Door>("Doors/Belfry") is Door landing ? (Location.Spire, landing.Position) : null;
        }

        if (Network.RoadAt(location) is not Road road)
        {
            return null;
        }

        Location home = origin ?? road.East;
        return levels.TryGetValue(home, out Level? there) ? (home, there.Door(road.DoorIn(home)).Position) : null;
    }

    private void Revive()
    {
        StopFishing();
        Vitals?.Restore();
        Buffs?.Clear();
        Exposure?.Reset();
        player.Combat?.Reset();
        Mount?.Dismount();
        Mount?.Rest();
        waitingLevel = null;
        wasMounted = false;
        player.Held = true;

        if (location == Location.Workings && Delve?.Lose() is { Empty: false } lost)
        {
            Notice($"The haul is lost: {Spoils(lost)}");
            noticeLeft = prizeSeconds;
        }

        // There is no getting up where one fell in the wilderness: it is back to where the crossing began.
        (Location Place, Vector2 Door)? retreat = Retreat();
        if (retreat is (Location home, Vector2 door))
        {
            origin = null;
            Show(home);
            respawnPoint = door;
            player.LimitCamera(level.Size);
        }

        player.Respawn(respawnPoint);
        lastStood = respawnPoint;
        previousX = respawnPoint.X;
        // Enemies others are still fighting carry on; alone, they are all put back.
        Muster();
        battlefield.Enter(level, player, sync.Occupied(location));
        if (retreat is not null)
        {
            sync.Moved(Situation(true));
        }

        SaveNow();
    }
}
