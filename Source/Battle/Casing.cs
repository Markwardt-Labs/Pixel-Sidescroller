namespace Markwardt.PixelSidescroller;

/// <summary>Ice grown about whoever is frozen: clusters at either side of the feet and one on a shoulder.</summary>
internal sealed partial class Casing : Node2D
{
    private readonly Vector2 cluster = new(18, 16);

    /// <summary>Gets or sets the cluster for the feet and the one for the shoulder, side by side.</summary>
    public Texture2D? Art { get; set; }

    /// <summary>Gets or sets the width and height it covers, upward from where it stands.</summary>
    public Vector2I Size { get; set; } = new(16, 24);

    /// <inheritdoc />
    public override void _Draw()
    {
        if (Art is null)
        {
            return;
        }

        Rect2 feet = new(Vector2.Zero, cluster);
        Rect2 shoulder = new(new Vector2(cluster.X, 0), cluster);
        float half = Mathf.Round(Size.X / 2f);
        DrawTextureRectRegion(Art, new Rect2(new Vector2(-half - 6, -cluster.Y), cluster), feet);

        // A width below nothing turns the picture about.
        DrawTextureRectRegion(Art, new Rect2(new Vector2(half - 12, -cluster.Y), new Vector2(-cluster.X, cluster.Y)), feet);
        DrawTextureRectRegion(Art, new Rect2(new Vector2(-half - 3, -Mathf.Round(Size.Y * 0.72f) - 8), cluster), shoulder);
    }
}
