namespace Markwardt.PixelSidescroller;

/// <summary>The playable scene: places the player in the level and brings them back after a fall.</summary>
internal sealed partial class Game : Node2D
{
    private Level level = null!;
    private Player player = null!;
    private Vector2 respawnPoint;

    /// <inheritdoc />
    public override void _Ready()
    {
        level = GetNode<Level>("Level");
        player = GetNode<Player>("Player");
        respawnPoint = level.SpawnPoint;
        player.LimitCamera(level.Size);
        player.Respawn(respawnPoint);
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        respawnPoint = level.Checkpoint(player.Position.X, respawnPoint);
        if (player.Position.Y > level.KillHeight)
        {
            player.Respawn(respawnPoint);
        }
    }
}
