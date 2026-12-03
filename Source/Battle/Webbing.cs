namespace Markwardt.PixelSidescroller;

/// <summary>Strands of web wound over whatever is caught, drawn pixel by pixel to the size of it.</summary>
internal sealed partial class Webbing : Node2D
{
    private readonly Color strand = new(0.9f, 0.93f, 0.97f, 0.85f);

    // Each strand runs from one side to the other, as shares of the width and of the height above the feet.
    private readonly (float FromX, float FromY, float ToX, float ToY)[] strands =
    [
        (0, 0.7f, 1, 0.45f),
        (0, 0.25f, 1, 0.6f),
        (0.1f, 0, 0.85f, 0.4f),
        (0.15f, 0.45f, 0.7f, 0),
        (0, 0.45f, 0.6f, 0.8f),
    ];

    /// <summary>Gets or sets the width and height it covers, upward from where it stands.</summary>
    public Vector2I Size { get; set; } = new(16, 24);

    /// <inheritdoc />
    public override void _Draw()
    {
        foreach ((float fromX, float fromY, float toX, float toY) in strands)
        {
            Vector2 from = new(Mathf.Round((fromX - 0.5f) * Size.X), -Mathf.Round(fromY * Size.Y) - 1);
            Vector2 to = new(Mathf.Round((toX - 0.5f) * Size.X), -Mathf.Round(toY * Size.Y) - 1);
            int steps = (int)Math.Max(Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y)), 1);
            for (int i = 0; i <= steps; i++)
            {
                Vector2 at = from.Lerp(to, (float)i / steps);
                DrawRect(new Rect2(Mathf.Round(at.X), Mathf.Round(at.Y), 1, 1), strand);
            }
        }
    }
}
