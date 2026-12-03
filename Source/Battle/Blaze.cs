namespace Markwardt.PixelSidescroller;

/// <summary>Flames clinging to whoever is alight, spread over the size of it and each at its own point of flicker.</summary>
internal sealed partial class Blaze : Node2D
{
    private readonly Vector2 flame = new(12, 18);
    private readonly int frames = 6;
    private readonly double framesPerSecond = 11;

    // Where each flame stands, as shares of the width and of the height above the feet, and how far ahead it flickers.
    private readonly (float X, float Y, int Ahead)[] places = [(-0.34f, 0.06f, 0), (0.3f, 0.3f, 2), (-0.12f, 0.58f, 4), (0.2f, 0, 3)];
    private double age;

    /// <summary>Gets or sets the frames of one flame, side by side.</summary>
    public Texture2D? Art { get; set; }

    /// <summary>Gets or sets the width and height it covers, upward from where it stands.</summary>
    public Vector2I Size { get; set; } = new(16, 24);

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (Visible)
        {
            age += delta;
            QueueRedraw();
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (Art is null)
        {
            return;
        }

        foreach ((float x, float y, int ahead) in places)
        {
            int frame = ((int)(age * framesPerSecond) + ahead) % frames;
            Vector2 foot = new(Mathf.Round(x * Size.X), -Mathf.Round(y * Size.Y));
            DrawTextureRectRegion(Art, new Rect2(foot - new Vector2(flame.X / 2, flame.Y), flame), new Rect2(new Vector2(frame * flame.X, 0), flame));
        }
    }
}
