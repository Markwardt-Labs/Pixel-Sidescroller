namespace Markwardt.PixelSidescroller;

/// <summary>A mount waiting in the paddock to be chosen.</summary>
internal sealed partial class Steed : Node2D
{
    private double clock;

    /// <summary>Gets or sets which animal this is.</summary>
    [Export]
    public MountKind Kind { get; set; }

    /// <summary>Gets the animal's name and what sets it apart.</summary>
    public string Description
        => Kind switch
        {
            MountKind.Horse => "horse (fastest, rears to kick)",
            MountKind.Wolf => "dire wolf (leaps high, pounces)",
            _ => "war boar (tough, gores)",
        };

    /// <summary>Gets whether the player stands close enough to take it.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether it is within reach.</returns>
    public bool Reaches(Vector2 feet) => Visible && Mathf.Abs(feet.X - Position.X) <= 32 && Mathf.Abs(feet.Y - Position.Y) <= 24;

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        clock += delta;
        GetNode<Sprite2D>("Sprite").Frame = (int)(clock * 4) % MountSheet.Columns;
    }
}
