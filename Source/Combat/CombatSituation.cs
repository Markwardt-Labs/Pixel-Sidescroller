namespace Markwardt.PixelSidescroller;

/// <summary>What the move set needs to know about the player each step.</summary>
/// <param name="Style">The way of fighting in use.</param>
/// <param name="Weapon">The weapon in hand.</param>
/// <param name="OnFloor">Whether the player is standing on something.</param>
/// <param name="Moving">Whether the player is moving across the ground.</param>
/// <param name="CanExecute">Whether an enemy is open to execution.</param>
/// <param name="Mounted">Whether the player is in the saddle.</param>
/// <param name="Quick">How the item at hand is used, if there is one.</param>
/// <param name="Traits">The traits that count just now.</param>
/// <param name="SpellCost">What the mana a spell costs is multiplied by.</param>
/// <param name="Shield">The shield carried beside the weapon.</param>
internal readonly record struct CombatSituation(PlayStyle Style, Weapon Weapon, bool OnFloor, bool Moving = false, bool CanExecute = false, bool Mounted = false, QuickKind Quick = QuickKind.None, TraitSet Traits = default, float SpellCost = 1, Shield Shield = Shield.None);
