namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Plays the real scenes with scripted input.</summary>
internal sealed class GameTests(Node testScene) : TestClass(testScene)
{
    private Game game = null!;
    private Player player = null!;
    private Level level = null!;
    private float move;
    private bool interact;
    private bool customize;
    private bool leave;
    private Equipment equipment = null!;
    private bool ride;
    private Mount mount = null!;
    private Satchel satchel = null!;
    private Buffs buffs = null!;
    private Vitals vitals = null!;
    private bool bag;
    private bool next;
    private bool drinking;
    private bool pausing;
    private bool training;
    private bool screening;
    private bool reading;
    private bool turning;
    private bool lowering;
    private bool accepting;
    private Exposure exposure = null!;
    private Progression progression = null!;
    private Traits traits = null!;
    private readonly List<Campaign> kept = [];
    private CraftingBook book = null!;
    private Campaign start = null!;
    private CampaignSession session = null!;
    private Conversation talks = null!;
    private int closes;
    private int menus;
    private readonly List<Appearance> worn = [];
    private SharedGame? coop;
    private DialogueLesson? lesson;
    private IPlayerCombat? moves;

    /// <summary>Loads a fresh game with the player's input under the test's control.</summary>
    [Setup]
    public async Task Load()
    {
        book = await Books.Load();
        bag = false;
        next = false;
        drinking = false;
        pausing = false;
        training = false;
        screening = false;
        reading = false;
        turning = false;
        lowering = false;
        accepting = false;
        kept.Clear();
        closes = menus = 0;
        start = new Campaign { Id = "test", Appearance = new Appearance { Hat = Hat.Straw } };
        move = 0;
        interact = false;
        customize = false;
        leave = false;
        ride = false;
        worn.Clear();
        coop = null;
        moves = null;
        lesson = null;
        await Open();
    }

    // Asking to close is the one save that can be asked for from outside.
    private async Task Save()
    {
        game.Notification((int)Node.NotificationWMCloseRequest);
        await Frames(3);
    }

    private async Task Open()
    {
        game = GD.Load<PackedScene>("res://Scenes/Game.tscn").Instantiate<Game>();
        player = game.GetNode<Player>("Player");
        game.GetNode<Hound>("Hound").Trail = new Trail();
        Mock<IInputAxis> axis = new Mock<IInputAxis>();
        axis.Setup(a => a.Value).Returns(() => move);
        player.Move = axis.Object;
        player.Jump = new Mock<IInput>().Object;
        player.Attack = new Mock<IInput>().Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = moves;
        Mock<IInput> use = new Mock<IInput>();
        use.Setup(i => i.IsJustPressed()).Returns(() => interact);
        game.Interact = use.Object;
        game.Fade = new Fade();
        game.CottageScene = Scene("Cottage");
        game.TavernScene = Scene("Tavern");
        game.CaveScene = Scene("Cave");
        Mock<IInput> open = new Mock<IInput>();
        open.Setup(i => i.IsJustPressed()).Returns(() => customize);
        game.Customize = open.Object;
        Mock<IOutfitter> outfitter = new Mock<IOutfitter>();
        outfitter.Setup(o => o.Dress(The<Appearance>.IsAnyValue, The<CancellationToken>.IsAnyValue))
            .Returns<Appearance, CancellationToken>((appearance, _) =>
            {
                worn.Add(appearance);
                return Task.FromResult<Texture2D>(new PlaceholderTexture2D { ResourceName = appearance.Weapon.ToString() });
            });
        outfitter.Setup(o => o.Arm(The<Appearance>.IsAnyValue, The<CancellationToken>.IsAnyValue))
            .Returns(Task.FromResult<IArcher?>(null));
        outfitter.Setup(o => o.DressRider(The<Appearance>.IsAnyValue, The<CancellationToken>.IsAnyValue))
            .Returns(Task.FromResult<Texture2D>(new PlaceholderTexture2D { ResourceName = "Seated" }));
        game.Outfitter = outfitter.Object;
        mount = new Mount();
        game.Mount = mount;
        player.Mount = mount;
        player.MountAnimator = new MountAnimator();
        Mock<IInput> saddle = new Mock<IInput>();
        saddle.Setup(i => i.IsJustPressed()).Returns(() => ride);
        game.Ride = saddle.Object;
        satchel = new Satchel();
        buffs = new Buffs();
        vitals = new Vitals();
        Workshop workshop = new(satchel, buffs);
        game.Satchel = satchel;
        game.Buffs = buffs;
        game.Vitals = vitals;
        game.Workshop = workshop;
        Mock<IRecipeLibrary> recipes = new Mock<IRecipeLibrary>();
        recipes.Setup(r => r.Load(The<CancellationToken>.IsAnyValue)).Returns(Task.FromResult(book));
        game.Recipes = recipes.Object;
        Mock<ICampaignStore> campaigns = new Mock<ICampaignStore>();
        campaigns.Setup(c => c.Save(The<Campaign>.IsAnyValue, The<CancellationToken>.IsAnyValue))
            .Returns<Campaign, CancellationToken>((campaign, _) =>
            {
                kept.Add(campaign);
                return Task.CompletedTask;
            });
        game.Campaigns = campaigns.Object;
        session = new CampaignSession { Current = start };
        game.Session = session;
        talks = new Conversation();
        game.Talks = talks;
        Mock<IGameWindow> window = new Mock<IGameWindow>();
        window.Setup(w => w.Close()).Callback(() => closes++);
        game.View = window.Object;
        Mock<ISceneAsset> menu = new Mock<ISceneAsset>();
        menu.Setup(m => m.Open()).Returns(() =>
        {
            menus++;
            return Task.CompletedTask;
        });
        game.MenuScene = menu.Object;
        progression = new Progression(satchel);
        game.Progression = progression;
        traits = new Traits(satchel, progression);
        game.Traits = traits;
        Mock<IInput> learn = new Mock<IInput>();
        learn.Setup(i => i.IsJustPressed()).Returns(() => training);
        game.OpenTraits = learn.Object;
        game.OpenScreens = Held(() => screening);
        game.OpenJournal = Held(() => reading);
        game.RecipesMenu = new RecipesMenu(workshop, satchel);
        TabScreen tabbed = game.GetNode<TabScreen>("Hud/Tabs");
        tabbed.Toggle = Held(() => screening);
        tabbed.TraitsKey = Held(() => training);
        tabbed.InventoryKey = Held(() => bag);
        tabbed.JournalKey = Held(() => reading);
        tabbed.Back = Held(() => leave);
        tabbed.Right = Held(() => turning);
        tabbed.Down = Held(() => lowering);
        tabbed.WardrobeKey = Held(() => customize);
        tabbed.Customizer = new Customizer(new Palette());
        tabbed.Accept = Held(() => accepting);
        Charms charms = new(satchel, progression);
        game.Charms = charms;
        BountyBoard bounties = new(satchel, charms);
        game.Bounties = bounties;
        game.BountyMenu = new BountyMenu(bounties);
        game.ForgeMenu = new ForgeMenu(workshop, satchel);
        game.AlchemyMenu = new AlchemyMenu(workshop, satchel);
        equipment = new Equipment(satchel);
        game.Equipment = equipment;
        game.GearMenu = new GearMenu(equipment);
        game.ShopMenu = new ShopMenu(workshop, satchel, charms, equipment);
        game.CharacterSheet = new CharacterSheet(vitals, progression, traits, satchel, workshop, charms, buffs, mount, equipment);
        game.SatchelMenu = new SatchelMenu(workshop, satchel, charms);
        Mock<IInput> open2 = new Mock<IInput>();
        open2.Setup(i => i.IsJustPressed()).Returns(() => bag);
        game.OpenSatchel = open2.Object;
        Garden garden = new(satchel);
        game.Garden = garden;
        game.GardenMenu = new GardenMenu(garden, workshop, satchel);
        Trials trials = new(satchel, charms);
        game.Trials = trials;
        game.TrialMenu = new TrialMenu(trials);
        Delve delve = new(satchel, vitals) { Roll = _ => 0 };
        game.Delve = delve;
        game.DelveMenu = new DelveMenu(delve);
        Bestiary bestiary = new(satchel);
        game.Bestiary = bestiary;
        game.BestiaryMenu = new BestiaryMenu(bestiary);
        game.GetNode<Battlefield>("Battlefield").Gauntlet = new Gauntlet();
        Mock<IInput> cycle = new Mock<IInput>();
        cycle.Setup(i => i.IsJustPressed()).Returns(() => next);
        game.NextItem = cycle.Object;
        Mock<IInput> halt = new Mock<IInput>();
        halt.Setup(i => i.IsJustPressed()).Returns(() => pausing);
        game.Pause = halt.Object;
        MenuScreen menuScreen = game.GetNode<MenuScreen>("Hud/Menu");
        Mock<IInput> closeMenu = new Mock<IInput>();
        closeMenu.Setup(i => i.IsJustPressed()).Returns(() => leave);
        menuScreen.Back = closeMenu.Object;
        game.WildsScene = Scene("Wilds");
        game.BarrowScene = Scene("Barrow");
        game.FrostfellScene = Scene("Frostfell");
        game.MirefenScene = Scene("Mirefen");
        game.SpireScene = Scene("Spire");
        game.AshlandsScene = Scene("Ashlands");
        game.WorkingsScene = Scene("Workings");
        game.GarrisonScene = Scene("Garrison");
        game.ExchangeScene = Scene("Exchange");
        game.KilnScene = Scene("Kiln");
        game.OrreryScene = Scene("Orrery");
        game.BelfryScene = Scene("Belfry");
        game.IcefallScene = Scene("Icefall");
        game.CoastScene = Scene("Coast");
        game.GlasslandsScene = Scene("Glasslands");
        game.LonghouseScene = Scene("Longhouse");
        game.LighthouseScene = Scene("Lighthouse");
        game.GlassworksScene = Scene("Glassworks");
        game.Wilderness = new WildernessBuilder(new WildernessPlanner(), new BlendedTiles());
        game.VillageScene = Scene("Level");
        game.PitScene = Scene("Pit");
        exposure = new Exposure();
        game.Exposure = exposure;
        Mock<IDialogueLibrary> library = new Mock<IDialogueLibrary>();
        library.Setup(l => l.Load(The<CancellationToken>.IsAnyValue)).Returns(Task.FromResult(Script("smith", "village_cat", "farmer", "miner")));
        game.Dialogue = library.Object;
        DialogueBox box = game.GetNode<DialogueBox>("Hud/Dialogue");
        box.Conversation = new Conversation();
        Mock<IInput> back = new Mock<IInput>();
        back.Setup(i => i.IsJustPressed()).Returns(() => leave);
        box.Back = back.Object;
        if (coop is not null)
        {
            game.Coop = coop;
            CoopSync sync = game.GetNode<CoopSync>("Coop");
            sync.Session = coop;
            sync.Roster = new LevelRoster();
        }

        TestScene.AddChild(game);
        level = game.GetNode<Level>("Level");
        await Frames(30);
    }

    /// <summary>Removes the game.</summary>
    [Cleanup]
    public void Unload() => game.Free();

    /// <summary>A joiner arrives by the host, and their character there is saved as a visit.</summary>
    [Test]
    public async Task BringsAJoinerToTheHost()
    {
        coop = new SharedGame { Role = CoopRole.Guest, Self = 2, Welcome = new Welcome { World = "theirs", Location = (int)Location.Cottage, X = 300, Y = 316 } };
        kept.Clear();

        await Reopen(new Campaign { Id = "theirs", World = "theirs", Location = Location.Wilds, Riding = true });

        game.Level.Name.ToString().ShouldBe("Cottage");
        player.Position.X.ShouldBe(300, 2);
        mount.Mounted.ShouldBeFalse();
        (kept[^1].World, kept[^1].Location).ShouldBe(("theirs", Location.Cottage));
        coop.Of(Packet.BodyOneofCase.Moved)[^1].Moved.Location.ShouldBe((int)Location.Cottage);
    }

    /// <summary>With others in the game, a menu takes only this player out of the fight.</summary>
    [Test]
    public async Task GoesOnForOthersWhilePaused()
    {
        coop = new SharedGame { Role = CoopRole.Host, Port = 1 };
        await Reopen(start);
        Battlefield battlefield = game.GetNode<Battlefield>("Battlefield");
        pausing = true;
        await Frames(2);
        pausing = false;
        await Frames(2);
        battlefield.Paused.ShouldBeTrue();

        coop.Include(2);
        coop.Happen(new CoopEvent { Kind = CoopEventKind.Arrived, Player = 3 });
        buffs.Apply(Buff.Strength, 60);
        double left = buffs.Remaining(Buff.Strength);
        await Frames(10);

        (battlefield.Paused, battlefield.Away, battlefield.Shared).ShouldBe((false, true, true));
        buffs.Remaining(Buff.Strength).ShouldBeLessThan(left);
        Welcome welcome = coop.Admitted.ShouldHaveSingleItem();
        (welcome.World, welcome.Location).ShouldBe(("test", (int)Location.Village));
    }

    /// <summary>A plant picked in a shared game is picked for everyone.</summary>
    [Test]
    public async Task SharesWhatIsGathered()
    {
        coop = new SharedGame { Role = CoopRole.Host, Port = 1 };
        coop.Include(2);
        SavedPoint by = new() { X = 300, Y = 358 };
        await Reopen(new Campaign { Id = "older", Location = Location.Wilds, Position = by, Checkpoint = by });

        interact = true;
        await Frames(2);
        interact = false;

        Gathering gathered = coop.Of(Packet.BodyOneofCase.Gathering)[0].Gathering;
        (gathered.Location, gathered.Plant).ShouldBe(((int)Location.Wilds, "Redleaf0"));
        gathered.Seconds.ShouldBeGreaterThan(0);
    }

    /// <summary>When the host's game ends the joiner's character is saved and the reason taken to the menu.</summary>
    [Test]
    public async Task ReturnsToTheMenuWhenTheSharedGameEnds()
    {
        coop = new SharedGame { Role = CoopRole.Guest, Self = 2, Welcome = new Welcome { World = "theirs", X = 100, Y = 358 } };
        await Reopen(new Campaign { Id = "theirs", World = "theirs" });
        satchel.Earn(5);
        kept.Clear();

        coop.Happen(new CoopEvent { Kind = CoopEventKind.Ended, Reason = "The host closed the game" });
        await Frames(5);

        (menus, coop.Farewell).ShouldBe((1, "The host closed the game"));
        kept.ShouldHaveSingleItem().Satchel.Coins.ShouldBe(5);
    }

    /// <summary>Leaving the game leaves the shared one too.</summary>
    [Test]
    public async Task LeavesTheSharedGameWithTheGame()
    {
        coop = new SharedGame { Role = CoopRole.Host, Port = 1 };
        await Reopen(start);
        PauseScreen screen = game.GetNode<PauseScreen>("Hud/Pause");

        screen.Find<Button>("MainMenu").EmitSignal(BaseButton.SignalName.Pressed);

        coop.Leaves.ShouldBe(1);
        coop.Role.ShouldBe(CoopRole.Alone);
    }

    /// <summary>A campaign is saved as soon as it is taken up, so that it can be continued.</summary>
    [Test]
    public void SavesACampaignAsItStarts()
    {
        kept.ShouldNotBeEmpty();
        Campaign first = kept[0];

        (first.Id, first.Location, first.Appearance.Hat).ShouldBe(("test", Location.Village, Hat.Straw));
        first.Position!.X.ShouldBe(level.SpawnPoint.X, 1);
        first.Saved.ShouldBeGreaterThan(DateTimeOffset.Now.AddMinutes(-1));
        session.Current!.Id.ShouldBe("test");
        game.GetNode<ColorRect>("Hud/Shade").Color.A.ShouldBe(0);
        game.GetTree().AutoAcceptQuit.ShouldBeFalse();
    }

    /// <summary>Pausing saves where the player stands, how they are and what they have.</summary>
    [Test]
    public async Task SavesOnPausing()
    {
        move = 1;
        await Frames(30);
        move = 0;
        await Frames(30);
        vitals.Damage(30);
        satchel.Earn(12);
        talks.Recall(["smith"]);

        pausing = true;
        await Frames(2);

        Campaign latest = kept[^1];
        latest.Position!.X.ShouldBe(player.Position.X, 1);
        (latest.Health, latest.Satchel.Coins).ShouldBe((70, 12));
        latest.Met.ShouldBe(["smith"]);
    }

    /// <summary>The game is saved before the window is closed.</summary>
    [Test]
    public async Task SavesBeforeTheWindowCloses()
    {
        satchel.Earn(3);
        kept.Clear();

        game.Notification((int)Node.NotificationWMCloseRequest);
        game.Notification((int)Node.NotificationWMCloseRequest);
        await Frames(2);

        kept.ShouldHaveSingleItem().Satchel.Coins.ShouldBe(3);
        closes.ShouldBe(1);
    }

    /// <summary>Quitting from the pause menu saves first, and leaving for the main menu does too.</summary>
    [Test]
    public async Task SavesOnLeavingFromThePauseMenu()
    {
        PauseScreen screen = game.GetNode<PauseScreen>("Hud/Pause");
        kept.Clear();
        screen.Find<Button>("Quit").EmitSignal(BaseButton.SignalName.Pressed);
        screen.Find<Button>("Quit").EmitSignal(BaseButton.SignalName.Pressed);

        (kept.Count, closes, menus).ShouldBe((1, 1, 0));

        await Reopen(start);
        screen = game.GetNode<PauseScreen>("Hud/Pause");
        kept.Clear();
        screen.Find<Button>("MainMenu").EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(5);

        (kept.Count, closes, menus).ShouldBe((1, 0, 1));
    }

    /// <summary>Closing the window is left to the engine again once the game is gone.</summary>
    [Test]
    public async Task HandsBackTheWindowsClosing()
    {
        game.GetParent().RemoveChild(game);

        game.GetTree().ShouldBeNull();
        ((SceneTree)Engine.GetMainLoop()).AutoAcceptQuit.ShouldBeTrue();
        TestScene.AddChild(game);
        await Frames(2);
    }

    /// <summary>A saved campaign puts the player, and everything about them, back as they were.</summary>
    [Test]
    public async Task ResumesWhereItWasLeft()
    {
        await Reopen(new Campaign
        {
            Id = "older",
            Location = Location.Cottage,
            Position = new SavedPoint { X = 300, Y = 316 },
            Style = PlayStyle.Mage,
            Health = 40,
            Mana = 25,
            Mount = MountKind.Wolf,
            MountLocation = Location.Village,
            MountPosition = new SavedPoint { X = 200, Y = 320 },
            Met = ["farmer"],
            Satchel = new SatchelState { Coins = 8, Looted = ["somewhere"] },
        });

        game.Level.Name.ToString().ShouldBe("Cottage");
        player.Position.X.ShouldBe(300, 2);
        player.Style.ShouldBe(PlayStyle.Mage);
        (player.Weapon, satchel.Equipped?.Weapon).ShouldBe((Weapon.Staff, Weapon.Staff));
        equipment.Owned(GearPiece.Of(Weapon.Sword)).ShouldBeTrue();
        await Save();
        (kept[^1].Style, kept[^1].Appearance.Weapon).ShouldBe(((PlayStyle?)null, Weapon.Staff));
        vitals.Health.ShouldBe(40);
        vitals.Mana.ShouldBeInRange(25, 40);
        (mount.Kind, mount.Out, mount.Mounted).ShouldBe((MountKind.Wolf, true, false));
        (satchel.Coins, satchel.Looted("somewhere")).ShouldBe((8, true));
        talks.Met.ShouldBe(["farmer"]);
        game.GetNode<CanvasItem>("Background").Visible.ShouldBeFalse();
        Campaign latest = kept[^1];
        (latest.Id, latest.Location, latest.MountLocation, latest.MountPosition!.X).ShouldBe(("older", Location.Cottage, Location.Village, 200));
    }

    /// <summary>A rider resumes in the saddle.</summary>
    [Test]
    public async Task ResumesInTheSaddle()
    {
        await Reopen(new Campaign { Id = "older", Mount = MountKind.Boar, Riding = true });

        (mount.Kind, mount.Mounted).ShouldBe((MountKind.Boar, true));
        kept[^1].Riding.ShouldBeTrue();
    }

    /// <summary>In enemy country a save resumes from the checkpoint, not from among the enemies.</summary>
    [Test]
    public async Task SavesTheCheckpointWhereThereAreEnemies()
    {
        await Reopen(new Campaign { Id = "older", Location = Location.Wilds });
        Vector2 arrival = player.Position;
        move = 1;
        await Frames(20);
        move = 0;
        await Frames(10);
        kept.Clear();

        pausing = true;
        await Frames(2);

        player.Position.X.ShouldBeGreaterThan(arrival.X + 10);
        kept[^1].Position.ShouldBe(kept[^1].Checkpoint);
        kept[^1].Position!.X.ShouldBeLessThan(player.Position.X - 10);
    }

    /// <summary>A saved spot that is no longer within the level gives way to the starting one.</summary>
    [Test]
    public async Task IgnoresASpotOutsideTheLevel()
    {
        SavedPoint outside = new() { X = -500, Y = 9000 };

        await Reopen(new Campaign { Id = "older", Position = outside, Checkpoint = outside });

        player.Position.X.ShouldBe(game.Level.SpawnPoint.X, 1);
        player.IsOnFloor().ShouldBeTrue();
    }

    /// <summary>A save made after a defeat is of the player already recovered.</summary>
    [Test]
    public void SavesADefeatAsRecovered()
    {
        vitals.Damage(vitals.Max);
        kept.Clear();

        game.Notification((int)Node.NotificationWMCloseRequest);

        (kept[^1].Health, kept[^1].Riding).ShouldBe((vitals.Max, false));
        kept[^1].Position.ShouldBe(kept[^1].Checkpoint);
    }

    /// <summary>Coins still lying about are counted into the save.</summary>
    [Test]
    public void SavesCoinsStillLyingAbout()
    {
        game.GetNode<Battlefield>("Battlefield").Scatter(player.Position + new Vector2(200, -40), 9);
        satchel.Earn(1);
        kept.Clear();

        game.Notification((int)Node.NotificationWMCloseRequest);

        kept[^1].Satchel.Coins.ShouldBe(10);
    }

    private async Task Reopen(Campaign campaign)
    {
        game.Free();
        start = campaign;
        kept.Clear();
        closes = menus = 0;
        await Open();
    }

    /// <summary>The player starts standing on the ground at the spawn point.</summary>
    [Test]
    public void StandsAtSpawn()
    {
        player.IsOnFloor().ShouldBeTrue();
        player.Position.X.ShouldBe(level.SpawnPoint.X, 1);
        player.Position.Y.ShouldBe(level.SpawnPoint.Y, 2);
    }

    /// <summary>Steering moves the player and turns the sprite.</summary>
    [Test]
    public async Task RunsAndTurns()
    {
        move = 1;
        await Frames(30);
        float right = player.Position.X;
        right.ShouldBeGreaterThan(level.SpawnPoint.X + 40);
        player.GetNode<Sprite2D>("Sprite").FlipH.ShouldBeFalse();

        move = -1;
        await Frames(20);

        player.Position.X.ShouldBeLessThan(right);
        player.GetNode<Sprite2D>("Sprite").FlipH.ShouldBeTrue();
    }

    /// <summary>The level's left edge is a wall.</summary>
    [Test]
    public async Task StopsAtTheLevelEdge()
    {
        move = -1;
        await Frames(60);

        player.Position.X.ShouldBeGreaterThan(0);
    }

    /// <summary>Falling out of the level returns the player to the last checkpoint passed.</summary>
    [Test]
    public async Task ReturnsToCheckpointAfterFalling()
    {
        Marker2D camp = level.GetNode<Marker2D>("Checkpoints/Camp");
        player.Position = camp.Position + new Vector2(20, 0);
        await Frames(10);

        player.Position = new Vector2(camp.Position.X + 30, level.KillHeight + 10);
        await Frames(30);

        player.Position.X.ShouldBe(camp.Position.X, 1);
        player.IsOnFloor().ShouldBeTrue();
    }

    /// <summary>Checkpoints also count when passed walking west.</summary>
    [Test]
    public async Task RemembersCheckpointsPassedWestward()
    {
        Marker2D camp = level.GetNode<Marker2D>("Checkpoints/Camp");
        player.Position = level.GetNode<Marker2D>("Checkpoints/Heights").Position + new Vector2(20, 0);
        await Frames(5);
        player.Position = camp.Position - new Vector2(20, 0);
        await Frames(5);

        player.Position = new Vector2(player.Position.X, level.KillHeight + 10);
        await Frames(30);

        player.Position.X.ShouldBe(camp.Position.X, 1);
    }

    /// <summary>Each doorway outside leads in to a standing spot, and the same key leads back out.</summary>
    [Test]
    public async Task GoesThroughEveryDoorAndBack()
    {
        (string Door, string Inside, string Arrival)[] routes =
        [
            ("Cottage", "Cottage", "Exit"), ("Tavern", "Tavern", "Exit"), ("Garrison", "Garrison", "Exit"), ("Exchange", "Exchange", "Exit"), ("CaveWest", "Cave", "West"), ("CaveEast", "Cave", "East"),
        ];
        Level village = level;

        foreach ((string door, string inside, string arrival) in routes)
        {
            player.Position = village.Door(door).Position;
            await Frames(10);
            await Use();

            game.Level.Name.ToString().ShouldBe(inside);
            player.Position.X.ShouldBe(game.Level.Door(arrival).Position.X, 1, door);
            player.IsOnFloor().ShouldBeTrue(door);
            game.GetNode<CanvasItem>("Background").Visible.ShouldBeFalse();
            player.GetNode<Camera2D>("Camera").LimitRight.ShouldBe(game.Level.Size.X);

            await Use();

            game.Level.ShouldBeSameAs(village);
            player.Position.X.ShouldBe(village.Door(door).Position.X, 1, door);
            player.IsOnFloor().ShouldBeTrue(door);
            game.GetNode<CanvasItem>("Background").Visible.ShouldBeTrue();
        }
    }

    /// <summary>The prompt shows only in a doorway, and the key does nothing elsewhere.</summary>
    [Test]
    public async Task OffersADoorOnlyInItsDoorway()
    {
        PromptBanner prompt = game.GetNode<PromptBanner>("Hud/Prompt");
        await Use();
        prompt.Visible.ShouldBeFalse();
        game.Level.ShouldBeSameAs(level);

        player.Position = level.Door("Tavern").Position;
        await Frames(10);

        prompt.Visible.ShouldBeTrue();
        Offered().ShouldBe("E: Enter the tavern");
    }

    /// <summary>Falling into a cave pool returns the player to the last cave checkpoint.</summary>
    [Test]
    public async Task ReturnsToACaveCheckpointAfterFalling()
    {
        player.Position = level.Door("CaveWest").Position;
        await Frames(10);
        await Use();
        Marker2D pool = game.Level.GetNode<Marker2D>("Checkpoints/Pool");
        player.Position = pool.Position + new Vector2(30, 0);
        await Frames(10);

        player.Position = new Vector2(player.Position.X + 40, game.Level.KillHeight + 10);
        await Frames(30);

        player.Position.X.ShouldBe(pool.Position.X, 1);
        player.IsOnFloor().ShouldBeTrue();
    }

    /// <summary>The saved appearance is worn from the start.</summary>
    [Test]
    public void WearsTheSavedAppearance()
    {
        worn.ShouldBe([new Appearance { Hat = Hat.Straw }]);
        player.GetNode<Sprite2D>("Sprite").Texture.ShouldNotBeNull();
    }

    /// <summary>The wardrobe key holds the player still in the wardrobe, wears each change and saves on closing.</summary>
    [Test]
    public async Task CustomizesAndSaves()
    {
        TabScreen tabbed = game.GetNode<TabScreen>("Hud/Tabs");
        await Frames(5);
        await PressKey(down => customize = down);
        ShownTab().ShouldBe(ScreenTab.Wardrobe);
        ((WardrobePage)tabbed.FindChild("WardrobePage", true, false)).Inside.ShouldBeTrue();
        Vector2 before = player.Position;
        move = 1;
        await Frames(10);
        player.Position.ShouldBe(before);
        int saves = kept.Count;

        tabbed.FindChild("HairForward", true, false).EmitSignal(Button.SignalName.Pressed);
        await Frames(2);
        tabbed.FindChild("Dismiss", true, false).EmitSignal(Button.SignalName.Pressed);
        await Frames(10);

        Appearance chosen = new() { Hat = Hat.Straw, Hair = HairStyle.Long };
        worn[^1].ShouldBe(chosen);
        kept.Count.ShouldBeGreaterThan(saves);
        kept[^1].Appearance.ShouldBe(chosen);
        ShownTab().ShouldBeNull();
        player.Position.X.ShouldBeGreaterThan(before.X);
    }

    /// <summary>A character within reach is offered, and talking holds the player while both face each other.</summary>
    [Test]
    public async Task TalksToACharacter()
    {
        Npc smith = level.GetNode<Npc>("Npcs/Blacksmith");
        DialogueBox box = game.GetNode<DialogueBox>("Hud/Dialogue");
        player.Position = smith.Position + new Vector2(24, 0);
        PlayerCombat combat = new(vitals);
        player.Combat = combat;
        await Frames(10);
        Offered().ShouldBe("E: Talk to smith");

        interact = true;
        await Frames(1);
        await Frames(1);
        interact = false;

        box.Visible.ShouldBeTrue();
        player.Held.ShouldBeTrue();
        await Frames(30);
        combat.Sheathed.ShouldBeTrue();
        player.Picture.Frame.ShouldBeInRange(PlayerSheet.Stowed, PlayerSheet.SwitchStart - 1);
        player.GetNode<Sprite2D>("Sprite").Frame.ShouldBe(player.Picture.Frame + PlayerSheet.FarSide);
        player.GetNode<Sprite2D>("Sprite").Texture.ResourceName.ShouldBe("Sword");
        player.GetNode<Sprite2D>("Sprite").FlipH.ShouldBeTrue();
        smith.GetNode<Sprite2D>("Sprite").FlipH.ShouldBeFalse();
        game.GetNode<CanvasItem>("Hud/Combat").Visible.ShouldBeFalse();
        game.GetNode<PromptBanner>("Hud/Prompt").Visible.ShouldBeFalse();
        float before = player.Position.X;
        move = 1;
        customize = true;
        await Frames(10);
        player.Position.X.ShouldBe(before, 0.5);
        ShownTab().ShouldBeNull();
        customize = false;

        leave = true;
        await Frames(2);
        leave = false;
        await Frames(10);

        player.Held.ShouldBeFalse();
        await Frames(30);
        combat.Sheathed.ShouldBeFalse();
        player.Position.X.ShouldBeGreaterThan(before);
        game.GetNode<CanvasItem>("Hud/Combat").Visible.ShouldBeTrue();
    }

    /// <summary>A quest is taken on in conversation, tracked, reported and rewarded, with marks and sounds.</summary>
    [Test]
    public async Task RunsAQuestFromStartToFinish()
    {
        List<Sound> heard = UseQuests();
        Npc smith = level.GetNode<Npc>("Npcs/Blacksmith");
        DialogueBox box = game.GetNode<DialogueBox>("Hud/Dialogue");
        CombatHud hud = game.GetNode<CombatHud>("Hud/Combat");
        await Frames(3);
        smith.Marker.ShouldBe(QuestState.Offered);
        hud.Find<Control>("Quests").Visible.ShouldBeFalse();
        player.Position = smith.Position + new Vector2(24, 0);
        await Frames(10);

        await Use();
        box.Visible.ShouldBeTrue();
        await Reply(box, 0);
        await Finish(box);

        satchel.Tracked("herbs").ShouldBe(0);
        heard.ShouldContain(Sound.QuestAccept);
        Offered().ShouldBe("New quest: The herbs");
        smith.Marker.ShouldBe(QuestState.Active);
        HudText("Quest0").ShouldBe("The herbs");
        HudText("Progress0").ShouldBe("Count herbs 0 / 3");

        satchel.Add("redleaf", 3);
        await Frames(3);

        heard.ShouldContain(Sound.QuestReady);
        smith.Marker.ShouldBe(QuestState.Ready);
        HudText("Progress0").ShouldBe("Return the herbs");
        Offered().ShouldBe("The herbs: return the herbs");

        await Frames(150);
        int healing = satchel.Count("healing");
        await Use();
        box.Visible.ShouldBeTrue();
        heard.ShouldContain(Sound.QuestComplete);
        await Finish(box);

        satchel.Completed("herbs").ShouldBeTrue();
        satchel.Count("healing").ShouldBe(healing + 2);
        Offered().ShouldBe("Reward: 2 x Healing draught");
        hud.Find<Control>("Quests").Visible.ShouldBeFalse();
        kept[^1].Satchel.Completed.ShouldBe(["herbs"]);
    }

    /// <summary>Fallen enemies count towards a quest.</summary>
    [Test]
    public async Task CountsTheFallenTowardsAQuest()
    {
        UseQuests();
        satchel.Complete("herbs");
        satchel.Track("bones", 0);
        ArmPlayer();
        await Cross("Wilds");
        Enemy target = game.Level.Enemies.First(enemy => enemy.Kind == EnemyKind.Skeleton);
        foreach (Enemy enemy in game.Level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        await Frames(5);
        target.Take(new Hit(target.Brain!.Health - 1, HitKind.Light, 0));
        player.Position = target.Position + new Vector2(-60, 0);
        player.Motor!.Face(true);
        await Frames(2);

        game.GetNode<Battlefield>("Battlefield").ThrowFlask(40);
        await Frames(60);

        satchel.Tracked("bones").ShouldBe(1);
        HudText("Progress0").ShouldBe("Count bones 1 / 2");
    }

    /// <summary>Enough experience is a new level, which is announced, and traits take effect at once.</summary>
    [Test]
    public async Task LevelsUpAndTrainsATrait()
    {
        await Frames(3);
        satchel.Train(60);
        await Frames(3);
        HudText("Level").ShouldBe("Level 2");
        Offered().ShouldBe("Level 2");

        traits.Learn(Trait.Vigor);
        traits.Learn(Trait.Warding);
        training = true;
        await Frames(1);
        training = false;
        await Frames(3);
        ShownTab().ShouldBe(ScreenTab.Traits);
        game.GetNode<TabScreen>("Hud/Tabs").FindChild("TraitsPage", true, false).ShouldBeOfType<TraitsPage>().Focus.ShouldBe(TraitFocus.Paths);
        traits.Train(Trait.Vigor).ShouldBeTrue();
        traits.Train(Trait.Warding).ShouldBeTrue();
        await Frames(3);

        (vitals.Max, vitals.Health).ShouldBe((120, 120));
        game.GetNode<Battlefield>("Battlefield").Boons.Taken.ShouldBe(0.9f, 0.001f);
        player.Traits.Has(Trait.Warding).ShouldBeTrue();

        traits.Untrain(Trait.Vigor).ShouldBeTrue();
        await Frames(3);

        (vitals.Max, vitals.Health).ShouldBe((100, 100));
        player.Traits.ShouldBe(default);
    }

    /// <summary>A campaign resumes with what its traits add, so that health above the usual most is kept.</summary>
    [Test]
    public async Task ResumesWithItsTraits()
    {
        await Reopen(new Campaign { Id = "older", Health = 115, Satchel = new SatchelState { Experience = 1000, Traits = ["Vigor"] } });
        await Frames(3);

        (vitals.Max, vitals.Health).ShouldBe((120, 115));
        HudText("Level").ShouldBe("Level 6");
    }

    /// <summary>A felled foe is worth experience.</summary>
    [Test]
    public async Task EarnsExperienceFromTheFallen()
    {
        ArmPlayer();
        await Cross("Wilds");
        Battlefield battlefield = game.GetNode<Battlefield>("Battlefield");
        Enemy target = game.Level.Enemies.First(enemy => enemy.Kind == EnemyKind.Skeleton);

        battlefield.Reward(battlefield.IndexOf(target));

        satchel.Experience.ShouldBe(20);
    }

    /// <summary>Poison wears health down to the last point but no further, and an antidote ends it.</summary>
    [Test]
    public async Task SuffersPoisonUntilCured()
    {
        ArmPlayer();
        await Frames(5);
        vitals.Damage(98.5f);
        buffs.Apply(Buff.Poison, 60);

        await Frames(90);

        vitals.Health.ShouldBe(1, 0.001);
        HudText("Effects").ShouldContain("Poison");

        satchel.Restore(new SatchelState { Items = new() { ["antidote"] = 1 }, Selected = "antidote" });
        drinking = true;
        await Frames(1);
        drinking = false;
        await Frames(36);

        buffs.Remaining(Buff.Poison).ShouldBe(0);
        vitals.Health.ShouldBe(16, 0.001);
    }

    /// <summary>The journal key opens the screens at the journal, and closes them again.</summary>
    [Test]
    public async Task OpensTheJournal()
    {
        UseQuests();
        await Frames(5);

        await PressKey(held => reading = held);
        ShownTab().ShouldBe(ScreenTab.Journal);

        await PressKey(held => reading = held);
        ShownTab().ShouldBeNull();
        game.GetNode<PauseScreen>("Hud/Pause").Visible.ShouldBeFalse();
    }

    /// <summary>A doorway is offered ahead of a character standing by it.</summary>
    [Test]
    public async Task PrefersADoorToACharacter()
    {
        Npc cat = level.GetNode<Npc>("Npcs/Cat");
        player.Position = level.Door("Cottage").Position + new Vector2(16, 0);
        cat.Reaches(player.Position).ShouldBeTrue();
        await Frames(10);

        Offered().ShouldBe("E: Enter the cottage");
    }

    /// <summary>Nothing is offered away from every door and character.</summary>
    [Test]
    public async Task OffersNothingInTheOpen()
    {
        await Use();

        game.GetNode<PromptBanner>("Hud/Prompt").Visible.ShouldBeFalse();
        game.GetNode<CanvasItem>("Hud/Dialogue").Visible.ShouldBeFalse();
    }

    /// <summary>Befriended, the village dog leaves the lane, comes along and smells out what is buried.</summary>
    [Test]
    public async Task DigsUpWhatTheHoundSmellsOut()
    {
        ArmPlayer();
        Npc dog = level.Npcs.First(npc => npc.Character == "dog");
        Cache cache = level.Caches.First();
        player.Position = cache.Position + new Vector2(-70, -2);
        await Frames(10);
        Hound hound = game.GetNode<Hound>("Hound");
        (hound.Visible, dog.Visible, cache.Found).ShouldBe((false, true, false));
        cache.Reaches(cache.Position).ShouldBeFalse();

        satchel.Raise(Hounds.Befriended);
        await Frames(240);

        (hound.Visible, dog.Visible, dog.Away, cache.Found).ShouldBe((true, false, true, true));
        player.Position = cache.Position + new Vector2(0, -2);
        await Frames(20);
        Offered().ShouldBe("E: Dig here");
        int carried = satchel.Count(cache.Item);
        await Use();
        cache.Dug.ShouldBeTrue();
        satchel.Looted(cache.Id).ShouldBeTrue();
        satchel.Count(cache.Item).ShouldBe(carried + cache.Amount);
    }

    /// <summary>A chest opens once, gives what is in it, and stays open in the saved game.</summary>
    [Test]
    public async Task OpensATreasureChest()
    {
        ArmPlayer();
        TreasureChest chest = level.Chests.Single();
        int healing = satchel.Count("healing");
        player.Position = chest.Position + new Vector2(0, -2);
        await Frames(20);
        player.Position.Y.ShouldBe(chest.Position.Y, 1);
        Offered().ShouldBe("E: Open the chest");

        await Use();

        chest.Opened.ShouldBeTrue();
        satchel.Looted(chest.Id).ShouldBeTrue();
        satchel.Count("healing").ShouldBe(healing + chest.Amount);
        await Frames(120);
        satchel.Coins.ShouldBe(chest.Coins);
        game.GetNode<CombatHud>("Hud/Combat").Find<Label>("Coins").Text.ShouldBe($"{chest.Coins}");
        kept[^1].Satchel.Looted.ShouldBe([chest.Id]);
        await Use();
        satchel.Count("healing").ShouldBe(healing + chest.Amount);
    }

    /// <summary>Filling the font spends the gel and raises the queen, whose first fall leaves her charm.</summary>
    [Test]
    public async Task CallsUpTheSlimeQueen()
    {
        SavedPoint by = new() { X = 356, Y = 354 };
        await Reopen(new Campaign { Id = "older", Location = Location.Cave, Position = by, Checkpoint = by });
        ArmPlayer();
        Level cave = game.Level;
        foreach (Enemy enemy in cave.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        await Frames(30);
        Offered().ShouldBe("The font wants 3 slime gel (you have 0)");
        satchel.Add("gel", 4);
        await Frames(2);
        Offered().ShouldBe("E: Fill the font with 3 slime gel");

        await Use();
        await Frames(3);

        Enemy queen = cave.Enemies.Single(enemy => enemy.Kind == EnemyKind.SlimeQueen);
        satchel.Count("gel").ShouldBe(1);
        queen.Sleeping.ShouldBeFalse();
        cave.Fonts.Single().Brimming.ShouldBeTrue();

        Battlefield battlefield = game.GetNode<Battlefield>("Battlefield");
        Move blow = new() { Kind = (int)CombatEventKind.Strike, Damage = 1000, Reach = 60, Hit = (int)HitKind.Heavy };
        battlefield.Perform(new Fighter { Id = battlefield.Self, Position = queen.Position + new Vector2(30, 0), FacingRight = false }, new Deed { Move = blow });
        await Frames(3);

        queen.Brain!.Alive.ShouldBeFalse();
        cave.Fonts.Single().Brimming.ShouldBeFalse();
        game.Charms!.Owned(Charm.Jelly).ShouldBeTrue();
        // Hers, and that of any slime the same stroke caught.
        satchel.Count("gel").ShouldBeGreaterThanOrEqualTo(7);
    }

    /// <summary>The market stall opens its menu.</summary>
    [Test]
    public async Task TradesAtTheStall()
    {
        player.Position = level.GetNode<Station>("Stations/Stall").Position;
        await Frames(10);
        Offered().ShouldBe("E: Trade at the stall");

        await Use();

        MenuScreen screen = game.GetNode<MenuScreen>("Hud/Menu");
        screen.Visible.ShouldBeTrue();
    }

    /// <summary>A contract taken at the board is tracked, counts the fallen and pays a charm when claimed.</summary>
    [Test]
    public async Task RunsABountyFromTheBoard()
    {
        player.Position = level.GetNode<Station>("Stations/Board").Position;
        await Frames(10);
        Offered().ShouldBe("E: Read the bounty board");
        await Use();
        HudMenuTitle().ShouldBe("Bounty board");
        BountyBoard board = (BountyBoard)game.Bounties!;
        board.Take(board.Contracts.First(contract => contract.Target == EnemyKind.Brute)).ShouldBeTrue();
        leave = true;
        await Frames(2);
        leave = false;
        await Frames(3);
        HudText("Quest0").ShouldBe("Bounty: Big game");

        ArmPlayer();
        await Cross("Wilds");
        Battlefield battlefield = game.GetNode<Battlefield>("Battlefield");
        battlefield.Reward(battlefield.IndexOf(game.Level.Enemies.First(enemy => enemy.Kind == EnemyKind.Brute)));
        await Frames(3);

        board.Filled.ShouldBeTrue();
        Offered().ShouldBe("Bounty filled");
        board.Claim().ShouldBe("Paid 55 coins and 70 XP, and the Wellspring Pearl!");
        await Frames(3);
        vitals.Haste.ShouldBeGreaterThan(1);
    }

    /// <summary>The leech fang gives health back as enemies fall, and the toadstone keeps poison off.</summary>
    [Test]
    public async Task FeelsWhatItsCharmsDo()
    {
        ArmPlayer();
        satchel.Train(1_000);
        game.Charms!.Grant(Charm.Fang);
        game.Charms.Grant(Charm.Toadstone);
        await Cross("Wilds");
        vitals.Damage(50);
        float before = vitals.Health;
        Battlefield battlefield = game.GetNode<Battlefield>("Battlefield");

        battlefield.Reward(0);
        await Frames(2);

        vitals.Health.ShouldBe(before + 8, 0.001);
        battlefield.Boons.PoisonProof.ShouldBeTrue();
    }

    /// <summary>Equipping a weapon puts it in hand, and the way of fighting goes with it.</summary>
    [Test]
    public async Task FightsAsTheEquippedWeaponAsks()
    {
        foreach ((Weapon weapon, PlayStyle style) in new[] { (Weapon.Staff, PlayStyle.Mage), (Weapon.Bow, PlayStyle.Ranger), (Weapon.Dagger, PlayStyle.Rogue), (Weapon.Sword, PlayStyle.Warrior) })
        {
            Equip(GearPiece.Of(weapon));
            await Frames(5);

            (player.Style, player.Weapon, worn[^1].Weapon).ShouldBe((style, weapon, weapon));
        }

        Equip(GearPiece.Of(Weapon.Sword));
        await Frames(5);

        (player.Style, player.Weapon).ShouldBe((PlayStyle.Warrior, Weapon.None));
    }

    /// <summary>What the equipped outfit and hat do is in force in a fight and for what comes back.</summary>
    [Test]
    public async Task PutsEquippedGearInForce()
    {
        Battlefield field = game.GetNode<Battlefield>("Battlefield");
        foreach (GearPiece piece in new[] { GearPiece.Of(Outfit.Armor), GearPiece.Of(Outfit.Robe), GearPiece.Of(Hat.Wizard) })
        {
            equipment.Grant(piece).ShouldBeTrue();
        }

        Equip(GearPiece.Of(Outfit.Armor));
        await Frames(3);

        (field.Boons.Taken, field.Boons.Spells, worn[^1].Outfit).ShouldBe((0.8f, 1f, Outfit.Armor));

        Equip(GearPiece.Of(Outfit.Robe));
        Equip(GearPiece.Of(Hat.Wizard));
        await Frames(3);

        field.Boons.Taken.ShouldBe(1);
        field.Boons.Spells.ShouldBeGreaterThan(1.2f);
        player.SpellCost.ShouldBe(0.8f);
        vitals.ManaHaste.ShouldBe(1.35f);
        (worn[^1].Outfit, worn[^1].Hat).ShouldBe((Outfit.Robe, Hat.Wizard));
        kept[^1].Appearance.Outfit.ShouldBe(Outfit.Robe);
        kept[^1].Satchel.Equipped.ShouldBe(new Loadout { Outfit = Outfit.Robe, Hat = Hat.Wizard });
    }

    /// <summary>A shield is carried when equipped, set aside for a two-handed weapon and taken up again after it.</summary>
    [Test]
    public async Task CarriesAShieldWhileAHandIsFree()
    {
        equipment.Grant(GearPiece.Of(Weapon.Greatsword));

        Equip(GearPiece.Of(Shield.Buckler));
        await Frames(5);

        (player.Shield, worn[^1].Shield).ShouldBe((Shield.Buckler, Shield.Buckler));

        Equip(GearPiece.Of(Weapon.Greatsword));
        await Frames(5);

        (player.Weapon, player.Shield, player.Style, worn[^1].Shield).ShouldBe((Weapon.Greatsword, Shield.None, PlayStyle.Warrior, Shield.None));

        Equip(GearPiece.Of(Weapon.Sword));
        await Frames(5);

        player.Shield.ShouldBe(Shield.Buckler);
        kept[^1].Satchel.Equipped!.Shield.ShouldBe(Shield.Buckler);
    }

    /// <summary>The gear tab equips what is chosen from it.</summary>
    [Test]
    public async Task EquipsFromTheGearTab()
    {
        await Frames(5);
        await PressKey(down => screening = down);
        game.GetNode<TabScreen>("Hud/Tabs").FindChild("GearTab", true, false).EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        ShownTab().ShouldBe(ScreenTab.Gear);

        await PressKey(down => lowering = down);
        await PressKey(down => accepting = down);
        await Frames(5);

        (player.Style, satchel.Equipped!.Weapon).ShouldBe((PlayStyle.Mage, Weapon.Staff));
        ((Sprite2D)game.GetNode<TabScreen>("Hud/Tabs").FindChild("Picture", true, false)).Texture.ResourceName.ShouldBe("Staff");
    }

    /// <summary>A new character starts with a weapon for each way of fighting, plain clothes and no hat but their own.</summary>
    [Test]
    public void StartsWithAWeaponForEachStyle()
        => equipment.Pieces.Where(equipment.Owned).ShouldBe(
            [
                GearPiece.Of(Weapon.Sword), GearPiece.Of(Weapon.Staff), GearPiece.Of(Weapon.Dagger), GearPiece.Of(Weapon.Bow), GearPiece.Of(Shield.Buckler),
                GearPiece.Of(Outfit.Tunic), GearPiece.Of(Hat.Straw),
            ]);

    /// <summary>Changing weapon does not shorten the wait for a spell already used.</summary>
    [Test]
    public async Task KeepsCooldownsThroughAWeaponChange()
    {
        PlayerCombat combat = new(new Vitals());
        player.Combat = combat;
        combat.Step(new PlayerCommand { SpecialPressed = true }, new CombatSituation(PlayStyle.Mage, Weapon.Staff, true), 0.016);
        await Frames(60);
        double waiting = combat.Remaining(Cooldown.Lightning);
        waiting.ShouldBeGreaterThan(0);

        Equip(GearPiece.Of(Weapon.Staff));
        await Frames(2);

        player.Style.ShouldBe(PlayStyle.Mage);
        combat.Remaining(Cooldown.Lightning).ShouldBeGreaterThan(waiting - 0.2);
    }

    /// <summary>
    /// The road out of the village leads into the wilderness, where one may turn back at once; the Wilds are reached
    /// only from its far end, and the way home is back across it.
    /// </summary>
    [Test]
    public async Task CrossesTheWildernessOrTurnsBack()
    {
        player.Position = level.Door("Wilds").Position;
        await Frames(10);
        Offered().ShouldBe("E: Take the road to the Wilds");
        await Use();

        Level road = game.Level;
        road.Name.ToString().ShouldBe("EastRoad");
        (road.Outdoors, road.Hostile).ShouldBe((true, true));
        player.IsOnFloor().ShouldBeTrue();
        player.Position.X.ShouldBe(road.Door("West").Position.X, 1);
        game.GetNode<CanvasItem>("Background").Visible.ShouldBeTrue();
        (road.Door("West").Prompt, road.Door("East").Prompt).ShouldBe(("Turn back to the village", "Go on to the Wilds"));
        Offered().ShouldBe("E: Turn back to the village");
        await Use();

        game.Level.ShouldBeSameAs(level);
        player.Position.X.ShouldBe(level.Door("Wilds").Position.X, 1);
        satchel.Visited("Wilds").ShouldBeFalse();

        await Cross("Wilds");
        game.Level.Name.ToString().ShouldBe("Wilds");
        game.Level.Hostile.ShouldBeTrue();
        player.Position.X.ShouldBe(game.Level.Door("West").Position.X, 1);
        player.IsOnFloor().ShouldBeTrue();
        satchel.Visited("Wilds").ShouldBeTrue();
        satchel.Visited("EastRoad").ShouldBeFalse();

        await Use();
        game.Level.ShouldBeSameAs(road);
        player.Position.X.ShouldBe(road.Door("East").Position.X, 1);
        (road.Door("West").Prompt, road.Door("East").Prompt).ShouldBe(("Go on to the village", "Turn back to the Wilds"));
    }

    /// <summary>A fall into water on the way is recovered from where it was, but a defeat drives back to where the crossing began.</summary>
    [Test]
    public async Task IsDrivenBackByADefeatInTheWilderness()
    {
        ArmPlayer();
        await Cross("Wilds");
        await Use();
        Level road = game.Level;
        Marker2D mark = road.GetNode("Checkpoints").GetChildren().OfType<Marker2D>().OrderByDescending(one => one.Position.X).ElementAt(1);
        player.Position = mark.Position + new Vector2(-8, 0);
        await Frames(10);
        player.Position = new Vector2(player.Position.X, road.KillHeight + 10);
        await Frames(30);
        game.Level.ShouldBeSameAs(road);
        player.Position.X.ShouldBe(mark.Position.X, 1);
        kept.Clear();

        player.Combat!.Receive(new Hit(10_000, HitKind.Heavy, player.Position.X + 20), true);
        await Frames(200);

        game.Level.Name.ToString().ShouldBe("Wilds");
        player.Position.X.ShouldBe(game.Level.Door("West").Position.X, 2);
        vitals.Health.ShouldBe(vitals.Max);
        (kept[^1].Location, kept[^1].Origin).ShouldBe((Location.Wilds, null));
    }

    /// <summary>A game left part of the way across resumes there, still knowing which way is back.</summary>
    [Test]
    public async Task ResumesPartWayAcross()
    {
        SavedPoint by = new() { X = 140, Y = 358 };
        await Reopen(new Campaign { Id = "older", Location = Location.FrostPass, Origin = Location.Frostfell, Position = by, Checkpoint = by });

        game.Level.Name.ToString().ShouldBe("FrostPass");
        player.Position.X.ShouldBe(140, 2);
        (game.Level.Door("West").Prompt, game.Level.Door("East").Prompt).ShouldBe(("Turn back to Frostfell", "Go on to the village"));
        kept.Clear();

        pausing = true;
        await Frames(2);

        (kept[^1].Location, kept[^1].Origin).ShouldBe((Location.FrostPass, Location.Frostfell));
    }

    /// <summary>Part of the way over, the country is part one thing and part the other, in snow and far landscape alike.</summary>
    [Test]
    public async Task ShiftsFromOneCountryToTheNext()
    {
        Soundtrack music = new();
        game.Soundtrack = music;
        Ambience snow = game.GetNode<Ambience>("Snow");
        CanvasItem white = game.GetNode<CanvasItem>("Background/Mountains/Snow");
        CanvasItem green = game.GetNode<CanvasItem>("Background/Mountains/Sprite");
        player.Position = level.Door("Frostfell").Position;
        await Frames(10);
        await Use();
        Level pass = game.Level;
        foreach (Enemy enemy in pass.Enemies.ToList())
        {
            enemy.Free();
        }

        (snow.Strength, white.Visible, green.Visible, music.Track).ShouldBe((0, false, true, MusicTrack.Village));
        Color near = pass.Tint!.Color;

        player.Position = new Vector2(pass.Size.X / 2f, 200);
        await Frames(2);
        snow.Strength.ShouldBeInRange(0.1f, 0.4f);
        (white.Visible, green.Visible).ShouldBe((true, true));

        player.Position = pass.Door("West").Position;
        await Frames(10);
        snow.Strength.ShouldBeGreaterThanOrEqualTo(0.44f);
        game.GetNode<Ambience>("Rain").Strength.ShouldBe(0);
        (white.Visible, green.Visible, music.Track).ShouldBe((true, false, MusicTrack.Frost));
        pass.Tint!.Color.ShouldNotBe(near);
    }

    /// <summary>Night darkens the open sky and lights its lamps, spares what is indoors and hands back at dawn.</summary>
    [Test]
    public async Task TurnsToNightOutdoors()
    {
        float night = 0;
        Mock<IDaylight> daylight = new Mock<IDaylight>();
        daylight.Setup(d => d.Night).Returns(() => night);
        game.Daylight = daylight.Object;
        CanvasModulate dark = game.GetNode<CanvasModulate>("Night");
        Glow lamp = level.GetNode<Glow>("Decor/Lamp/Glow");
        Battlefield field = game.GetNode<Battlefield>("Battlefield");
        await Frames(5);
        dark.Visible.ShouldBeFalse();
        lamp.Enabled.ShouldBeFalse();
        field.GetChildren().OfType<Effect>().ShouldNotContain(effect => effect.Text == "NIGHT FALLS");

        night = 1;
        await Frames(5);

        dark.Visible.ShouldBeTrue();
        dark.Color.R.ShouldBeLessThan(0.5f);
        lamp.Enabled.ShouldBeTrue();
        player.GetNode<Glow>("Glow").Enabled.ShouldBeTrue();
        game.GetNode<CanvasItem>("Background/Stars/Sprite").Modulate.A.ShouldBe(1);
        Node stars = game.GetNode("Background/Stars");
        game.GetNode("Background/Clouds").GetIndex().ShouldBeGreaterThan(stars.GetIndex(), "stars shine from behind the clouds");
        game.GetNode<CanvasItem>("Background/Clouds/Sprite").Modulate.ShouldBe(game.GetNode<CanvasItem>("Background/Sky/Sprite").Modulate);
        game.GetNode<Ambience>("Fireflies").Count.ShouldBeGreaterThan(0);
        field.GetChildren().OfType<Effect>().ShouldContain(effect => effect.Text == "NIGHT FALLS");

        player.Position = level.Door("Cottage").Position;
        await Frames(10);
        await Use();

        game.Level.Outdoors.ShouldBeFalse();
        dark.Visible.ShouldBeFalse();
        field.Night.ShouldBe(0);
        player.GetNode<Glow>("Glow").Enabled.ShouldBeFalse();
    }

    /// <summary>A bed is planted from its menu, grows as the game goes on and is harvested by hand.</summary>
    [Test]
    public async Task PlantsAndHarvestsTheGarden()
    {
        satchel.Add("redleaf", 1);
        GardenBed bed = level.Beds.First();
        player.Position = bed.Position;
        await Frames(15);
        Offered().ShouldBe("E: Plant in the garden bed");

        await Use();
        HudMenuTitle().ShouldBe("Garden bed");
        game.GetNode<Button>("Hud/Menu/Pane/Line0").EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(10);
        satchel.Count("redleaf").ShouldBe(0);
        bed.Frame.ShouldBe(1);
        Offered().ShouldStartWith("Redleaf growing: ");
        game.Garden!.Progress(bed.Id).ShouldBeGreaterThan(0);

        game.Garden.Grow(500);
        await Frames(2);
        bed.Frame.ShouldBe(4);
        Offered().ShouldBe("E: Harvest redleaf");
        await Use();

        satchel.Count("redleaf").ShouldBe(3);
        bed.Frame.ShouldBe(0);
    }

    /// <summary>The crypt door at the end of the Wilds leads down to the barrow and back, and each place has its music.</summary>
    [Test]
    public async Task GoesDownIntoTheBarrow()
    {
        Soundtrack music = new();
        game.Soundtrack = music;
        await Frames(2);
        music.Track.ShouldBe(MusicTrack.Village);
        await Cross("Wilds");
        music.Track.ShouldBe(MusicTrack.Wilds);
        Level wilds = game.Level;

        player.Position = wilds.Door("Barrow").Position;
        await Frames(10);
        Offered().ShouldBe("E: Descend into the barrow");
        await Use();

        game.Level.Name.ToString().ShouldBe("Barrow");
        game.Level.Hostile.ShouldBeTrue();
        player.IsOnFloor().ShouldBeTrue();
        music.Track.ShouldBe(MusicTrack.Barrow);
        await Use();

        game.Level.ShouldBeSameAs(wilds);
        player.Position.X.ShouldBe(wilds.Door("Barrow").Position.X, 1);
    }

    /// <summary>The boardwalk out of the village comes down into the fen, with its own music and sky, and leads back.</summary>
    [Test]
    public async Task TravelsToTheMirefenAndBack()
    {
        Soundtrack music = new();
        game.Soundtrack = music;
        CanvasItem reeds = game.GetNode<CanvasItem>("Background/Mountains/Fen");
        await Frames(2);
        reeds.Visible.ShouldBeFalse();

        player.Position = level.Door("Mirefen").Position;
        await Frames(10);
        Offered().ShouldBe("E: Take the boardwalk to the Mirefen");
        await Cross("Mirefen");

        game.Level.Name.ToString().ShouldBe("Mirefen");
        player.IsOnFloor().ShouldBeTrue();
        music.Track.ShouldBe(MusicTrack.Fen);
        (reeds.Visible, game.GetNode<CanvasItem>("Background/Mountains/Sprite").Visible).ShouldBe((true, false));

        await Cross("East");

        game.Level.ShouldBeSameAs(level);
        player.Position.X.ShouldBe(level.Door("Mirefen").Position.X, 1);
        reeds.Visible.ShouldBeFalse();
    }

    /// <summary>The pass west of the village lies under snow, with its own music, and leads back.</summary>
    [Test]
    public async Task TravelsToFrostfellAndBack()
    {
        Soundtrack music = new();
        game.Soundtrack = music;
        Ambience snow = game.GetNode<Ambience>("Snow");
        CanvasItem white = game.GetNode<CanvasItem>("Background/Mountains/Snow");
        await Frames(2);
        (snow.Strength, white.Visible).ShouldBe((0, false));

        player.Position = level.Door("Frostfell").Position;
        await Frames(10);
        Offered().ShouldBe("E: Take the pass to Frostfell");
        await Cross("Frostfell");

        game.Level.Name.ToString().ShouldBe("Frostfell");
        player.IsOnFloor().ShouldBeTrue();
        music.Track.ShouldBe(MusicTrack.Frost);
        snow.Strength.ShouldBeGreaterThan(0);
        game.GetNode<Ambience>("Rain").Strength.ShouldBe(0);
        game.GetNode<Ambience>("Fireflies").Strength.ShouldBe(0);
        (white.Visible, game.GetNode<CanvasItem>("Background/Mountains/Sprite").Visible).ShouldBe((true, false));

        await Cross("East");

        game.Level.ShouldBeSameAs(level);
        player.Position.X.ShouldBe(level.Door("Frostfell").Position.X, 1);
        (snow.Strength, white.Visible).ShouldBe((0, false));
    }

    /// <summary>
    /// Away from a fire the cold gets in, and once all the way in it slows the player and wears at health until a fire
    /// or a draught is found.
    /// </summary>
    [Test]
    public async Task FreezesAwayFromTheFires()
    {
        await GoToFrostfell();
        Level pass = game.Level;
        foreach (Enemy enemy in pass.Enemies.ToList())
        {
            enemy.Free();
        }

        player.Position = new Vector2(2640, 358);
        await Frames(60);
        exposure.Chill.ShouldBeGreaterThan(0);
        player.Numb.ShouldBeFalse();

        exposure.Numb(1);
        float health = vitals.Health;
        await Frames(60);
        player.Numb.ShouldBeTrue();
        vitals.Health.ShouldBeLessThan(health);

        satchel.Restore(new SatchelState { Items = new() { ["cider"] = 1 }, Selected = "cider" });
        drinking = true;
        await Frames(1);
        drinking = false;
        await Frames(36);
        buffs.Remaining(Buff.Warmth).ShouldBeGreaterThan(0);
        float chill = exposure.Chill;
        await Frames(30);
        exposure.Chill.ShouldBeLessThan(chill);

        player.Position = pass.GetNode<Marker2D>("Hearths/Campfire").Position;
        await Frames(250);
        (exposure.Chill, player.Numb).ShouldBe((0, false));
    }

    /// <summary>The Rime Troll's fall leaves its heart behind, which keeps the cold off for good.</summary>
    [Test]
    public async Task WinsTheWinterHeartFromTheTroll()
    {
        await GoToFrostfell();
        Enemy troll = game.Level.Enemies.Single(enemy => enemy.Kind == EnemyKind.Troll);
        Battlefield battlefield = game.GetNode<Battlefield>("Battlefield");
        Move blow = new() { Kind = (int)CombatEventKind.Strike, Damage = 1000, Reach = 60, Hit = (int)HitKind.Heavy };

        battlefield.Perform(new Fighter { Id = battlefield.Self, Position = troll.Position + new Vector2(30, 0), FacingRight = false }, new Deed { Move = blow });
        await Frames(3);

        troll.Brain!.Alive.ShouldBeFalse();
        game.Charms!.Worn(Charm.Winter).ShouldBeTrue();
        exposure.Numb(0.5f);
        player.Position = new Vector2(2640, 358);
        await Frames(250);
        exposure.Chill.ShouldBe(0);
    }

    /// <summary>The Barrow King's fall gives up the crown, to be equipped when wanted.</summary>
    [Test]
    public async Task WinsTheCrownFromTheBarrowKing()
    {
        await GoToBarrow();
        Enemy king = game.Level.Enemies.Single(enemy => enemy.Kind == EnemyKind.BarrowKing);
        Battlefield battlefield = game.GetNode<Battlefield>("Battlefield");
        Move blow = new() { Kind = (int)CombatEventKind.Strike, Damage = 10000, Reach = 60, Hit = (int)HitKind.Heavy };

        battlefield.Perform(new Fighter { Id = battlefield.Self, Position = king.Position + new Vector2(30, 0), FacingRight = false }, new Deed { Move = blow });
        await Frames(3);

        king.Brain!.Alive.ShouldBeFalse();
        (equipment.Owned(GearPiece.Of(Hat.Crown)), equipment.Hat).ShouldBe((true, Hat.Straw));
        equipment.Toggle(GearPiece.Of(Hat.Crown)).ShouldBeTrue();
        await Frames(3);

        vitals.Fervor.ShouldBe(1.25f);
    }

    /// <summary>Old Gulper's fall gives up the feather it swallowed, which keeps the bog from holding the legs.</summary>
    [Test]
    public async Task WinsTheHeronPlumeFromOldGulper()
    {
        ArmPlayer();
        await Cross("Mirefen");
        game.Level.Name.ToString().ShouldBe("Mirefen");

        // Injection would give each its wits in the real game.
        foreach (Enemy enemy in game.Level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
            enemy.Revive(game.Level);
        }

        Enemy gulper = game.Level.Enemies.Single(enemy => enemy.Kind == EnemyKind.Gulper);
        Battlefield battlefield = game.GetNode<Battlefield>("Battlefield");
        Move blow = new() { Kind = (int)CombatEventKind.Strike, Damage = 1000, Reach = 60, Hit = (int)HitKind.Heavy };

        battlefield.Perform(new Fighter { Id = battlefield.Self, Position = gulper.Position + new Vector2(50, 0), FacingRight = false }, new Deed { Move = blow });
        await Frames(3);

        gulper.Brain!.Alive.ShouldBeFalse();
        game.Charms!.Worn(Charm.Heron).ShouldBeTrue();
        battlefield.Boons.Wading.ShouldBeTrue();
        battlefield.Boons.Anchored.ShouldBeTrue();
    }

    private async Task GoToBarrow()
    {
        ArmPlayer();
        await Cross("Wilds");
        player.Position = game.Level.Door("Barrow").Position;
        await Frames(10);
        await Use();
        game.Level.Name.ToString().ShouldBe("Barrow");

        // Injection would give each its wits in the real game.
        foreach (Enemy enemy in game.Level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        await Frames(5);
    }

    private async Task GoToFrostfell()
    {
        ArmPlayer();
        await Cross("Frostfell");
        game.Level.Name.ToString().ShouldBe("Frostfell");

        // Injection would give each its wits in the real game.
        foreach (Enemy enemy in game.Level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        await Frames(5);
    }

    /// <summary>While the boss fights, its bar shows and its music plays, and its fall is marked.</summary>
    [Test]
    public async Task StagesTheBossFight()
    {
        Soundtrack music = new();
        game.Soundtrack = music;
        ArmPlayer();
        await Cross("Wilds");
        player.Position = game.Level.Door("Barrow").Position;
        await Frames(10);
        await Use();
        foreach (Enemy enemy in game.Level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        await Frames(5);
        Enemy king = game.Level.Enemies.Single(enemy => enemy.Kind == EnemyKind.BarrowKing);
        Control bar = (Control)game.GetNode("Hud/Combat").FindChild("Boss", true, false);
        bar.Visible.ShouldBeFalse();

        player.Position = king.Position + new Vector2(-70, 0);
        player.Motor!.Face(true);
        king.Take(new Hit(king.Brain!.Health - 1, HitKind.Light, 0));
        await Frames(2);

        bar.Visible.ShouldBeTrue();
        HudText("BossName").ShouldBe("The Barrow King");
        music.Track.ShouldBe(MusicTrack.Boss);

        game.GetNode<Battlefield>("Battlefield").ThrowFlask(40);
        await Frames(60);

        bar.Visible.ShouldBeFalse();
        music.Track.ShouldBe(MusicTrack.Barrow);
        Offered().ShouldBe("The Barrow King has fallen. You take the crown. Learned: Last Stand");
        traits.Known(Trait.LastStand).ShouldBeTrue();
        satchel.Count("crystal").ShouldBe(2);
    }

    /// <summary>A defeated player is brought back to the last checkpoint on their feet.</summary>
    [Test]
    public async Task BringsADefeatedPlayerBack()
    {
        player.Combat = new PlayerCombat(vitals);
        game.GetNode<Battlefield>("Battlefield").Perception = new Perception();
        await Frames(5);
        player.Position = level.SpawnPoint + new Vector2(200, 0);
        await Frames(5);
        vitals.Damage(99);
        player.Combat.Receive(new Hit(50, HitKind.Light, 0), true);

        await Frames(80);
        player.Combat.Defeated.ShouldBeTrue();
        await Frames(60);

        player.Combat.Defeated.ShouldBeFalse();
        await Frames(30);
        player.Held.ShouldBeFalse();
        vitals.Health.ShouldBe(vitals.Max);
        player.Position.X.ShouldBe(level.SpawnPoint.X, 1);
    }

    /// <summary>A chamber cleared below the cave fills the haul and wakes the stone, and the winch brings the haul up.</summary>
    [Test]
    public async Task BringsAHaulUpFromTheOldWorkings()
    {
        await GoDown();
        int coins = satchel.Coins;
        int iron = satchel.Count("iron");

        await ClearChamber(1);

        (game.Delve!.Depth, HudText("TrialName"), HudText("TrialWave")).ShouldBe((1, "The Old Workings", "Cleared 1   Haul: 20 coins, 1 find"));
        satchel.Coins.ShouldBe(coins);
        player.Position = Stones().First().Position;
        await Frames(360);
        Offered().ShouldBe("E: Touch the boon stone");
        await Use();
        HudMenuTitle().ShouldBe("Boon stone");
        game.DelveMenu!.Accept();
        await PressKey(down => leave = down);
        game.Delve.Held.ShouldBe([DelveBoon.Whetted]);
        game.GetNode<PromptBanner>("Hud/Prompt").Visible.ShouldBeFalse();

        player.Position = game.Level.Door("West").Position;
        await Frames(10);
        Offered().ShouldBe("E: Ride up with the haul");
        kept.Clear();
        await Use();

        game.Level.Name.ToString().ShouldBe("Cave");
        (satchel.Coins, satchel.Count("iron")).ShouldBe((coins + 20, iron + 1));
        (game.Delve.Depth, game.Delve.Held.Count, kept[^1].Delve).ShouldBe((0, 0, null));
    }

    /// <summary>A defeat below the cave loses the haul and leaves the player at the head of the winch.</summary>
    [Test]
    public async Task LosesTheHaulToADefeatInTheOldWorkings()
    {
        await GoDown();
        int coins = satchel.Coins;
        int iron = satchel.Count("iron");
        await ClearChamber(1);

        player.Combat!.Receive(new Hit(10_000, HitKind.Heavy, player.Position.X + 20), true);
        await Frames(200);

        game.Level.Name.ToString().ShouldBe("Cave");
        player.Position.X.ShouldBe(game.Level.Door("Workings").Position.X, 2);
        (satchel.Coins, satchel.Count("iron")).ShouldBe((coins, iron));
        (game.Delve!.Depth, game.Delve.Haul.Empty, game.Delve.Deepest).ShouldBe((0, true, 1));
    }

    /// <summary>A trip left part of the way down resumes with its haul, and its cleared chambers are not fought again.</summary>
    [Test]
    public async Task ResumesATripPartWayDown()
    {
        DelveRun run = new() { Depth = 2, Coins = 50, Items = new Dictionary<string, int> { ["iron"] = 1 }, Boons = [DelveBoon.Hardened] };
        await Reopen(new Campaign { Id = "older", Location = Location.Workings, Delve = run });
        ArmPlayer();
        GiveWits();
        await Frames(30);

        (game.Level.Cleared(1), game.Level.Cleared(2), game.Level.Held(3)).ShouldBe((true, true, true));
        (game.Delve!.Depth, game.Delve.Haul.Coins).ShouldBe((2, 50));
        game.Delve.Held.ShouldBe([DelveBoon.Hardened]);
        kept.Clear();

        pausing = true;
        await Frames(2);

        (kept[^1].Location, kept[^1].Delve!.Depth, kept[^1].Delve!.Coins).ShouldBe((Location.Workings, 2, 50));
    }

    /// <summary>The ride key calls the mount and gets off it again, leaving it standing there.</summary>
    [Test]
    public async Task MountsAndDismounts()
    {
        await PressRide();
        mount.Mounted.ShouldBeTrue();
        player.GetNode<Sprite2D>("Sprite").Texture.ResourceName.ShouldBe("Seated");
        player.GetNode<Sprite2D>("Mount").Visible.ShouldBeTrue();
        HudText("Mount").ShouldBe("Horse");
        float start = player.Position.X;
        move = 1;
        await Frames(60);
        (player.Position.X - start).ShouldBeGreaterThan(160);
        move = 0;
        await Frames(40);

        await PressRide();

        mount.Mounted.ShouldBeFalse();
        Sprite2D waiting = game.GetNode<Sprite2D>("WaitingMount");
        waiting.Visible.ShouldBeTrue();
        waiting.Position.X.ShouldBe(player.Position.X, 1);
        player.GetNode<Sprite2D>("Mount").Visible.ShouldBeFalse();
        player.GetNode<Sprite2D>("Sprite").Texture.ResourceName.ShouldBe("Sword");
    }

    /// <summary>Taking an animal from the paddock mounts it and empties its place.</summary>
    [Test]
    public async Task TakesAMountFromThePaddock()
    {
        Steed wolf = level.GetNode<Steed>("Mounts/Wolf");
        player.Position = wolf.Position;
        await Frames(10);
        Offered().ShouldBe("E: Ride the dire wolf");

        await Use();

        mount.Kind.ShouldBe(MountKind.Wolf);
        mount.Mounted.ShouldBeTrue();
        wolf.Visible.ShouldBeFalse();
        level.GetNode<Steed>("Mounts/Horse").Visible.ShouldBeTrue();
    }

    /// <summary>The mount waits outside an indoor doorway, cannot be called inside, and rides into the Wilds.</summary>
    [Test]
    public async Task LeavesTheMountOutOfDoorsOnly()
    {
        await PressRide();
        player.Position = level.Door("Tavern").Position;
        await Frames(10);
        await Use();
        game.Level.Name.ToString().ShouldBe("Tavern");
        mount.Mounted.ShouldBeFalse();
        player.GetNode<Sprite2D>("Mount").Visible.ShouldBeFalse();
        game.GetNode<Sprite2D>("WaitingMount").Visible.ShouldBeFalse();
        await PressRide();
        mount.Mounted.ShouldBeFalse();
        Offered().ShouldBe("There is no room to ride in here");

        await Use();
        game.GetNode<Sprite2D>("WaitingMount").Visible.ShouldBeTrue();
        await PressRide();
        await Cross("Wilds");

        game.Level.Name.ToString().ShouldBe("Wilds");
        mount.Mounted.ShouldBeTrue();
    }

    /// <summary>From the saddle nobody can be talked to and the look cannot be changed.</summary>
    [Test]
    public async Task RefusesTalkAndCustomizingWhileMounted()
    {
        await PressRide();
        Npc smith = level.GetNode<Npc>("Npcs/Blacksmith");
        player.Position = smith.Position + new Vector2(24, 0);
        await Frames(10);
        Offered().ShouldBe("R: Dismount to talk to smith");
        await Use();
        game.GetNode<CanvasItem>("Hud/Dialogue").Visible.ShouldBeFalse();

        customize = true;
        await Frames(2);
        customize = false;

        ShownTab().ShouldBeNull();
        Offered().ShouldBe("Dismount to change your look");

        await PressKey(down => screening = down);
        await PressKey(down => turning = down);
        ShownTab().ShouldBe(ScreenTab.Wardrobe);
        TabScreen tabbed = game.GetNode<TabScreen>("Hud/Tabs");
        ((Label)tabbed.FindChild("WardrobeHeader", true, false)).Text.ShouldBe("Dismount to change your look.");
    }

    /// <summary>A bolted mount cannot be called back at once.</summary>
    [Test]
    public async Task CannotCallABoltedMount()
    {
        await PressRide();
        mount.Take(500);
        await Frames(5);

        await PressRide();

        mount.Mounted.ShouldBeFalse();
        Offered().ShouldStartWith("Your mount has bolted");
        HudText("Mount").ShouldStartWith("Your horse returns in");
        game.GetNode<Sprite2D>("WaitingMount").Visible.ShouldBeFalse();
    }

    /// <summary>A ripe plant is offered and gathered into the satchel, saved, and grows back in time.</summary>
    [Test]
    public async Task GathersAndRegrows()
    {
        Gatherable plant = level.Gatherables.First(p => p.Item == "redleaf");
        player.Position = plant.Position;
        await Frames(10);
        Offered().ShouldBe("E: Gather Redleaf");

        await Use();

        satchel.Count("redleaf").ShouldBe(2);
        plant.Ripe.ShouldBeFalse();
        kept[^1].Satchel.Items["redleaf"].ShouldBe(2);
        game.GetNode<PromptBanner>("Hud/Prompt").Visible.ShouldBeFalse();
        plant.Grow(500);
        plant.Ripe.ShouldBeTrue();
        plant.Modulate.ShouldBe(Colors.White);
    }

    /// <summary>A line is cast from a bank with empty hands and the display out of the way, and a bite pulled in is kept.</summary>
    [Test]
    public async Task FishesFromABank()
    {
        FishingLine line = game.GetNode<FishingLine>("Fishing");
        Control hud = game.GetNode<Control>("Hud/Combat");
        PlayerCombat combat = new(vitals);
        player.Combat = combat;
        await ToTheBank();
        Offered().ShouldBe("E: Cast a line");

        await Tap();
        line.Out.ShouldBeTrue();
        hud.Visible.ShouldBeFalse();
        await Frames(30);
        combat.Sheathed.ShouldBeTrue();
        line.Out.ShouldBeTrue();
        Offered().ShouldBe("Waiting for a bite");

        await UntilBitten();
        Offered().ShouldBe("E: Pull!");
        await Tap();

        satchel.Count("minnow").ShouldBe(1);
        satchel.Level("catch:minnow").ShouldBe(1);
        line.Out.ShouldBeFalse();
        hud.Visible.ShouldBeTrue();
        game.GetNode<PromptBanner>("Hud/Prompt").Position.Y.ShouldBe(332);
        await Frames(30);
        combat.Sheathed.ShouldBeFalse();
    }

    /// <summary>A weapon the player had put away stays away after a talk, and is still away in the saved game.</summary>
    [Test]
    public async Task KeepsASheathedWeaponAway()
    {
        Npc smith = level.GetNode<Npc>("Npcs/Blacksmith");
        player.Position = smith.Position + new Vector2(24, 0);
        PlayerCombat combat = new(vitals);
        player.Combat = combat;
        combat.Restore(true);
        await Frames(10);

        interact = true;
        await Frames(2);
        interact = false;
        await Frames(5);
        leave = true;
        await Frames(2);
        leave = false;
        await Frames(30);

        combat.Sheathed.ShouldBeTrue();
        await Save();
        kept[^1].Sheathed.ShouldBeTrue();

        start = kept[^1];
        game.Free();
        PlayerCombat resumed = new(vitals);
        moves = resumed;
        await Open();

        resumed.Sheathed.ShouldBeTrue();
    }

    /// <summary>A talk that puts the weapon away does not leave it away in the saved game.</summary>
    [Test]
    public async Task SavesTheWeaponAsItWasBeforeATalk()
    {
        Npc smith = level.GetNode<Npc>("Npcs/Blacksmith");
        player.Position = smith.Position + new Vector2(24, 0);
        player.Combat = new PlayerCombat(vitals);
        await Frames(10);

        interact = true;
        await Frames(2);
        interact = false;
        await Frames(30);
        await Save();

        player.Combat.Sheathed.ShouldBeTrue();
        kept[^1].Sheathed.ShouldBeFalse();
    }

    /// <summary>Changing weapon puts the one in hand away before the new one is worn and taken out.</summary>
    [Test]
    public async Task ChangesWeaponByHand()
    {
        PlayerCombat combat = new(vitals);
        player.Combat = combat;
        await Frames(10);
        Sprite2D sprite = player.GetNode<Sprite2D>("Sprite");

        Equip(GearPiece.Of(Weapon.Staff));
        await Frames(3);

        combat.Switching.ShouldBeTrue();
        sprite.Texture.ResourceName.ShouldBe("Sword");

        await Frames(60);

        sprite.Texture.ResourceName.ShouldBe("Staff");
        player.Shown.ShouldBe(Weapon.Staff);
        (combat.Switching, combat.Sheathed).ShouldBe((false, false));
    }

    /// <summary>Pulling early says so and leaves the line out; moving or the menu key takes it in with nothing caught.</summary>
    [Test]
    public async Task TakesTheLineIn()
    {
        FishingLine line = game.GetNode<FishingLine>("Fishing");
        await ToTheBank();
        await Tap();
        await Tap();
        Offered().ShouldBe("Too soon: it swam off");
        line.Out.ShouldBeTrue();

        pausing = true;
        await Frames(1);
        pausing = false;
        await Frames(5);
        line.Out.ShouldBeFalse();
        game.GetNode<PauseScreen>("Hud/Pause").Visible.ShouldBeFalse();

        await Tap();
        line.Out.ShouldBeTrue();
        move = -1;
        await Frames(15);
        move = 0;

        line.Out.ShouldBeFalse();
        satchel.Count("minnow").ShouldBe(0);
    }

    /// <summary>Rain falls outdoors only, and brings plants on twice as fast.</summary>
    [Test]
    public async Task RainsOutdoors()
    {
        Mock<IWeather> weather = new Mock<IWeather>();
        weather.Setup(w => w.Rain).Returns(1);
        Gatherable plant = level.Gatherables.First(p => p.Item == "redleaf");
        plant.Pick();
        double dry = plant.Remaining;
        await Frames(30);
        double slow = dry - plant.Remaining;

        game.Weather = weather.Object;
        double before = plant.Remaining;
        await Frames(30);

        (before - plant.Remaining).ShouldBe(slow * 2, slow * 0.2);
        game.GetNode<Ambience>("Rain").Strength.ShouldBe(1);
    }

    /// <summary>The anvil opens its menu, holds the player and forges.</summary>
    [Test]
    public async Task ForgesAtTheAnvil()
    {
        satchel.Add("iron", 2);
        satchel.Add("timber", 1);
        player.Position = level.GetNode<Station>("Stations/Anvil").Position;
        await Frames(10);
        Offered().ShouldBe("E: Forge at the anvil");
        MenuScreen menus = game.GetNode<MenuScreen>("Hud/Menu");

        await Use();
        menus.Visible.ShouldBeTrue();
        float before = player.Position.X;
        move = 1;
        await Frames(10);
        player.Position.X.ShouldBe(before, 0.5);
        menus.FindChild("Line0", true, false).EmitSignal(BaseButton.SignalName.Pressed);

        satchel.Level("blade").ShouldBe(1);
        leave = true;
        await Frames(2);
        leave = false;
        await Frames(10);
        menus.Visible.ShouldBeFalse();
        player.Position.X.ShouldBeGreaterThan(before);
    }

    /// <summary>Pausing holds the player where they are until the game is resumed.</summary>
    [Test]
    public async Task PausesAndResumes()
    {
        PauseScreen screen = game.GetNode<PauseScreen>("Hud/Pause");
        move = 1;
        await Frames(10);
        pausing = true;
        await Frames(1);
        pausing = false;
        await Frames(2);

        screen.Visible.ShouldBeTrue();
        game.GetNode<CanvasItem>("Hud/Combat").Visible.ShouldBeFalse();
        float held = player.Position.X;
        await Frames(10);
        player.Position.X.ShouldBe(held, 0.5);

        screen.FindChild("Resume", true, false).EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(10);

        screen.Visible.ShouldBeFalse();
        game.GetNode<CanvasItem>("Hud/Combat").Visible.ShouldBeTrue();
        player.Position.X.ShouldBeGreaterThan(held);
    }

    /// <summary>The screens key opens the tabs and holds the player, apart from the pause menu, and returns to the tab last shown.</summary>
    [Test]
    public async Task OpensTheTabbedScreens()
    {
        TabScreen tabbed = game.GetNode<TabScreen>("Hud/Tabs");
        move = 1;
        await Frames(10);

        await PressKey(held => screening = held);
        ShownTab().ShouldBe(ScreenTab.Character);
        game.GetNode<PauseScreen>("Hud/Pause").Visible.ShouldBeFalse();
        game.GetNode<CanvasItem>("Hud/Combat").Visible.ShouldBeFalse();
        float held = player.Position.X;
        await Frames(10);
        player.Position.X.ShouldBe(held, 0.5);
        ((Label)tabbed.FindChild("CharacterHeader", true, false)).Text.ShouldBe("Level 1 warrior");

        await PressKey(down => turning = down);
        ShownTab().ShouldBe(ScreenTab.Wardrobe);
        await PressKey(down => turning = down);
        ShownTab().ShouldBe(ScreenTab.Inventory);
        await PressKey(down => screening = down);
        ShownTab().ShouldBeNull();
        await Frames(10);
        player.Position.X.ShouldBeGreaterThan(held);
        move = 0;
        await Frames(10);

        await PressKey(down => screening = down);
        ShownTab().ShouldBe(ScreenTab.Inventory);
        await PressKey(down => leave = down);
        ShownTab().ShouldBeNull();
        game.GetNode<PauseScreen>("Hud/Pause").Visible.ShouldBeFalse();
    }

    /// <summary>The wardrobe is among the tabs: stepped into, it changes the look, which is saved on closing.</summary>
    [Test]
    public async Task ChangesTheLookFromTheTabs()
    {
        await Frames(5);
        await PressKey(down => screening = down);
        await PressKey(down => turning = down);
        await PressKey(down => lowering = down);

        await PressKey(down => turning = down);

        ShownTab().ShouldBe(ScreenTab.Wardrobe);
        worn[^1].Body.ShouldBe(BodyType.Feminine);
        int saves = kept.Count;
        await PressKey(down => leave = down);
        ShownTab().ShouldBeNull();
        kept.Count.ShouldBeGreaterThan(saves);
        kept[^1].Appearance.Body.ShouldBe(BodyType.Feminine);
        game.GetNode<CanvasItem>("Hud/Combat").Visible.ShouldBeTrue();
    }

    /// <summary>The wardrobe and the character tab both show the weapon equipped.</summary>
    [Test]
    public async Task PreviewsTheEquippedWeapon()
    {
        TabScreen tabbed = game.GetNode<TabScreen>("Hud/Tabs");
        Equip(GearPiece.Of(Weapon.Staff));
        await Frames(5);

        await PressKey(down => customize = down);

        ((Sprite2D)tabbed.FindChild("Preview", true, false)).Texture.ResourceName.ShouldBe("Staff");
        ((Sprite2D)tabbed.FindChild("Picture", true, false)).Texture.ResourceName.ShouldBe("Staff");
    }

    /// <summary>
    /// The map shows the areas discovered, which are those come to and all that join them, and within them only the
    /// places that have been visited. Looking at it goes nowhere.
    /// </summary>
    [Test]
    public async Task ShowsTheMap()
    {
        TabScreen tabbed = game.GetNode<TabScreen>("Hud/Tabs");
        player.Position = level.Door("Cottage").Position;
        await Frames(10);
        await Use();
        await Frames(10);

        await PressKey(down => screening = down);
        tabbed.FindChild("MapTab", true, false).EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);

        MapPage chart = (MapPage)tabbed.FindChild("MapPage", true, false);
        chart.FindChildren("*Plate", nameof(PanelContainer), true, false).Count.ShouldBe(4);
        ((Label)chart.FindChild("VillageZones", true, false)).Text.ShouldBe("Cottage");
        chart.FindChild("WildsZones", true, false).ShouldBeNull();
        chart.Roads.ShouldBe([(Location.Village, Location.Wilds), (Location.Village, Location.Frostfell), (Location.Village, Location.Mirefen)], true);

        foreach (Location place in Enum.GetValues<Location>())
        {
            satchel.Visit(place.ToString());
        }

        await PressKey(down => leave = down);
        await Frames(2);
        await PressKey(down => screening = down);
        tabbed.FindChild("MapTab", true, false).EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        chart.FindChildren("*Plate", nameof(PanelContainer), true, false).Count.ShouldBe(8);
        ((Label)chart.FindChild("VillageZones", true, false)).Text.ShouldBe("Cottage, Tavern, Garrison, Exchange, Pit, Cave, Old Workings, Windspire, Belfry");
        ((Label)chart.FindChild("WildsZones", true, false)).Text.ShouldBe("The Barrow, Orrery");
        chart.Roads.ShouldBe([(Location.Village, Location.Wilds), (Location.Village, Location.Frostfell), (Location.Village, Location.Mirefen), (Location.Wilds, Location.Ashlands), (Location.Wilds, Location.Icefall), (Location.Mirefen, Location.Coast), (Location.Ashlands, Location.Glasslands)], true);
        chart.Selected.ShouldBe(Location.Village);

        ((Button)chart.FindChild("WildsSpot", true, false)).EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(40);

        game.Level.Name.ToString().ShouldBe("Cottage");
        ShownTab().ShouldBe(ScreenTab.Map);
    }

    /// <summary>A place goes on the map once it has been walked into, and stays there.</summary>
    [Test]
    public async Task RemembersWhereItHasBeen()
    {
        Enum.GetValues<Location>().Where(place => satchel.Visited(place.ToString())).ShouldBe([Location.Village]);

        player.Position = level.Door("Cottage").Position;
        await Frames(10);
        await Use();

        Enum.GetValues<Location>().Where(place => satchel.Visited(place.ToString())).ShouldBe([Location.Village, Location.Cottage]);
        kept[^1].Satchel.Visited.ShouldBe(["Village", "Cottage"]);
    }

    /// <summary>A game saved before visits were kept still has the places its acquaintances show, and what joins them.</summary>
    [Test]
    public async Task RetracesAnOlderGame()
    {
        await Reopen(new Campaign { Id = "older", Met = ["miner"] });

        Enum.GetValues<Location>().Where(place => satchel.Visited(place.ToString())).ShouldBe([Location.Village, Location.Cave], true);
        Enum.GetValues<Location>().Where(place => satchel.Revealed(place.ToString())).ShouldBe([Location.Village, Location.Wilds, Location.Frostfell, Location.Mirefen], true);
    }

    /// <summary>Coming to an area puts it on the map with those that join it, and no others.</summary>
    [Test]
    public async Task DiscoversWhatJoinsAnArea()
    {
        // As if the village had never been heard of, and the player were first come to the Wilds.
        satchel.Restore(new SatchelState());

        await Reopen(new Campaign { Id = "stranger", Location = Location.Wilds });

        Enum.GetValues<Location>().Where(place => satchel.Revealed(place.ToString())).ShouldContain(Location.Wilds);
        kept[^1].Satchel.Revealed.ShouldContain("Village");
    }

    /// <summary>A book teaches its trait to whoever reads it, and is not there to read again.</summary>
    [Test]
    public async Task LearnsATraitFromABook()
    {
        Tome tome = level.Tomes.Single(one => one.Trait == Trait.LoyalBeast);
        player.Position = tome.Position + new Vector2(0, -2);
        await Frames(20);
        Offered().ShouldBe("E: Read the book");
        traits.Known(Trait.LoyalBeast).ShouldBeFalse();

        await Use();

        traits.Known(Trait.LoyalBeast).ShouldBeTrue();
        tome.Visible.ShouldBeFalse();
        Offered().ShouldBe("Learned: Loyal Beast");
        kept[^1].Satchel.Learned.ShouldBe(["LoyalBeast"]);
    }

    /// <summary>A trainer teaches what they know when asked, and does not offer it again.</summary>
    [Test]
    public async Task LearnsFromATrainer()
    {
        lesson = new DialogueLesson { Ask = "Teach me.", Lines = ["Watch."], Traits = [Trait.HeavyHands, Trait.ShieldArm] };
        await Reopen(start);
        Npc smith = level.GetNode<Npc>("Npcs/Blacksmith");
        DialogueBox box = game.GetNode<DialogueBox>("Hud/Dialogue");
        player.Position = smith.Position + new Vector2(24, 0);
        await Frames(10);

        await Use();
        await Reply(box, 0);

        // The lesson is given and talk comes back round to where it was asked for.
        Button leaving = (Button)box.FindChild("Reply1", true, false);
        InputEventMouseButton release = new() { ButtonIndex = MouseButton.Left, Pressed = false };
        for (int i = 0; i < 20 && !leaving.Visible; i++)
        {
            ((Control)box.FindChild("Panel", true, false)).EmitSignal(Control.SignalName.GuiInput, release);
            await Frames(2);
        }

        await Reply(box, 1);
        await Finish(box);
        await Frames(3);

        Enum.GetValues<Trait>().Where(traits.Known).ShouldBe([Trait.HeavyHands, Trait.ShieldArm]);
        Offered().ShouldBe("Learned: Heavy Hands, Shield Arm");
        await Frames(150);

        await Use();
        Button reply = (Button)box.FindChild("Reply0", true, false);
        for (int i = 0; i < 120 && !reply.Visible; i++)
        {
            await Frames(1);
        }

        reply.Text.ShouldContain("Goodbye.");
    }

    /// <summary>Winning the champion's trial teaches what no trainer does, and the long list of prizes fits the view.</summary>
    [Test]
    public async Task LearnsFromTheChampionsTrial()
    {
        satchel.Raise("trial:1");
        satchel.Raise("trial:2");
        ArmPlayer();
        player.Position = level.Door("Tavern").Position;
        await Frames(10);
        await Use();
        player.Position = game.Level.Door("Cellar").Position;
        await Frames(10);
        await Use();
        foreach (Enemy enemy in game.Level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        await Frames(5);
        player.Position = game.Level.GetNode<Station>("Stations/Gong").Position;
        await Frames(10);
        await Use();
        game.TrialMenu!.Select(2);
        game.TrialMenu.Accept();
        await PressKey(down => leave = down);
        Battlefield battlefield = game.GetNode<Battlefield>("Battlefield");
        for (int wave = 1; wave <= 4; wave++)
        {
            battlefield._PhysicsProcess(3.1);
            await Frames(2);
            foreach (Enemy enemy in game.Level.Enemies.Where(enemy => !enemy.Sleeping && enemy.Brain!.Alive).ToList())
            {
                enemy.Take(new Hit(10000, HitKind.Execution, 0));
                battlefield.Reward(battlefield.IndexOf(enemy));
            }

            battlefield._PhysicsProcess(0.1);
            await Frames(2);
        }

        game.Trials!.Wins(3).ShouldBe(1);
        traits.Known(Trait.Paragon).ShouldBeTrue();
        Offered().ShouldContain("the Paragon trait");
        game.GetNode<PromptBanner>("Hud/Prompt").GetChild<Control>(0).Size.X.ShouldBeLessThan(600);
    }

    /// <summary>
    /// The gong under the tavern starts a trial, which is shown as it goes, records what falls and pays when it is won.
    /// </summary>
    [Test]
    public async Task HoldsATrialUnderTheTavern()
    {
        Soundtrack music = new();
        game.Soundtrack = music;
        ArmPlayer();
        player.Position = level.Door("Tavern").Position;
        await Frames(10);
        await Use();
        player.Position = game.Level.Door("Cellar").Position;
        await Frames(10);
        Offered().ShouldBe("E: Go down to the fighting pit");
        await Use();
        game.Level.Name.ToString().ShouldBe("Pit");

        // Injection would give each its wits in the real game.
        foreach (Enemy enemy in game.Level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        await Frames(5);
        player.Position = game.Level.GetNode<Station>("Stations/Gong").Position;
        await Frames(10);
        Offered().ShouldBe("E: Sound the trial gong");
        await Use();
        HudMenuTitle().ShouldBe("The trial gong");
        game.TrialMenu!.Accept();
        await PressKey(down => leave = down);
        Battlefield battlefield = game.GetNode<Battlefield>("Battlefield");
        Label name = (Label)game.GetNode("Hud/Combat").FindChild("TrialName", true, false);
        (name.IsVisibleInTree(), name.Text, music.Track).ShouldBe((true, "Initiate's trial", MusicTrack.Pit));
        game.GetNode<PromptBanner>("Hud/Prompt").Visible.ShouldBeFalse();
        int coins = satchel.Coins;
        int draughts = satchel.Count("healing");

        for (int wave = 1; wave <= 3; wave++)
        {
            battlefield._PhysicsProcess(3.1);
            await Frames(2);
            HudText("TrialWave").ShouldStartWith($"Wave {wave} of 3");
            foreach (Enemy enemy in game.Level.Enemies.Where(enemy => !enemy.Sleeping && enemy.Brain!.Alive).ToList())
            {
                enemy.Take(new Hit(10000, HitKind.Execution, 0));
                battlefield.Reward(battlefield.IndexOf(enemy));
            }

            battlefield._PhysicsProcess(0.1);
            await Frames(2);
        }

        name.IsVisibleInTree().ShouldBeFalse();
        game.Trials!.Wins(1).ShouldBe(1);
        game.Trials.Unlocked(2).ShouldBeTrue();
        satchel.Coins.ShouldBeGreaterThanOrEqualTo(coins + 60);
        satchel.Count("healing").ShouldBe(draughts + 3);
        music.Track.ShouldBe(MusicTrack.Indoors);
        (game.Bestiary!.Slain(EnemyKind.Slime), game.Bestiary.Slain(EnemyKind.Skeleton), game.Bestiary.Slain(EnemyKind.Bat)).ShouldBe((2, 2, 2));
    }

    /// <summary>What is felled often enough is hurt more, and the bestiary tab says what is known.</summary>
    [Test]
    public async Task LearnsFromWhatFalls()
    {
        Battlefield battlefield = game.GetNode<Battlefield>("Battlefield");
        for (int i = 0; i < 5; i++)
        {
            game.Bestiary!.Record(EnemyKind.Skeleton);
        }

        await Frames(2);
        battlefield.Boons.Mastery.Rank(EnemyKind.Skeleton).ShouldBe(1);
        battlefield.Local().Mastery.ShouldBe(battlefield.Boons.Mastery);

        TabScreen tabbed = game.GetNode<TabScreen>("Hud/Tabs");
        await PressKey(down => screening = down);
        tabbed.FindChild("BestiaryTab", true, false).EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);

        tabbed.Current.ShouldBe(ScreenTab.Bestiary);
        game.BestiaryMenu!.Rows.ShouldHaveSingleItem().Label.ShouldBe(game.Bestiary!.Entries.Single(entry => entry.Kind == EnemyKind.Skeleton).Name);
    }

    /// <summary>The cottage cauldron opens the alchemy menu.</summary>
    [Test]
    public async Task BrewsInTheCottage()
    {
        player.Position = level.Door("Cottage").Position;
        await Frames(10);
        await Use();
        player.Position = game.Level.GetNode<Station>("Stations/Cauldron").Position;
        await Frames(10);
        Offered().ShouldBe("E: Brew at the cauldron");

        await Use();

        game.GetNode<Label>("Hud/Menu/Title").Text.ShouldBe("The cauldron");
    }

    /// <summary>The satchel key opens the satchel, and the next key changes what is at hand.</summary>
    [Test]
    public async Task OpensTheSatchelAndCyclesTheHand()
    {
        satchel.Add("mana");
        await Frames(3);
        HudText("Belt").ShouldBe("Healing draught");
        HudText("BeltCount").ShouldBe("x2");
        player.Quick.ShouldBe(QuickKind.Drink);
        next = true;
        await Frames(1);
        next = false;
        await Frames(3);
        HudText("Belt").ShouldBe("Mana draught");
        HudText("BeltCount").ShouldBe("x1");

        bag = true;
        await Frames(1);
        bag = false;
        await Frames(3);

        ShownTab().ShouldBe(ScreenTab.Inventory);
    }

    /// <summary>Pressing the use key drinks or throws what is at hand, and each potion does what it says.</summary>
    [Test]
    public async Task DrinksPotions()
    {
        ArmPlayer();
        await Frames(5);
        foreach (string item in new[] { "healing", "mana", "stamina", "strength", "stoneskin", "veil", "firepot" })
        {
            satchel.Restore(new SatchelState { Items = new() { [item] = 1 }, Selected = item });

            // A fresh move set each time spares waiting out the pause between items, which keeps this test quick.
            player.Combat = new PlayerCombat(vitals);
            vitals.Restore();
            vitals.Damage(70);
            vitals.SpendMana(90);
            vitals.SpendStamina(90);

            drinking = true;
            await Frames(1);
            drinking = false;
            await Frames(36);

            satchel.Count(item).ShouldBe(0, item);
            if (item == "healing")
            {
                vitals.Health.ShouldBe(80);
            }

            if (item == "mana")
            {
                vitals.Mana.ShouldBeGreaterThan(70);
            }

            if (item == "stamina")
            {
                vitals.Stamina.ShouldBe(vitals.Max);
            }
        }

        buffs.Remaining(Buff.Strength).ShouldBeGreaterThan(10);
        buffs.Remaining(Buff.Stoneskin).ShouldBeGreaterThan(10);
        buffs.Remaining(Buff.Veil).ShouldBeGreaterThan(0);
        HudText("Effects").ShouldContain("Strength");
    }

    /// <summary>An enemy felled in the Wilds puts its loot in the satchel.</summary>
    [Test]
    public async Task CollectsLoot()
    {
        ArmPlayer();
        await Cross("Wilds");
        Enemy target = game.Level.Enemies.First();
        foreach (Enemy enemy in game.Level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        await Frames(5);
        target.Take(new Hit(target.Brain!.Health - 1, HitKind.Light, 0));
        player.Position = target.Position + new Vector2(-60, 0);
        player.Motor!.Face(true);
        await Frames(2);

        game.GetNode<Battlefield>("Battlefield").ThrowFlask(40);
        await Frames(60);

        target.Brain.Alive.ShouldBeFalse();
        satchel.Count("bone").ShouldBe(2);
    }

    /// <summary>The spawn point and every checkpoint have ground under them.</summary>
    [Test]
    public void RespawnPointsAreOverGround()
    {
        TileMapLayer terrain = level.GetNode<TileMapLayer>("Terrain");
        IEnumerable<Vector2> points = level.GetNode("Checkpoints").GetChildren().Cast<Marker2D>().Select(m => m.Position).Append(level.SpawnPoint);

        foreach (Vector2 point in points)
        {
            terrain.GetCellSourceId(terrain.LocalToMap(point)).ShouldBe(0);
        }
    }

    // Gives the game the sample quests and a record of what it asks to be heard.
    private List<Sound> UseQuests()
    {
        QuestLog log = new(satchel, game.Workshop!) { List = SampleQuests.All };
        game.Quests = log;
        game.JournalMenu = new JournalMenu(log, game.Workshop!);
        List<Sound> heard = [];
        Sounds sounds = new();
        sounds.Played += heard.Add;
        game.Sounds = sounds;
        return heard;
    }

    private async Task Reply(DialogueBox box, int index)
    {
        // The reply is only on offer once the line is written out.
        Button reply = (Button)box.FindChild($"Reply{index}", true, false);
        for (int i = 0; i < 120 && !reply.Visible; i++)
        {
            await Frames(1);
        }

        reply.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
    }

    private async Task Finish(DialogueBox box)
    {
        InputEventMouseButton release = new() { ButtonIndex = MouseButton.Left, Pressed = false };
        for (int i = 0; i < 10 && box.Visible; i++)
        {
            ((Control)box.FindChild("Panel", true, false)).EmitSignal(Control.SignalName.GuiInput, release);
            await Frames(1);
        }

        box.Visible.ShouldBeFalse();
        await Frames(5);
    }

    private DialogueScript Script(params string[] characters)
        => new()
        {
            Characters = characters.ToDictionary(id => id, id => new DialogueSpeaker
            {
                Name = id,
                Start = "hello",
                Nodes = new Dictionary<string, DialogueNode> { ["hello"] = new() { Lines = ["Hello."], Choices = id == "smith" && lesson is not null ? [new DialogueChoice { Text = "Goodbye." }] : [] } },
                Lesson = id == "smith" ? lesson : null,
            }),
        };

    private IAsset<PackedScene> Scene(string name)
    {
        Mock<IAsset<PackedScene>> asset = new Mock<IAsset<PackedScene>>();
        asset.Setup(a => a.Load()).Returns(Task.FromResult(GD.Load<PackedScene>($"res://Scenes/{name}.tscn")));
        return asset.Object;
    }

    private async Task GoDown()
    {
        ArmPlayer();
        player.Position = level.Door("CaveWest").Position;
        await Frames(10);
        await Use();
        player.Position = game.Level.Door("Workings").Position;
        await Frames(10);
        Offered().ShouldBe("E: Take the winch down");
        await Use();
        game.Level.Name.ToString().ShouldBe("Workings");
        GiveWits();
        await Frames(10);
    }

    // Injection would give each its wits in the real game.
    private void GiveWits()
    {
        foreach (Enemy enemy in game.Level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }
    }

    // Felled without reward, so that no coin of theirs is mixed in with the haul's.
    private async Task ClearChamber(int chamber)
    {
        foreach (Enemy enemy in game.Level.Enemies.Where(enemy => enemy.Chamber == chamber && !enemy.Sleeping).ToList())
        {
            enemy.Take(new Hit(10000, HitKind.Execution, 0));
        }

        await Frames(10);
    }

    private IEnumerable<Station> Stones()
        => game.Level.GetNode("Stations").GetChildren().OfType<Station>().Where(station => station.Kind == StationKind.Altar).OrderBy(station => station.Position.X);

    // Gives the game's player a move set and the battlefield its senses, which injection would in the real game.
    private void ArmPlayer()
    {
        player.Combat = new PlayerCombat(vitals);
        Mock<IInput> drink = new Mock<IInput>();
        drink.Setup(i => i.IsJustPressed()).Returns(() => drinking);
        player.UseItem = drink.Object;
        game.GetNode<Battlefield>("Battlefield").Perception = new Perception();
    }

    private async Task PressRide()
    {
        // Exactly one physics step sees the press, or it would mount and dismount at once.
        ride = true;
        await Frames(1);
        ride = false;
        await Frames(5);
    }

    private string HudMenuTitle() => game.GetNode<Label>("Hud/Menu/Title").Text;

    // Equips or takes off, as choosing it from the gear tab does.
    private void Equip(GearPiece piece) => equipment.Toggle(piece);

    private ScreenTab? ShownTab()
    {
        TabScreen tabbed = game.GetNode<TabScreen>("Hud/Tabs");
        return tabbed.Visible ? tabbed.Current : null;
    }

    // Exactly one physics step sees the press, or what it opens would be closed again at once.
    private async Task PressKey(Action<bool> key)
    {
        key(true);
        await Frames(1);
        key(false);
        await Frames(3);
    }

    private IInput Held(Func<bool> down)
    {
        Mock<IInput> input = new Mock<IInput>();
        input.Setup(i => i.IsJustPressed()).Returns(down);
        return input.Object;
    }

    private string Offered()
    {
        PromptBanner banner = game.GetNode<PromptBanner>("Hud/Prompt");
        return banner.Key.Length > 0 ? $"{banner.Key}: {banner.Message}" : banner.Message;
    }

    private string HudText(string name) => ((Label)game.GetNode("Hud/Combat").FindChild(name, true, false)).Text;

    private async Task ToTheBank()
    {
        game.Angler = new Angler { Roll = () => 0 };
        player.Position = level.Fishing.First().Position;
        await Frames(10);
    }

    // Exactly one physics step sees the press: a second would pull a line just cast.
    private async Task Tap()
    {
        interact = true;
        await Frames(1);
        interact = false;
        await Frames(5);
    }

    private async Task UntilBitten()
    {
        for (int i = 0; i < 200 && game.Angler!.State != AnglerState.Bite; i++)
        {
            await Frames(1);
        }

        await Frames(2);
    }

    // Out by a door of the area the player is in, across the wilderness and into the area at the far end.
    private async Task Cross(string door)
    {
        player.Position = game.Level.Door(door).Position;
        await Frames(10);
        await Use();
        player.Position = game.Level.Doors.Single(way => way.Prompt.StartsWith("Go on", StringComparison.Ordinal)).Position;
        await Frames(10);
        await Use();
    }

    private async Task Use()
    {
        interact = true;
        await Frames(3);
        interact = false;
        await Frames(40);
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    /// <summary>People, doors and scenery come and go with the story, and are all hidden where there is none.</summary>
    [Test]
    public async Task StagesTheWorldByTheStory()
    {
        Npc tamsin = level.Npcs.Single(npc => npc.Character == "tamsin");
        Staged banner = level.Staged.Single(staged => staged.Appears == "moot:won;moot:for:wardens");
        await Frames(5);
        (tamsin.Away, banner.Visible).ShouldBe((true, false));

        Story story = new(satchel);
        game.Story = story;
        await Frames(5);
        (tamsin.Away, banner.Visible).ShouldBe((true, false));

        satchel.Complete("quiet");
        story.Set("moot:won");
        story.Set("moot:for:wardens");
        await Frames(5);
        (tamsin.Away, banner.Visible).ShouldBe((false, true));

        story.Set("ending:done");
        await Frames(5);
        tamsin.Away.ShouldBeTrue();
    }

    /// <summary>A hall's standing is announced in words as it changes.</summary>
    [Test]
    public async Task AnnouncesAHallsStance()
    {
        Story story = new(satchel);
        game.Story = story;
        story.Set("met:league");
        await Frames(5);

        story.Shift(Faction.League, 3);
        await Frames(5);

        Offered().ShouldBe("The Lantern League: Trusted");
    }
}

