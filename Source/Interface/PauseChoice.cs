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

    /// <summary>See every key.</summary>
    Controls,

    /// <summary>Switch between fullscreen and a window.</summary>
    Display,

    /// <summary>Close the game.</summary>
    Quit,
}
