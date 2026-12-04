namespace Markwardt.PixelSidescroller;

/// <summary>What the player holds, which says how they fight.</summary>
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

    /// <summary>A bow.</summary>
    Bow,
}

/// <summary>What follows from the sort of weapon.</summary>
internal static class WeaponExtensions
{
    extension(Weapon weapon)
    {
        /// <summary>Gets the way of fighting it is used for. Melee weapons and bare hands are the warrior's.</summary>
        public PlayStyle Style
            => weapon switch
            {
                Weapon.Staff => PlayStyle.Mage,
                Weapon.Bow => PlayStyle.Ranger,
                Weapon.Dagger => PlayStyle.Rogue,
                _ => PlayStyle.Warrior,
            };

        /// <summary>Gets whether it is too large for the hip, and is slung on the back when put away.</summary>
        public bool StowsOnBack => weapon is Weapon.Axe or Weapon.Spear or Weapon.Hammer or Weapon.Staff or Weapon.Bow;
    }
}
