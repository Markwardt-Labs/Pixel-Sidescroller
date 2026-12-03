namespace Markwardt.PixelSidescroller;

/// <summary>What drifts through the air of a level.</summary>
internal enum AmbienceKind
{
    /// <summary>Leaves falling on the wind.</summary>
    Leaves,

    /// <summary>Water dripping from a cave roof.</summary>
    Drips,

    /// <summary>Pale lights rising from the dead.</summary>
    Motes,

    /// <summary>A shower, as heavy as <see cref="Ambience.Strength"/> says.</summary>
    Rain,
}
