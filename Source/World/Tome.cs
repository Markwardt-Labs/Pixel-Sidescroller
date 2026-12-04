namespace Markwardt.PixelSidescroller;

/// <summary>A book left in the world, which discovers a trait for whoever reads it. Each reads their own.</summary>
internal sealed partial class Tome : Node2D
{
    /// <summary>Gets or sets the trait it holds.</summary>
    [Export]
    public Trait Trait { get; set; }

    /// <summary>Gets whether the player stands close enough to read it.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether it is there to be read and within reach.</returns>
    public bool Reaches(Vector2 feet) => Visible && Mathf.Abs(feet.X - Position.X) <= 18 && Mathf.Abs(feet.Y - Position.Y) <= 24;
}
