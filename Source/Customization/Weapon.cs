namespace Markwardt.PixelSidescroller;

/// <summary>What the player carries.</summary>
internal enum Weapon
{
    /// <summary>Empty handed.</summary>
    None,

    /// <summary>A longsword.</summary>
    Sword,

    /// <summary>A battle axe.</summary>
    Axe,

    /// <summary>A spear.</summary>
    Spear,

    /// <summary>A war hammer.</summary>
    Hammer,

    /// <summary>A staff topped with a crystal.</summary>
    Staff,

    /// <summary>A dagger.</summary>
    Dagger,

    /// <summary>A bow, carried by the ranger and not a choice of melee weapon.</summary>
    Bow,
}

/// <summary>What follows from the sort of weapon.</summary>
internal static class WeaponExtensions
{
    extension(Weapon weapon)
    {
        /// <summary>Gets whether it is too large for the hip, and is slung on the back when put away.</summary>
        public bool StowsOnBack => weapon is Weapon.Axe or Weapon.Spear or Weapon.Hammer or Weapon.Staff or Weapon.Bow;
    }
}
