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

    /// <summary>Registers the player's tuning values and save file, and this project's scenes, textures, data and inputs.</summary>
    /// <param name="services">The service collection to register into.</param>
    protected override void Configure(IServiceCollection services)
    {
        services.AddSingleton(new PlayerSettings());
        services.AddSingleton(new AppearanceFile { Path = Godot.ProjectSettings.GlobalizePath("user://appearance.json") });
        services.AddSingleton(new SatchelFile { Path = Godot.ProjectSettings.GlobalizePath("user://satchel.json") });
        services.AddScene(SceneKeys.Game, "res://Scenes/Game.tscn");
        services.AddAsset<Json>(DataKeys.Dialogue, "res://Assets/Dialogue/Dialogue.json");
        services.AddScene(SceneKeys.Cottage, "res://Scenes/Cottage.tscn");
        services.AddScene(SceneKeys.Tavern, "res://Scenes/Tavern.tscn");
        services.AddScene(SceneKeys.Cave, "res://Scenes/Cave.tscn");
        services.AddScene(SceneKeys.Wilds, "res://Scenes/Wilds.tscn");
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
        services.AddInput(ActionKeys.StyleWarrior, "style_warrior");
        services.AddInput(ActionKeys.StyleMage, "style_mage");
        services.AddInput(ActionKeys.StyleRanger, "style_ranger");
        services.AddInput(ActionKeys.StyleRogue, "style_rogue");
        services.AddInput(ActionKeys.StyleNext, "style_next");
        services.AddAsset<Texture2D>(TextureKeys.SeatTunic, "res://Assets/Hero/SeatTunic.png");
        services.AddAsset<Texture2D>(TextureKeys.SeatArmor, "res://Assets/Hero/SeatArmor.png");
        services.AddAsset<Texture2D>(TextureKeys.SeatRobe, "res://Assets/Hero/SeatRobe.png");
        services.AddAsset<Texture2D>(TextureKeys.SeatDress, "res://Assets/Hero/SeatDress.png");
        services.AddAsset<Texture2D>(MountKeys.Horse, "res://Assets/Mounts/Horse.png");
        services.AddAsset<Texture2D>(MountKeys.Wolf, "res://Assets/Mounts/Wolf.png");
        services.AddAsset<Texture2D>(MountKeys.Boar, "res://Assets/Mounts/Boar.png");
        services.AddInput(ActionKeys.Ride, "ride");
        services.AddInput(ActionKeys.MountAttack, "mount_attack");
        services.AddInput(ActionKeys.UseItem, "use_item");
        services.AddInput(ActionKeys.NextItem, "next_item");
        services.AddInput(ActionKeys.Satchel, "satchel");
        services.AddInput(ActionKeys.Fullscreen, "toggle_fullscreen");
        services.AddInput(ActionKeys.Pause, "pause");
        services.AddAsset<Texture2D>(ItemKeys.Icons, "res://Assets/Items/Icons.png");
        services.AddAsset<Json>(DataKeys.Recipes, "res://Assets/Crafting/Recipes.json");
        services.AddAsset<Texture2D>(EffectKeys.Arrow, "res://Assets/Effects/Arrow.png");
        services.AddAsset<Texture2D>(EffectKeys.EnemyArrow, "res://Assets/Effects/EnemyArrow.png");
        services.AddAsset<Texture2D>(EffectKeys.Firebolt, "res://Assets/Effects/Firebolt.png");
        services.AddAsset<Texture2D>(EffectKeys.Stone, "res://Assets/Effects/Stone.png");
        services.AddAsset<Texture2D>(TextureKeys.WeaponBow, "res://Assets/Hero/WeaponBow.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyTunic, "res://Assets/Hero/BodyTunic.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyArmor, "res://Assets/Hero/BodyArmor.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyRobe, "res://Assets/Hero/BodyRobe.png");
        services.AddAsset<Texture2D>(TextureKeys.BodyDress, "res://Assets/Hero/BodyDress.png");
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
