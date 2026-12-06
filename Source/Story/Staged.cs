namespace Markwardt.PixelSidescroller;

/// <summary>Scenery that is there only while the story stands a certain way: a banner, a cairn, a camp.</summary>
internal sealed partial class Staged : Node2D
{
    /// <summary>Gets or sets the story conditions, separated by semicolons, under which it is shown.</summary>
    [Export]
    public string Appears { get; set; } = string.Empty;

    /// <summary>Gets the conditions of <see cref="Appears" />.</summary>
    public IReadOnlyList<string> Conditions => Appears.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
