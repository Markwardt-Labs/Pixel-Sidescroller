namespace Markwardt.PixelSidescroller;

/// <summary>The feathers spread over a gliding player, drawn as whole pixels over their head.</summary>
internal sealed partial class Plume : Node2D
{
    private readonly int head = 50;

    // A pair of wings, each a few barbs shorter than the last, beating by a pixel.
    /// <inheritdoc />
    public override void _Draw()
    {
        int beat = (int)(Time.GetTicksMsec() / 140 % 2);
        Color line = new(0.1f, 0.08f, 0.14f);
        Color quill = new(0.96f, 0.95f, 0.9f);
        Color shade = new(0.72f, 0.78f, 0.9f);
        foreach (int side in new[] { -1, 1 })
        {
            for (int i = 0; i < 5; i++)
            {
                int x = (side * (4 + (i * 4))) - 2;
                int y = -head - (i * (1 + beat)) + 2;
                int length = 9 - i;
                DrawRect(new Rect2(x - 1, y - 1, 6, length + 2), line);
                DrawRect(new Rect2(x, y, 4, length), quill);
                DrawRect(new Rect2(x, y + length - 3, 4, 3), shade);
            }
        }
    }
}
