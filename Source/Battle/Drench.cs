namespace Markwardt.PixelSidescroller;

/// <summary>Water running off whoever is wet: drops that gather here and there on them and fall.</summary>
internal sealed partial class Drench : Node2D
{
    private readonly Color water = new(0.62f, 0.85f, 1);
    private readonly Color tail = new(0.35f, 0.58f, 0.9f, 0.8f);
    private readonly float drop = 12;
    private readonly double fallsPerSecond = 1.4;

    // Where each drop gathers, as shares of the width and of the height above the feet, and how far ahead it is.
    private readonly (float X, float Y, double Ahead)[] places = [(-0.38f, 0.5f, 0), (0.34f, 0.72f, 0.4), (-0.1f, 0.9f, 0.7), (0.18f, 0.42f, 0.2), (0.44f, 0.3f, 0.55)];
    private double age;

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
        foreach ((float x, float y, double ahead) in places)
        {
            double along = ((age * fallsPerSecond) + ahead) % 1;

            // It gathers speed as it goes, and never falls past the ground.
            Vector2 at = new(Mathf.Round(x * Size.X), Mathf.Min(Mathf.Round((-y * Size.Y) + (float)(along * along * drop)), -2));
            DrawRect(new Rect2(at - new Vector2(0, 1), Vector2.One), tail);
            DrawRect(new Rect2(at, new Vector2(1, 2)), water);
        }
    }
}
