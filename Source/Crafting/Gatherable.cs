namespace Markwardt.PixelSidescroller;

/// <summary>Something in a level that can be gathered, and grows back in time.</summary>
internal sealed partial class Gatherable : Node2D
{
    private readonly double regrowTime = 120;
    private double growing;

    /// <summary>Gets or sets the item it yields.</summary>
    [Export]
    public string Item { get; set; } = string.Empty;

    /// <summary>Gets or sets how many it yields.</summary>
    [Export]
    public int Amount { get; set; } = 1;

    /// <summary>Gets whether there is anything to gather now.</summary>
    public bool Ripe => growing <= 0;

    /// <summary>Gets whether the player stands close enough to gather it.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>Whether it is ripe and within reach.</returns>
    public bool Reaches(Vector2 feet) => Ripe && Mathf.Abs(feet.X - Position.X) <= 22 && Mathf.Abs(feet.Y - Position.Y) <= 24;

    /// <summary>Gathers it.</summary>
    /// <returns>How many were gathered, 0 when it was not ripe.</returns>
    public int Pick()
    {
        if (!Ripe)
        {
            return 0;
        }

        growing = regrowTime;
        Modulate = new Color(0.35f, 0.35f, 0.4f, 0.55f);
        return Amount;
    }

    /// <summary>Gets the seconds until it is ripe again.</summary>
    public double Remaining => Math.Max(growing, 0);

    /// <summary>Marks it picked by someone else.</summary>
    /// <param name="seconds">How long until it is ripe again.</param>
    public void Wither(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0)
        {
            return;
        }

        growing = Math.Min(seconds, regrowTime);
        Modulate = new Color(0.35f, 0.35f, 0.4f, 0.55f);
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    public void Grow(double delta)
    {
        if (Ripe)
        {
            return;
        }

        growing -= delta;
        if (Ripe)
        {
            Modulate = Colors.White;
        }
    }
}
