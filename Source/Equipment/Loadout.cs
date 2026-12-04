namespace Markwardt.PixelSidescroller;

/// <summary>What is equipped, as saved.</summary>
internal sealed record Loadout
{
    /// <summary>Gets the weapon in hand.</summary>
    public Weapon Weapon { get; init; } = Weapon.Sword;

    /// <summary>Gets the outfit, whether or not the figure of the moment can wear it.</summary>
    public Outfit Outfit { get; init; } = Outfit.Tunic;

    /// <summary>Gets the hat.</summary>
    public Hat Hat { get; init; } = Hat.None;
}
