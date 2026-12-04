namespace Markwardt.PixelSidescroller;

/// <summary>A wayside shrine, which blesses whoever prays at it once in each visit.</summary>
internal sealed partial class Shrine : Node2D
{
    private bool spent;

    /// <summary>Gets or sets what it grants.</summary>
    [Export]
    public Buff Blessing { get; set; }

    /// <summary>Gets or sets its picture: quiet, then lit.</summary>
    [Inject(TextureKeys.Shrine)]
    public IAsset<Texture2D>? Art { get; set; }

    /// <summary>Gets whether its blessing has been taken in this visit.</summary>
    public bool Spent => spent;

    /// <inheritdoc />
    public override async void _Ready()
    {
        if (Art is null)
        {
            return;
        }

        Texture2D art = await Art.Load();
        if (IsInstanceValid(this) && GetNodeOrNull("Sprite") is null)
        {
            AddChild(new Sprite2D { Name = "Sprite", Texture = art, Hframes = 2, Centered = false, Offset = new Vector2(-art.GetWidth() / 4, -art.GetHeight()) });
            Picture();
        }
    }

    /// <summary>Gets whether the player stands close enough to pray at it, with its blessing still to give.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether it can be prayed at.</returns>
    public bool Reaches(Vector2 feet) => !spent && Mathf.Abs(feet.X - Position.X) <= 20 && Mathf.Abs(feet.Y - Position.Y) <= 24;

    /// <summary>Takes its blessing.</summary>
    /// <returns>Whether it still had one to give.</returns>
    public bool Pray()
    {
        if (spent)
        {
            return false;
        }

        spent = true;
        Picture();
        return true;
    }

    /// <summary>Gives it its blessing back, for a new visit.</summary>
    public void Restore()
    {
        spent = false;
        Picture();
    }

    private void Picture()
    {
        if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D sprite)
        {
            sprite.Frame = spent ? 1 : 0;
        }
    }
}
