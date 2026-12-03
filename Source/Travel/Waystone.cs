namespace Markwardt.PixelSidescroller;

/// <summary>A carved standing stone that, once attuned, can be travelled to from any other.</summary>
internal sealed partial class Waystone : Marker2D
{
    private readonly double framesPerSecond = 5;
    private double clock;

    /// <summary>Gets or sets what it is remembered by.</summary>
    [Export]
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets what the place is called.</summary>
    [Export]
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets whether it has been attuned, which makes its carving glow.</summary>
    public bool Lit { get; set; }

    /// <summary>Gets whether the player stands close enough to touch it.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether it is within reach.</returns>
    public bool Reaches(Vector2 feet) => Mathf.Abs(feet.X - Position.X) <= 18 && Mathf.Abs(feet.Y - Position.Y) <= 24;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        clock += delta;
        Sprite2D sprite = GetNode<Sprite2D>("Sprite");

        // The first frame is dark; the others differ only in how brightly the carving burns.
        sprite.Frame = Lit ? 1 + ((int)(clock * framesPerSecond) % (sprite.Hframes - 1)) : 0;
        if (GetNodeOrNull<Glow>("Glow") is Glow glow)
        {
            glow.Visible = Lit;
        }
    }
}
