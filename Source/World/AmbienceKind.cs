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

    /// <summary>Lights winking low over the ground after dark, as many as <see cref="Ambience.Strength"/> says.</summary>
    Fireflies,

    /// <summary>Falling snow, as thick as <see cref="Ambience.Strength"/> says.</summary>
    Snow,

    /// <summary>Ash sifting down with cinders rising through it, as thick as <see cref="Ambience.Strength"/> says.</summary>
    Ash,
}
