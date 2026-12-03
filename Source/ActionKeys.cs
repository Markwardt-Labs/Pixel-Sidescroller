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

    /// <summary>Opening the customization screen.</summary>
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
}
