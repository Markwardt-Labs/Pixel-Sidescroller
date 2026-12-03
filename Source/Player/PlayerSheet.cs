namespace Markwardt.PixelSidescroller;

/// <summary>Layout of <c>Assets/Characters/Adventurer.png</c>.</summary>
internal static class PlayerSheet
{
    /// <summary>Gets the number of frames in each row.</summary>
    public static int Columns { get; } = 6;

    /// <summary>Gets the row of the standing loop.</summary>
    public static int IdleRow { get; } = 0;

    /// <summary>Gets the row of the running loop.</summary>
    public static int RunRow { get; } = 1;

    /// <summary>Gets the row of crouch, take-off, rise, apex, fall and landing poses.</summary>
    public static int JumpRow { get; } = 2;

    /// <summary>Gets the row of the sword swing.</summary>
    public static int AttackRow { get; } = 3;
}
