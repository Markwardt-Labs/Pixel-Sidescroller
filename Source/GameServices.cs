namespace Markwardt.PixelSidescroller;

/// <summary>
/// Composition root autoload. In Debug builds, launching with <c>--run-tests</c> runs the GoDotTest suite
/// instead of building the service container.
/// </summary>
internal sealed partial class GameServices : ServiceManager
{
#if DEBUG
    private static bool testsStarted;
#endif

    /// <summary>Registers the player's tuning values and save files, and this project's scenes, textures, sounds, data and inputs.</summary>
    /// <param name="services">The service collection to register into.</param>
    protected override void Configure(IServiceCollection services)
    {
        services.AddSingleton(new PlayerSettings());
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new CampaignFolder
        {
            Path = Godot.ProjectSettings.GlobalizePath("user://saves"),
            Visits = Godot.ProjectSettings.GlobalizePath("user://joined"),
            EarlierSatchel = Godot.ProjectSettings.GlobalizePath("user://satchel.json"),
            EarlierAppearance = Godot.ProjectSettings.GlobalizePath("user://appearance.json"),
        });
        services.AddSingleton(new DisplayFile { Path = Godot.ProjectSettings.GlobalizePath("user://display.txt") });
        services.AddSingleton(new LoudnessFile { Path = Godot.ProjectSettings.GlobalizePath("user://volume.txt") });
        services.AddSingleton(new JoinFile { Path = Godot.ProjectSettings.GlobalizePath("user://network.json") });
        services.AddScene(SceneKeys.MainMenu, "res://Scenes/MainMenu.tscn");
        services.AddScene(SceneKeys.Game, "res://Scenes/Game.tscn");
        services.AddAsset<Json>(DataKeys.Dialogue, "res://Assets/Dialogue/Dialogue.json");
        services.AddAsset<Json>(DataKeys.Quests, "res://Assets/Quests/Quests.json");
        services.AddScene(SceneKeys.Village, "res://Scenes/Level.tscn");
        services.AddScene(SceneKeys.Cottage, "res://Scenes/Cottage.tscn");
        services.AddScene(SceneKeys.Tavern, "res://Scenes/Tavern.tscn");
        services.AddScene(SceneKeys.Cave, "res://Scenes/Cave.tscn");
        services.AddScene(SceneKeys.Wilds, "res://Scenes/Wilds.tscn");
        services.AddScene(SceneKeys.Barrow, "res://Scenes/Barrow.tscn");
        services.AddScene(SceneKeys.Frostfell, "res://Scenes/Frostfell.tscn");
        services.AddScene(SceneKeys.Mirefen, "res://Scenes/Mirefen.tscn");
        services.AddScene(SceneKeys.Ashlands, "res://Scenes/Ashlands.tscn");
        services.AddScene(SceneKeys.Icefall, "res://Scenes/Icefall.tscn");
        services.AddScene(SceneKeys.Coast, "res://Scenes/Coast.tscn");
        services.AddScene(SceneKeys.Glasslands, "res://Scenes/Glasslands.tscn");
        services.AddScene(SceneKeys.Longhouse, "res://Scenes/Longhouse.tscn");
        services.AddScene(SceneKeys.Lighthouse, "res://Scenes/Lighthouse.tscn");
        services.AddScene(SceneKeys.Glassworks, "res://Scenes/Glassworks.tscn");
        services.AddScene(SceneKeys.Workings, "res://Scenes/Workings.tscn");
        services.AddScene(SceneKeys.Garrison, "res://Scenes/Garrison.tscn");
        services.AddScene(SceneKeys.Exchange, "res://Scenes/Exchange.tscn");
        services.AddScene(SceneKeys.Kiln, "res://Scenes/Kiln.tscn");
        services.AddScene(SceneKeys.Orrery, "res://Scenes/Orrery.tscn");
        services.AddScene(SceneKeys.Belfry, "res://Scenes/Belfry.tscn");
        services.AddScene(SceneKeys.Spire, "res://Scenes/Spire.tscn");
        services.AddScene(SceneKeys.Pit, "res://Scenes/Pit.tscn");
        services.AddInputAxis(ActionKeys.Move, "move_left", "move_right");
        services.AddInput(ActionKeys.Jump, "jump");
        services.AddInput(ActionKeys.Attack, "attack");
        services.AddInput(ActionKeys.Interact, "interact");
        services.AddInput(ActionKeys.Customize, "customize");
        services.AddInput(ActionKeys.MenuUp, "menu_up");
        services.AddInput(ActionKeys.MenuDown, "menu_down");
        services.AddInput(ActionKeys.MenuLeft, "menu_left");
        services.AddInput(ActionKeys.MenuRight, "menu_right");
        services.AddInput(ActionKeys.MenuAccept, "menu_accept");
        services.AddInput(ActionKeys.MenuClose, "menu_close");
        services.AddInput(ActionKeys.Secondary, "secondary");
        services.AddInput(ActionKeys.Special, "special");
        services.AddInput(ActionKeys.Extra, "extra");
        services.AddInput(ActionKeys.Sprint, "sprint");
        services.AddInput(ActionKeys.Crouch, "crouch");
        services.AddInput(ActionKeys.AimUp, "aim_up");
        services.AddAsset<Texture2D>(TextureKeys.SeatTunic, "res://Assets/Hero/SeatTunic.png");
        services.AddAsset<Texture2D>(TextureKeys.SeatArmor, "res://Assets/Hero/SeatArmor.png");
        services.AddAsset<Texture2D>(TextureKeys.SeatRobe, "res://Assets/Hero/SeatRobe.png");
        services.AddAsset<Texture2D>(TextureKeys.SeatDress, "res://Assets/Hero/SeatDress.png");
        services.AddAsset<Texture2D>(MountKeys.Horse, "res://Assets/Mounts/Horse.png");
        services.AddAsset<Texture2D>(MountKeys.Wolf, "res://Assets/Mounts/Wolf.png");
        services.AddAsset<Texture2D>(MountKeys.Boar, "res://Assets/Mounts/Boar.png");
        services.AddInput(ActionKeys.Ride, "ride");
        services.AddInput(ActionKeys.MountAttack, "mount_attack");
        services.AddInput(ActionKeys.Dodge, "dodge");
        services.AddInput(ActionKeys.Sheathe, "sheathe");
        services.AddInput(ActionKeys.Art, "art");
        services.AddInput(ActionKeys.UseItem, "use_item");
        services.AddInput(ActionKeys.NextItem, "next_item");
        services.AddInput(ActionKeys.Satchel, "satchel");
        services.AddInput(ActionKeys.Traits, "traits");
        services.AddInput(ActionKeys.Screens, "screens");
        services.AddInput(ActionKeys.Journal, "journal");
        services.AddInput(ActionKeys.Map, "map");
        services.AddInput(ActionKeys.Fullscreen, "toggle_fullscreen");
        services.AddInput(ActionKeys.Pause, "pause");
        services.AddAsset<Texture2D>(ItemKeys.Icons, "res://Assets/Items/Icons.png");
        services.AddAsset<Texture2D>(TextureKeys.MapGroundTiles, "res://Assets/Map/Terrain.png");
        services.AddAsset<Texture2D>(TextureKeys.MapRoadTiles, "res://Assets/Map/Roads.png");
        services.AddAsset<Texture2D>(TextureKeys.MapTrees, "res://Assets/Map/Trees.png");
        services.AddAsset<Texture2D>(TextureKeys.MapRocks, "res://Assets/Map/Rocks.png");
        services.AddAsset<Texture2D>(TextureKeys.MapLandmarks, "res://Assets/Map/Landmarks.png");
        services.AddAsset<Json>(DataKeys.Recipes, "res://Assets/Crafting/Recipes.json");
        services.AddAsset<Texture2D>(EffectKeys.Arrow, "res://Assets/Effects/Arrow.png");
        services.AddAsset<Texture2D>(EffectKeys.EnemyArrow, "res://Assets/Effects/EnemyArrow.png");
        services.AddAsset<Texture2D>(EffectKeys.Firebolt, "res://Assets/Effects/Firebolt.png");
        services.AddAsset<Texture2D>(EffectKeys.Stone, "res://Assets/Effects/Stone.png");
        services.AddAsset<Texture2D>(EffectKeys.Coin, "res://Assets/Items/Coin.png");
        services.AddAsset<Texture2D>(EffectKeys.Flames, "res://Assets/Effects/Flames.png");
        services.AddAsset<Texture2D>(EffectKeys.Ice, "res://Assets/Effects/Ice.png");
        services.AddAsset<Texture2D>(HoundKeys.Biscuit, "res://Assets/Characters/Hound.png");
        services.AddAsset<Texture2D>(TextureKeys.WeaponBow, "res://Assets/Hero/WeaponBow.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyTunic, "res://Assets/Hero/BodyTunic.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyArmor, "res://Assets/Hero/BodyArmor.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyRobe, "res://Assets/Hero/BodyRobe.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyTunicFeminine, "res://Assets/Hero/BodyTunicFeminine.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyArmorFeminine, "res://Assets/Hero/BodyArmorFeminine.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyRobeFeminine, "res://Assets/Hero/BodyRobeFeminine.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyDressFeminine, "res://Assets/Hero/BodyDressFeminine.png");
        services.AddAsset<Texture2D>(TextureKeys.HairShort, "res://Assets/Hero/HairShort.png");
        services.AddAsset<Texture2D>(TextureKeys.HairLong, "res://Assets/Hero/HairLong.png");
        services.AddAsset<Texture2D>(TextureKeys.HairPonytail, "res://Assets/Hero/HairPonytail.png");
        services.AddAsset<Texture2D>(TextureKeys.HairBun, "res://Assets/Hero/HairBun.png");
        services.AddAsset<Texture2D>(TextureKeys.HairMohawk, "res://Assets/Hero/HairMohawk.png");
        services.AddAsset<Texture2D>(TextureKeys.HairCurly, "res://Assets/Hero/HairCurly.png");
        services.AddAsset<Texture2D>(TextureKeys.HairBob, "res://Assets/Hero/HairBob.png");
        services.AddAsset<Texture2D>(TextureKeys.HairBraid, "res://Assets/Hero/HairBraid.png");
        services.AddAsset<Texture2D>(TextureKeys.HatWizard, "res://Assets/Hero/HatWizard.png");
        services.AddAsset<Texture2D>(TextureKeys.HatHelmet, "res://Assets/Hero/HatHelmet.png");
        services.AddAsset<Texture2D>(TextureKeys.HatStraw, "res://Assets/Hero/HatStraw.png");
        services.AddAsset<Texture2D>(TextureKeys.HatFeather, "res://Assets/Hero/HatFeather.png");
        services.AddAsset<Texture2D>(TextureKeys.HatCrown, "res://Assets/Hero/HatCrown.png");
        services.AddAsset<Texture2D>(TextureKeys.HatBandana, "res://Assets/Hero/HatBandana.png");
        services.AddAsset<Texture2D>(TextureKeys.WeaponSword, "res://Assets/Hero/WeaponSword.png");
        services.AddAsset<Texture2D>(TextureKeys.WeaponAxe, "res://Assets/Hero/WeaponAxe.png");
        services.AddAsset<Texture2D>(TextureKeys.WeaponSpear, "res://Assets/Hero/WeaponSpear.png");
        services.AddAsset<Texture2D>(TextureKeys.WeaponHammer, "res://Assets/Hero/WeaponHammer.png");
        services.AddAsset<Texture2D>(TextureKeys.WeaponStaff, "res://Assets/Hero/WeaponStaff.png");
        services.AddAsset<Texture2D>(TextureKeys.WeaponDagger, "res://Assets/Hero/WeaponDagger.png");
        services.AddAsset<Texture2D>(TextureKeys.StowSword, "res://Assets/Hero/StowSword.png");
        services.AddAsset<Texture2D>(TextureKeys.StowAxe, "res://Assets/Hero/StowAxe.png");
        services.AddAsset<Texture2D>(TextureKeys.StowSpear, "res://Assets/Hero/StowSpear.png");
        services.AddAsset<Texture2D>(TextureKeys.StowHammer, "res://Assets/Hero/StowHammer.png");
        services.AddAsset<Texture2D>(TextureKeys.StowStaff, "res://Assets/Hero/StowStaff.png");
        services.AddAsset<Texture2D>(TextureKeys.StowDagger, "res://Assets/Hero/StowDagger.png");
        services.AddAsset<Texture2D>(TextureKeys.StowBow, "res://Assets/Hero/StowBow.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyTunicShield, "res://Assets/Hero/BodyTunicShield.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyTunicGrip, "res://Assets/Hero/BodyTunicGrip.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyArmorShield, "res://Assets/Hero/BodyArmorShield.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyArmorGrip, "res://Assets/Hero/BodyArmorGrip.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyRobeShield, "res://Assets/Hero/BodyRobeShield.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyRobeGrip, "res://Assets/Hero/BodyRobeGrip.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyTunicFeminineShield, "res://Assets/Hero/BodyTunicFeminineShield.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyTunicFeminineGrip, "res://Assets/Hero/BodyTunicFeminineGrip.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyArmorFeminineShield, "res://Assets/Hero/BodyArmorFeminineShield.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyArmorFeminineGrip, "res://Assets/Hero/BodyArmorFeminineGrip.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyRobeFeminineShield, "res://Assets/Hero/BodyRobeFeminineShield.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyRobeFeminineGrip, "res://Assets/Hero/BodyRobeFeminineGrip.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyDressFeminineShield, "res://Assets/Hero/BodyDressFeminineShield.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyDressFeminineGrip, "res://Assets/Hero/BodyDressFeminineGrip.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyTunicAim, "res://Assets/Hero/BodyTunicAim.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyArmorAim, "res://Assets/Hero/BodyArmorAim.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyRobeAim, "res://Assets/Hero/BodyRobeAim.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyTunicFeminineAim, "res://Assets/Hero/BodyTunicFeminineAim.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyArmorFeminineAim, "res://Assets/Hero/BodyArmorFeminineAim.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyRobeFeminineAim, "res://Assets/Hero/BodyRobeFeminineAim.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyDressFeminineAim, "res://Assets/Hero/BodyDressFeminineAim.png");
        services.AddAsset<Texture2D>(TextureKeys.WeaponGreatsword, "res://Assets/Hero/WeaponGreatsword.png");
        services.AddAsset<Texture2D>(TextureKeys.StowGreatsword, "res://Assets/Hero/StowGreatsword.png");
        services.AddAsset<Texture2D>(TextureKeys.WeaponGreataxe, "res://Assets/Hero/WeaponGreataxe.png");
        services.AddAsset<Texture2D>(TextureKeys.StowGreataxe, "res://Assets/Hero/StowGreataxe.png");
        services.AddAsset<Texture2D>(TextureKeys.WeaponHalberd, "res://Assets/Hero/WeaponHalberd.png");
        services.AddAsset<Texture2D>(TextureKeys.StowHalberd, "res://Assets/Hero/StowHalberd.png");
        services.AddAsset<Texture2D>(TextureKeys.ShieldBuckler, "res://Assets/Hero/ShieldBuckler.png");
        services.AddAsset<Texture2D>(TextureKeys.ShieldKite, "res://Assets/Hero/ShieldKite.png");
        services.AddAsset<Texture2D>(TextureKeys.ShieldTower, "res://Assets/Hero/ShieldTower.png");
        services.AddAsset<Texture2D>(TextureKeys.Shrine, "res://Assets/Props/Shrine.png");
        services.AddAsset<AudioStream>(SoundKeys.Swing, "res://Assets/Sounds/Swing.wav");
        services.AddAsset<AudioStream>(SoundKeys.HeavySwing, "res://Assets/Sounds/HeavySwing.wav");
        services.AddAsset<AudioStream>(SoundKeys.Hit, "res://Assets/Sounds/Hit.wav");
        services.AddAsset<AudioStream>(SoundKeys.HeavyHit, "res://Assets/Sounds/HeavyHit.wav");
        services.AddAsset<AudioStream>(SoundKeys.Block, "res://Assets/Sounds/Block.wav");
        services.AddAsset<AudioStream>(SoundKeys.Parry, "res://Assets/Sounds/Parry.wav");
        services.AddAsset<AudioStream>(SoundKeys.Hurt, "res://Assets/Sounds/Hurt.wav");
        services.AddAsset<AudioStream>(SoundKeys.Defeat, "res://Assets/Sounds/Defeat.wav");
        services.AddAsset<AudioStream>(SoundKeys.EnemyDeath, "res://Assets/Sounds/EnemyDeath.wav");
        services.AddAsset<AudioStream>(SoundKeys.Bow, "res://Assets/Sounds/Bow.wav");
        services.AddAsset<AudioStream>(SoundKeys.ArrowHit, "res://Assets/Sounds/ArrowHit.wav");
        services.AddAsset<AudioStream>(SoundKeys.Fire, "res://Assets/Sounds/Fire.wav");
        services.AddAsset<AudioStream>(SoundKeys.Explosion, "res://Assets/Sounds/Explosion.wav");
        services.AddAsset<AudioStream>(SoundKeys.Frost, "res://Assets/Sounds/Frost.wav");
        services.AddAsset<AudioStream>(SoundKeys.Lightning, "res://Assets/Sounds/Lightning.wav");
        services.AddAsset<AudioStream>(SoundKeys.Heal, "res://Assets/Sounds/Heal.wav");
        services.AddAsset<AudioStream>(SoundKeys.Smoke, "res://Assets/Sounds/Smoke.wav");
        services.AddAsset<AudioStream>(SoundKeys.Jump, "res://Assets/Sounds/Jump.wav");
        services.AddAsset<AudioStream>(SoundKeys.Land, "res://Assets/Sounds/Land.wav");
        services.AddAsset<AudioStream>(SoundKeys.Door, "res://Assets/Sounds/Door.wav");
        services.AddAsset<AudioStream>(SoundKeys.Whistle, "res://Assets/Sounds/Whistle.wav");
        services.AddAsset<AudioStream>(SoundKeys.Gather, "res://Assets/Sounds/Gather.wav");
        services.AddAsset<AudioStream>(SoundKeys.Craft, "res://Assets/Sounds/Craft.wav");
        services.AddAsset<AudioStream>(SoundKeys.Brew, "res://Assets/Sounds/Brew.wav");
        services.AddAsset<AudioStream>(SoundKeys.Drink, "res://Assets/Sounds/Drink.wav");
        services.AddAsset<AudioStream>(SoundKeys.MenuMove, "res://Assets/Sounds/MenuMove.wav");
        services.AddAsset<AudioStream>(SoundKeys.MenuSelect, "res://Assets/Sounds/MenuSelect.wav");
        services.AddAsset<AudioStream>(SoundKeys.Talk, "res://Assets/Sounds/Talk.wav");
        services.AddAsset<AudioStream>(SoundKeys.QuestAccept, "res://Assets/Sounds/QuestAccept.wav");
        services.AddAsset<AudioStream>(SoundKeys.QuestReady, "res://Assets/Sounds/QuestReady.wav");
        services.AddAsset<AudioStream>(SoundKeys.QuestComplete, "res://Assets/Sounds/QuestComplete.wav");
        services.AddAsset<AudioStream>(SoundKeys.Screech, "res://Assets/Sounds/Screech.wav");
        services.AddAsset<AudioStream>(SoundKeys.Roar, "res://Assets/Sounds/Roar.wav");
        services.AddAsset<AudioStream>(SoundKeys.Slam, "res://Assets/Sounds/Slam.wav");
        services.AddAsset<AudioStream>(SoundKeys.Victory, "res://Assets/Sounds/Victory.wav");
        services.AddAsset<AudioStream>(SoundKeys.Dodge, "res://Assets/Sounds/Dodge.wav");
        services.AddAsset<AudioStream>(SoundKeys.Coin, "res://Assets/Sounds/Coin.wav");
        services.AddAsset<AudioStream>(SoundKeys.Chest, "res://Assets/Sounds/Chest.wav");
        services.AddAsset<AudioStream>(SoundKeys.Shatter, "res://Assets/Sounds/Shatter.wav");
        services.AddAsset<AudioStream>(SoundKeys.Spring, "res://Assets/Sounds/Spring.wav");
        services.AddAsset<AudioStream>(SoundKeys.Squelch, "res://Assets/Sounds/Squelch.wav");
        services.AddAsset<AudioStream>(SoundKeys.Howl, "res://Assets/Sounds/Howl.wav");
        services.AddAsset<AudioStream>(SoundKeys.Crack, "res://Assets/Sounds/Crack.wav");
        services.AddAsset<AudioStream>(SoundKeys.Gong, "res://Assets/Sounds/Gong.wav");
        services.AddAsset<AudioStream>(SoundKeys.Croak, "res://Assets/Sounds/Croak.wav");
        services.AddAsset<AudioStream>(SoundKeys.Lever, "res://Assets/Sounds/Lever.wav");
        services.AddAsset<AudioStream>(SoundKeys.Chime, "res://Assets/Sounds/Chime.wav");
        services.AddAsset<AudioStream>(SoundKeys.Gate, "res://Assets/Sounds/Gate.wav");
        services.AddAsset<AudioStream>(SoundKeys.Roused, "res://Assets/Sounds/Roused.wav");
        services.AddAsset<AudioStream>(SoundKeys.Unleash, "res://Assets/Sounds/Unleash.wav");
        services.AddAsset<AudioStream>(SoundKeys.Champion, "res://Assets/Sounds/Champion.wav");
        services.AddAsset<AudioStream>(MusicKeys.VillageMusic, "res://Assets/Music/Village.wav");
        services.AddAsset<AudioStream>(MusicKeys.IndoorsMusic, "res://Assets/Music/Indoors.wav");
        services.AddAsset<AudioStream>(MusicKeys.CaveMusic, "res://Assets/Music/Cave.wav");
        services.AddAsset<AudioStream>(MusicKeys.WildsMusic, "res://Assets/Music/Wilds.wav");
        services.AddAsset<AudioStream>(MusicKeys.BarrowMusic, "res://Assets/Music/Barrow.wav");
        services.AddAsset<AudioStream>(MusicKeys.BossMusic, "res://Assets/Music/Boss.wav");
        services.AddAsset<AudioStream>(MusicKeys.FrostMusic, "res://Assets/Music/Frost.wav");
        services.AddAsset<AudioStream>(MusicKeys.PitMusic, "res://Assets/Music/Pit.wav");
        services.AddAsset<AudioStream>(MusicKeys.FenMusic, "res://Assets/Music/Fen.wav");
        services.AddAsset<AudioStream>(MusicKeys.SpireMusic, "res://Assets/Music/Spire.wav");
        services.AddAsset<AudioStream>(MusicKeys.AshMusic, "res://Assets/Music/Ash.wav");
        services.AddAsset<AudioStream>(MusicKeys.WorkingsMusic, "res://Assets/Music/Workings.wav");
    }

#if DEBUG
    /// <inheritdoc />
    protected override bool IsTestLaunch() => TestEnvironment.From(OS.GetCmdlineArgs()).ShouldRunTests;

    /// <inheritdoc />
    protected override void OnTestLaunch()
    {
        if (!testsStarted)
        {
            testsStarted = true;
            _ = GoTest.RunTests(Assembly.GetExecutingAssembly(), this, TestEnvironment.From(OS.GetCmdlineArgs()));
        }
    }
#endif
}
