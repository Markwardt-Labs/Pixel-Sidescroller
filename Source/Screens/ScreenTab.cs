namespace Markwardt.PixelSidescroller;

/// <summary>A tab of the screens about the player, in the order they stand.</summary>
internal enum ScreenTab
{
    /// <summary>Who the player is: level, vitals, what they do in a fight and what they wear.</summary>
    Character,

    /// <summary>How the player looks, and the choices that change it.</summary>
    Wardrobe,

    /// <summary>What is carried.</summary>
    Inventory,

    /// <summary>The weapons, outfits and hats owned, to be equipped.</summary>
    Gear,

    /// <summary>The trait trees and the points to spend on them.</summary>
    Traits,

    /// <summary>The quests.</summary>
    Journal,

    /// <summary>What can be brewed and forged.</summary>
    Recipes,

    /// <summary>The places and how they join.</summary>
    Map,

    /// <summary>What has been felled, and what is known of it.</summary>
    Bestiary,
}
