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
    private readonly List<Appearance> saved = [];
    private readonly List<Appearance> worn = [];

    /// <summary>Loads a fresh game with the player's input under the test's control.</summary>
    [Setup]
    public async Task Load()
    {
        move = 0;
        interact = false;
        customize = false;
        leave = false;
        saved.Clear();
        worn.Clear();
        game = GD.Load<PackedScene>("res://Scenes/Game.tscn").Instantiate<Game>();
        player = game.GetNode<Player>("Player");
        Mock<IInputAxis> axis = new Mock<IInputAxis>();
        axis.Setup(a => a.Value).Returns(() => move);
        player.Move = axis.Object;
        player.Jump = new Mock<IInput>().Object;
        player.Attack = new Mock<IInput>().Object;
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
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
        Mock<IAppearanceStore> store = new Mock<IAppearanceStore>();
        store.Setup(s => s.Load(The<CancellationToken>.IsAnyValue)).Returns(Task.FromResult(new Appearance { Hat = Hat.Straw }));
        store.Setup(s => s.Save(The<Appearance>.IsAnyValue, The<CancellationToken>.IsAnyValue))
            .Returns<Appearance, CancellationToken>((appearance, _) =>
            {
                saved.Add(appearance);
                return Task.CompletedTask;
            });
        game.Store = store.Object;
        Mock<IOutfitter> outfitter = new Mock<IOutfitter>();
        outfitter.Setup(o => o.Dress(The<Appearance>.IsAnyValue, The<CancellationToken>.IsAnyValue))
            .Returns<Appearance, CancellationToken>((appearance, _) =>
            {
                worn.Add(appearance);
                return Task.FromResult<Texture2D>(new PlaceholderTexture2D { ResourceName = appearance.Weapon.ToString() });
            });
        game.Outfitter = outfitter.Object;
        CustomizeScreen screen = game.GetNode<CustomizeScreen>("Hud/Customize");
        screen.Customizer = new Customizer(new Palette());
        Mock<IDialogueLibrary> library = new Mock<IDialogueLibrary>();
        library.Setup(l => l.Load(The<CancellationToken>.IsAnyValue)).Returns(Task.FromResult(Script("smith", "village_cat", "farmer", "miner")));
        game.Dialogue = library.Object;
        DialogueBox box = game.GetNode<DialogueBox>("Hud/Dialogue");
        box.Conversation = new Conversation();
        Mock<IInput> back = new Mock<IInput>();
        back.Setup(i => i.IsJustPressed()).Returns(() => leave);
        box.Back = back.Object;
        TestScene.AddChild(game);
        level = game.GetNode<Level>("Level");
        await Frames(30);
    }

    /// <summary>Removes the game.</summary>
    [Cleanup]
    public void Unload() => game.Free();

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
            ("Cottage", "Cottage", "Exit"), ("Tavern", "Tavern", "Exit"), ("CaveWest", "Cave", "West"), ("CaveEast", "Cave", "East"),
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
        Label prompt = game.GetNode<Label>("Hud/Prompt");
        await Use();
        prompt.Visible.ShouldBeFalse();
        game.Level.ShouldBeSameAs(level);

        player.Position = level.Door("Tavern").Position;
        await Frames(10);

        prompt.Visible.ShouldBeTrue();
        prompt.Text.ShouldBe("E: Enter the tavern");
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

    /// <summary>Customizing holds the player still, wears each change and saves on closing.</summary>
    [Test]
    public async Task CustomizesAndSaves()
    {
        CustomizeScreen screen = game.GetNode<CustomizeScreen>("Hud/Customize");
        customize = true;
        await Frames(1);
        await Frames(1);
        customize = false;
        screen.Visible.ShouldBeTrue();
        Vector2 before = player.Position;
        move = 1;
        await Frames(10);
        player.Position.ShouldBe(before);

        screen.FindChild("WeaponForward", true, false).EmitSignal(Button.SignalName.Pressed);
        screen.FindChild("DoneForward", true, false).EmitSignal(Button.SignalName.Pressed);
        await Frames(10);

        Appearance chosen = new() { Hat = Hat.Straw, Weapon = Weapon.Axe };
        worn[^1].ShouldBe(chosen);
        saved.ShouldBe([chosen]);
        screen.Visible.ShouldBeFalse();
        player.Position.X.ShouldBeGreaterThan(before.X);
    }

    /// <summary>A character within reach is offered, and talking holds the player while both face each other.</summary>
    [Test]
    public async Task TalksToACharacter()
    {
        Npc smith = level.GetNode<Npc>("Npcs/Blacksmith");
        DialogueBox box = game.GetNode<DialogueBox>("Hud/Dialogue");
        player.Position = smith.Position + new Vector2(24, 0);
        await Frames(10);
        game.GetNode<Label>("Hud/Prompt").Text.ShouldBe("E: Talk to smith");

        interact = true;
        await Frames(1);
        await Frames(1);
        interact = false;

        box.Visible.ShouldBeTrue();
        player.Held.ShouldBeTrue();
        player.GetNode<Sprite2D>("Sprite").Texture.ResourceName.ShouldBe("None");
        player.GetNode<Sprite2D>("Sprite").FlipH.ShouldBeTrue();
        smith.GetNode<Sprite2D>("Sprite").FlipH.ShouldBeFalse();
        game.GetNode<CanvasItem>("Hud/Controls").Visible.ShouldBeFalse();
        game.GetNode<Label>("Hud/Prompt").Visible.ShouldBeFalse();
        float before = player.Position.X;
        move = 1;
        customize = true;
        await Frames(10);
        player.Position.X.ShouldBe(before, 0.5);
        game.GetNode<CanvasItem>("Hud/Customize").Visible.ShouldBeFalse();
        customize = false;

        leave = true;
        await Frames(2);
        leave = false;
        await Frames(10);

        player.Held.ShouldBeFalse();
        player.GetNode<Sprite2D>("Sprite").Texture.ResourceName.ShouldBe("Sword");
        player.Position.X.ShouldBeGreaterThan(before);
        game.GetNode<CanvasItem>("Hud/Controls").Visible.ShouldBeTrue();
    }

    /// <summary>A doorway is offered ahead of a character standing by it.</summary>
    [Test]
    public async Task PrefersADoorToACharacter()
    {
        Npc cat = level.GetNode<Npc>("Npcs/Cat");
        player.Position = level.Door("Cottage").Position + new Vector2(16, 0);
        cat.Reaches(player.Position).ShouldBeTrue();
        await Frames(10);

        game.GetNode<Label>("Hud/Prompt").Text.ShouldBe("E: Enter the cottage");
    }

    /// <summary>Nothing is offered away from every door and character.</summary>
    [Test]
    public async Task OffersNothingInTheOpen()
    {
        await Use();

        game.GetNode<Label>("Hud/Prompt").Visible.ShouldBeFalse();
        game.GetNode<CanvasItem>("Hud/Dialogue").Visible.ShouldBeFalse();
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

    private DialogueScript Script(params string[] characters)
        => new()
        {
            Characters = characters.ToDictionary(id => id, id => new DialogueSpeaker
            {
                Name = id,
                Start = "hello",
                Nodes = new Dictionary<string, DialogueNode> { ["hello"] = new() { Lines = ["Hello."] } },
            }),
        };

    private IAsset<PackedScene> Scene(string name)
    {
        Mock<IAsset<PackedScene>> asset = new Mock<IAsset<PackedScene>>();
        asset.Setup(a => a.Load()).Returns(Task.FromResult(GD.Load<PackedScene>($"res://Scenes/{name}.tscn")));
        return asset.Object;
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
}
