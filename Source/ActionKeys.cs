namespace Markwardt.PixelSidescroller;

/// <summary>Keys of the inputs registered by <see cref="GameServices"/>.</summary>
internal static class ActionKeys
{
    /// <summary>Horizontal movement.</summary>
    internal const string Move = nameof(Move);

    /// <summary>Jumping.</summary>
    internal const string Jump = nameof(Jump);

    /// <summary>Swinging the sword.</summary>
    internal const string Attack = nameof(Attack);

    /// <summary>Going through a door.</summary>
    internal const string Interact = nameof(Interact);

    /// <summary>Opening the wardrobe.</summary>
    internal const string Customize = nameof(Customize);

    /// <summary>Selecting the line above in a menu.</summary>
    internal const string MenuUp = nameof(MenuUp);

    /// <summary>Selecting the line below in a menu.</summary>
    internal const string MenuDown = nameof(MenuDown);

    /// <summary>Going to the previous choice in a menu.</summary>
    internal const string MenuLeft = nameof(MenuLeft);

    /// <summary>Going to the next choice in a menu.</summary>
    internal const string MenuRight = nameof(MenuRight);

    /// <summary>Acting on the selected line of a menu.</summary>
    internal const string MenuAccept = nameof(MenuAccept);

    /// <summary>Closing a menu.</summary>
    internal const string MenuClose = nameof(MenuClose);

    /// <summary>The style's second action.</summary>
    internal const string Secondary = nameof(Secondary);

    /// <summary>The style's special action.</summary>
    internal const string Special = nameof(Special);

    /// <summary>The style's extra action.</summary>
    internal const string Extra = nameof(Extra);

    /// <summary>Running faster.</summary>
    internal const string Sprint = nameof(Sprint);

    /// <summary>Keeping low, and aiming down.</summary>
    internal const string Crouch = nameof(Crouch);

    /// <summary>Aiming up.</summary>
    internal const string AimUp = nameof(AimUp);

    /// <summary>Fighting as a warrior.</summary>
    internal const string StyleWarrior = nameof(StyleWarrior);

    /// <summary>Fighting as a mage.</summary>
    internal const string StyleMage = nameof(StyleMage);

    /// <summary>Fighting as a ranger.</summary>
    internal const string StyleRanger = nameof(StyleRanger);

    /// <summary>Fighting as a rogue.</summary>
    internal const string StyleRogue = nameof(StyleRogue);

    /// <summary>Changing to the next style.</summary>
    internal const string StyleNext = nameof(StyleNext);

    /// <summary>Calling and getting on the mount, or getting off.</summary>
    internal const string Ride = nameof(Ride);

    /// <summary>The mount's own attack.</summary>
    internal const string MountAttack = nameof(MountAttack);

    /// <summary>Darting out of the way, on foot.</summary>
    internal const string Dodge = nameof(Dodge);

    /// <summary>Putting the weapon away, or taking it out.</summary>
    internal const string Sheathe = nameof(Sheathe);

    /// <summary>Using the style's art.</summary>
    internal const string Art = nameof(Art);

    /// <summary>Using the item at hand.</summary>
    internal const string UseItem = nameof(UseItem);

    /// <summary>Putting the next item at hand.</summary>
    internal const string NextItem = nameof(NextItem);

    /// <summary>Opening the inventory.</summary>
    internal const string Satchel = nameof(Satchel);

    /// <summary>Opening the traits.</summary>
    internal const string Traits = nameof(Traits);

    /// <summary>Opening the tabbed screens, and closing them.</summary>
    internal const string Screens = nameof(Screens);

    /// <summary>Opening the journal.</summary>
    internal const string Journal = nameof(Journal);

    /// <summary>Opening the map.</summary>
    internal const string Map = nameof(Map);

    /// <summary>Switching between fullscreen and a window.</summary>
    internal const string Fullscreen = nameof(Fullscreen);

    /// <summary>Pausing the game.</summary>
    internal const string Pause = nameof(Pause);
}
