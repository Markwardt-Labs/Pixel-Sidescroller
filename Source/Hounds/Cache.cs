namespace Markwardt.PixelSidescroller;

/// <summary>Something buried, which only a hound can smell out, to be dug up once.</summary>
internal sealed partial class Cache : Node2D
{
    private bool found;
    private bool dug;

    /// <summary>Gets or sets the name saved games remember it by.</summary>
    [Export]
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets the coins buried.</summary>
    [Export]
    public int Coins { get; set; }

    /// <summary>Gets or sets the item buried; empty for none.</summary>
    [Export]
    public string Item { get; set; } = string.Empty;

    /// <summary>Gets or sets how many of the item are buried.</summary>
    [Export]
    public int Amount { get; set; }

    /// <summary>Gets or sets whether it has been smelled out, which marks the ground.</summary>
    public bool Found
    {
        get => found;
        set
        {
            found = value;
            Picture();
        }
    }

    /// <summary>Gets or sets whether it has been dug up, which leaves a hole.</summary>
    public bool Dug
    {
        get => dug;
        set
        {
            dug = value;
            Picture();
        }
    }

    /// <inheritdoc />
    public override void _Ready()
        => Picture();

    /// <summary>Gets whether the player stands close enough to dig for it.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether it is marked, undug and within reach.</returns>
    public bool Reaches(Vector2 feet) => Found && !Dug && Mathf.Abs(feet.X - Position.X) <= 22 && Mathf.Abs(feet.Y - Position.Y) <= 24;

    private void Picture()
    {
        if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D sprite)
        {
            sprite.Visible = found || dug;
            sprite.Frame = dug ? 1 : 0;
        }
    }
}
