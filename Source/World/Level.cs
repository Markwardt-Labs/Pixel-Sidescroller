namespace Markwardt.PixelSidescroller;

/// <summary>A level: its terrain and scenery, where the player starts and where they come back after falling.</summary>
internal sealed partial class Level : Node2D
{
    /// <summary>Gets or sets the level's size in pixels.</summary>
    [Export]
    public Vector2I Size { get; set; }

    /// <summary>Gets the height below which the player has fallen out of the level.</summary>
    public float KillHeight => Size.Y + 44;

    /// <summary>Gets where the player starts.</summary>
    public Vector2 SpawnPoint => GetNode<Marker2D>("Spawn").Position;

    /// <summary>Gets the furthest checkpoint the player has reached.</summary>
    /// <param name="x">The player's horizontal position.</param>
    /// <param name="current">The point the player currently comes back to.</param>
    /// <returns>The point the player should now come back to.</returns>
    public Vector2 Checkpoint(float x, Vector2 current)
        => GetNode("Checkpoints").GetChildren()
            .OfType<Marker2D>()
            .Select(marker => marker.Position)
            .Where(position => position.X <= x && position.X > current.X)
            .Aggregate(current, (best, position) => position.X > best.X ? position : best);
}
