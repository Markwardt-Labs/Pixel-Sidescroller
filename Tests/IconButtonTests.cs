namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the buttons that show a mark instead of words.</summary>
internal sealed class IconButtonTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Every mark is centred both ways, whatever the button's size.</summary>
    [Test]
    public void CentresEveryMark()
    {
        foreach (ButtonIcon mark in Enum.GetValues<ButtonIcon>())
        {
            foreach (Vector2 size in new[] { new Vector2(16, 16), new Vector2(18, 18), new Vector2(23, 15) })
            {
                IconButton button = new() { Mark = mark, Size = size };
                Vector2[] points = [.. button.Strokes.SelectMany(line => line)];
                Vector2 low = points.Aggregate((a, b) => a.Min(b));
                Vector2 high = points.Aggregate((a, b) => a.Max(b));

                // A chevron's line is set back a fraction of a unit to make up for how far its point is stroked.
                Vector2 off = (((low + high) / 2) - (size / 2)).Abs();
                off.X.ShouldBeLessThan(mark == ButtonIcon.Close ? 0.001f : 0.2f, $"{mark} {size}");
                off.Y.ShouldBeLessThan(0.001f, $"{mark} {size}");
                (low.X > 0 && low.Y > 0 && high.X < size.X && high.Y < size.Y).ShouldBeTrue($"{mark} {size}");
                button.Free();
            }
        }
    }

    /// <summary>The two chevrons point opposite ways.</summary>
    [Test]
    public void PointsTheChevronsApart()
    {
        IconButton previous = new() { Mark = ButtonIcon.Previous, Size = new Vector2(18, 18) };
        IconButton next = new() { Mark = ButtonIcon.Next, Size = new Vector2(18, 18) };

        previous.Strokes[0][1].X.ShouldBeLessThan(9);
        next.Strokes[0][1].X.ShouldBeGreaterThan(9);
        previous.Free();
        next.Free();
    }
}
