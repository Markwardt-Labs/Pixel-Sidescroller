namespace Markwardt.PixelSidescroller;

/// <summary>A chest of treasure, to be opened once.</summary>
internal sealed partial class TreasureChest : Node2D
{
    private bool opened;

    /// <summary>Gets or sets the name saved games remember it by.</summary>
    [Export]
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets the coins inside.</summary>
    [Export]
    public int Coins { get; set; }

    /// <summary>Gets or sets the item inside; empty for none.</summary>
    [Export]
    public string Item { get; set; } = string.Empty;

    /// <summary>Gets or sets how many of the item are inside.</summary>
    [Export]
    public int Amount { get; set; }

    /// <summary>Gets or sets whether it stands open and empty.</summary>
    public bool Opened
    {
        get => opened;
        set
        {
            opened = value;
            Picture();
        }
    }

    /// <inheritdoc />
    public override void _Ready()
        => Picture();

    /// <summary>Gets whether the player stands close enough to open it.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether it is shut and within reach.</returns>
    public bool Reaches(Vector2 feet) => !Opened && Mathf.Abs(feet.X - Position.X) <= 22 && Mathf.Abs(feet.Y - Position.Y) <= 24;

    private void Picture()
    {
        if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D sprite)
        {
            sprite.Frame = opened ? 1 : 0;
        }
    }
}
