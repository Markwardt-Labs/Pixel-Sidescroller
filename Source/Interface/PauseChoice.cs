namespace Markwardt.PixelSidescroller;

/// <summary>A line of the pause menu.</summary>
internal enum PauseChoice
{
    /// <summary>Go back to the game.</summary>
    Resume,

    /// <summary>Change the character's look.</summary>
    Wardrobe,

    /// <summary>Open the satchel.</summary>
    Satchel,

    /// <summary>Read the quests.</summary>
    Journal,

    /// <summary>Spend talent points.</summary>
    Talents,

    /// <summary>See every key.</summary>
    Controls,

    /// <summary>Switch between fullscreen and a window.</summary>
    Display,

    /// <summary>Change how loud the sound effects are.</summary>
    Sound,

    /// <summary>Change how loud the music is.</summary>
    Music,

    /// <summary>Let other players into the game.</summary>
    Multiplayer,

    /// <summary>Save and go back to the main menu.</summary>
    MainMenu,

    /// <summary>Save and close the game.</summary>
    Quit,
}
