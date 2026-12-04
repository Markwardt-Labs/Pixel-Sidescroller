namespace Markwardt.PixelSidescroller;

/// <summary>
/// A bell hung where a blade, an arrow or a burst can reach it. Struck, it holds what it works for as long as it
/// sounds, and one with a <see cref="Toll"/> leaves a great foe near it reeling. Placed at the foot of its frame.
/// </summary>
internal sealed partial class Chime : Node2D
{
    private readonly float half = 10;
    private readonly float tall = 40;
    private readonly float hang = 16;
    private readonly double swingRate = 8;
    private double ringing;
    private double settling;
    private double age;

    /// <summary>Gets or sets what it works; empty for one that only tolls.</summary>
    [Export]
    public string Link { get; set; } = string.Empty;

    /// <summary>Gets or sets how long it sounds once struck, in seconds.</summary>
    [Export]
    public double Rings { get; set; } = 6;

    /// <summary>Gets or sets how near a great foe has to be to reel at the sound, 0 for a bell too small to.</summary>
    [Export]
    public float Toll { get; set; }

    /// <summary>Gets or sets how long after it has sounded it can be struck to any effect again.</summary>
    [Export]
    public double Settles { get; set; }

    /// <summary>Gets whether it is sounding.</summary>
    public bool Ringing => ringing > 0;

    /// <summary>Gets whether a blow would set it going.</summary>
    public bool Idle => ringing <= 0 && settling <= 0;

    /// <summary>Gets the seconds it has yet to sound.</summary>
    public double Remaining => Math.Max(ringing, 0);

    /// <summary>Gets the space a blow has to reach.</summary>
    public Rect2 Body => new(Position.X - half, Position.Y - tall, half * 2, tall - hang);

    /// <summary>Strikes it.</summary>
    /// <returns>Whether that set it going.</returns>
    public bool Ring()
    {
        if (!Idle)
        {
            return false;
        }

        ringing = Rings;
        Picture();
        return true;
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="delta">Seconds since the previous update.</param>
    public void Advance(double delta)
    {
        age += delta;
        if (ringing > 0)
        {
            ringing -= delta;
            if (ringing <= 0)
            {
                settling = Settles;
            }
        }
        else
        {
            settling = Math.Max(settling - delta, 0);
        }

        Picture();
    }

    /// <summary>Silences it, ready to be struck.</summary>
    public void Restore()
    {
        ringing = 0;
        settling = 0;
        age = 0;
        Picture();
    }

    /// <summary>Shows it as the simulating player reports it.</summary>
    /// <param name="remaining">The seconds it has yet to sound.</param>
    /// <param name="delta">Seconds since the previous report.</param>
    public void Reflect(double remaining, double delta)
    {
        if (!double.IsFinite(remaining))
        {
            return;
        }

        ringing = Math.Clamp(remaining, 0, Math.Max(Rings, 0));
        age += delta;
        Picture();
    }

    // At rest it hangs straight; sounding it swings to either side by turns.
    private void Picture()
    {
        if (GetNodeOrNull<Sprite2D>("Sprite") is Sprite2D sprite)
        {
            sprite.Frame = ringing > 0 ? 1 + ((int)(age * swingRate) % 2) : 0;
            sprite.Modulate = ringing <= 0 && settling > 0 ? new Color(0.62f, 0.62f, 0.68f) : Colors.White;
        }
    }
}
