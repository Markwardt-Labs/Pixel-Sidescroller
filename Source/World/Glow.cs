namespace Markwardt.PixelSidescroller;

/// <summary>
/// A pool of light that shows after dark, centred where it is placed. It falls off in flat steps, so that its edges
/// are as crisp as the art under it, and it lights the world but not the far background.
/// </summary>
internal sealed partial class Glow : PointLight2D
{
    private readonly Color warm = new(0.68f, 0.58f, 0.32f);
    private readonly Color cold = new(0.36f, 0.62f, 0.4f);

    // The background lies below this depth.
    private readonly int nearest = -5;

    /// <summary>Gets or sets how far its light reaches, in pixels.</summary>
    [Export]
    public float Radius { get; set; } = 60;

    /// <summary>Gets or sets whether it is the pale light of something unnatural rather than of a flame.</summary>
    [Export]
    public bool Cold { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        Texture = Rings(Mathf.Max((int)Radius, 1));
        Color = Cold ? cold : warm;
        RangeZMin = nearest;
        Enabled = false;
    }

    /// <summary>Lights it as far as night has come on.</summary>
    /// <param name="night">From 0, out, to 1, at its brightest.</param>
    public void Shine(float night)
    {
        Energy = night;
        Enabled = night > 0;
    }

    private ImageTexture Rings(int radius)
    {
        int size = radius * 2;
        byte[] pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float reach = new Vector2(x + 0.5f - radius, y + 0.5f - radius).Length() / radius;
                byte level = reach < 0.6f ? (byte)255 : reach < 0.82f ? (byte)150 : reach < 1 ? (byte)70 : (byte)0;
                int at = ((y * size) + x) * 4;
                pixels[at] = pixels[at + 1] = pixels[at + 2] = 255;
                pixels[at + 3] = level;
            }
        }

        return ImageTexture.CreateFromImage(Image.CreateFromData(size, size, false, Image.Format.Rgba8, pixels));
    }
}
