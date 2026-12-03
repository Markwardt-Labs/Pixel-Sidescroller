namespace Markwardt.PixelSidescroller;

/// <summary>A fat mushroom that throws whoever comes down on it back up, higher than they could jump.</summary>
internal sealed partial class Springcap : Node2D
{
    private readonly float height = 18;
    private readonly float reach = 17;
    private readonly float thrown = -300;
    private readonly double squashTime = 0.1;
    private readonly double stretchTime = 0.14;
    private double springing;

    /// <summary>Gets the height of the top of its cap.</summary>
    public float Surface => Position.Y - height;

    /// <summary>Gets the frame it shows: at rest, pressed flat or thrown tall.</summary>
    public int Frame => springing <= 0 ? 0 : springing > stretchTime ? 1 : 2;

    /// <summary>Gets whether feet came down onto the cap in a step.</summary>
    /// <param name="x">Where the feet are across.</param>
    /// <param name="before">How low they were before it.</param>
    /// <param name="after">How low they are now.</param>
    /// <returns>Whether they crossed the cap from above.</returns>
    public bool Catches(float x, float before, float after)
        => Math.Abs(x - Position.X) <= reach && after > before && before <= Surface + 1 && after >= Surface;

    /// <summary>Gets whether someone has just been thrown up by it.</summary>
    /// <param name="feet">Where they are.</param>
    /// <param name="velocity">How they are moving.</param>
    /// <returns>Whether they are rising fast from just above it.</returns>
    public bool Throws(Vector2 feet, Vector2 velocity)
        => Math.Abs(feet.X - Position.X) <= reach && velocity.Y < thrown && feet.Y <= Surface + 8 && feet.Y >= Surface - 40;

    /// <summary>Gives under a weight and springs back.</summary>
    public void Squash()
    {
        if (springing > 0)
        {
            return;
        }

        springing = squashTime + stretchTime;
        Picture();
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    public void Advance(double delta)
    {
        if (springing <= 0)
        {
            return;
        }

        springing -= delta;
        Picture();
    }

    private void Picture()
    {
        if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D sprite)
        {
            sprite.Frame = Frame;
        }
    }
}
