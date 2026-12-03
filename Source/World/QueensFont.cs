namespace Markwardt.PixelSidescroller;

/// <summary>A stone bowl under a carved crown. Filled with enough gel, it calls up the Slime Queen.</summary>
internal sealed partial class QueensFont : Node2D
{
    private bool brimming;

    /// <summary>Gets or sets the item it is to be filled with.</summary>
    [Export]
    public string Item { get; set; } = "gel";

    /// <summary>Gets or sets how many of the item it takes.</summary>
    [Export]
    public int Amount { get; set; } = 3;

    /// <summary>Gets or sets whether it stands full, as it does while what it called up is about.</summary>
    public bool Brimming
    {
        get => brimming;
        set
        {
            brimming = value;
            if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D sprite)
            {
                sprite.Frame = value ? 1 : 0;
            }
        }
    }

    /// <summary>Gets whether the player stands close enough to fill it.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether it is within reach.</returns>
    public bool Reaches(Vector2 feet) => Mathf.Abs(feet.X - Position.X) <= 18 && Mathf.Abs(feet.Y - Position.Y) <= 24;
}
