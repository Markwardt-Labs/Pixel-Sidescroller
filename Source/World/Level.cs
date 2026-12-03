namespace Markwardt.PixelSidescroller;

/// <summary>A location: its terrain and scenery, its doors and characters, and where the player comes back after falling.</summary>
internal sealed partial class Level : Node2D
{
    /// <summary>Gets or sets the level's size in pixels.</summary>
    [Export]
    public Vector2I Size { get; set; }

    /// <summary>Gets or sets whether the sky and landscape show behind the level.</summary>
    [Export]
    public bool Outdoors { get; set; }

    /// <summary>Gets the height below which the player has fallen out of the level.</summary>
    public float KillHeight => Size.Y + 44;

    /// <summary>Gets where the player starts the game; only the starting level has one.</summary>
    public Vector2 SpawnPoint => GetNode<Marker2D>("Spawn").Position;

    /// <summary>Gets the door of a name.</summary>
    /// <param name="name">The door's node name.</param>
    /// <returns>The door.</returns>
    public Door Door(string name) => GetNode<Door>($"Doors/{name}");

    /// <summary>Gets the door the player is standing in.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The door, or null away from every door.</returns>
    public Door? DoorAt(Vector2 feet) => GetNode("Doors").GetChildren().OfType<Door>().FirstOrDefault(door => door.Reaches(feet));

    /// <summary>Gets the character the player is close enough to talk to.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The nearest such character, or null when there is none.</returns>
    public Npc? NpcAt(Vector2 feet)
        => GetNodeOrNull("Npcs")?.GetChildren()
            .OfType<Npc>()
            .Where(npc => npc.Reaches(feet))
            .MinBy(npc => Mathf.Abs(npc.Position.X - feet.X));

    /// <summary>Gets the point to come back to after moving past checkpoints, in either direction.</summary>
    /// <param name="from">The player's previous horizontal position.</param>
    /// <param name="to">The player's horizontal position now.</param>
    /// <param name="current">The point the player currently comes back to.</param>
    /// <returns>The passed checkpoint nearest the player, or the current point when none was passed.</returns>
    public Vector2 Checkpoint(float from, float to, Vector2 current)
        => GetNodeOrNull("Checkpoints")?.GetChildren()
            .OfType<Marker2D>()
            .Select(marker => marker.Position)
            .Where(position => position.X >= Mathf.Min(from, to) && position.X <= Mathf.Max(from, to))
            .OrderBy(position => Mathf.Abs(position.X - to))
            .Select(position => (Vector2?)position)
            .FirstOrDefault() ?? current;
}
