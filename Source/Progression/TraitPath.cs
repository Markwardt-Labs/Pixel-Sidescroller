namespace Markwardt.PixelSidescroller;

/// <summary>A way of playing with a tree of traits of its own. The first four match <see cref="PlayStyle"/> in order.</summary>
internal enum TraitPath
{
    /// <summary>Blade, hammer and shield; counts while fighting as a warrior.</summary>
    Warrior,

    /// <summary>Spells; counts while fighting as a mage.</summary>
    Mage,

    /// <summary>The bow; counts while fighting as a ranger.</summary>
    Ranger,

    /// <summary>Stealth; counts while fighting as a rogue.</summary>
    Rogue,

    /// <summary>The mount.</summary>
    Rider,

    /// <summary>The body, the purse and the satchel, whatever the way of fighting.</summary>
    Wayfarer,
}
