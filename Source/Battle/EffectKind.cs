namespace Markwardt.PixelSidescroller;

/// <summary>The short-lived pictures of a fight.</summary>
internal enum EffectKind
{
    /// <summary>A word that floats up.</summary>
    Text,

    /// <summary>Sparks where a blow lands.</summary>
    Spark,

    /// <summary>A burst of fire.</summary>
    Burst,

    /// <summary>A ring of frost.</summary>
    Frost,

    /// <summary>A bolt of lightning from above.</summary>
    Lightning,

    /// <summary>Rising motes of healing.</summary>
    Heal,

    /// <summary>A cloud of smoke.</summary>
    Smoke,

    /// <summary>The ground a volley is about to fall on.</summary>
    Target,

    /// <summary>A flash across the screen.</summary>
    Flash,

    /// <summary>Dust kicked up by feet.</summary>
    Dust,

    /// <summary>The puff and scraps a fallen enemy leaves.</summary>
    Poof,

    /// <summary>The pieces of something that broke.</summary>
    Shards,

    /// <summary>The fireball and smoke of exploding powder.</summary>
    Blast,

    /// <summary>The ring a blade leaves as its wielder spins.</summary>
    Whirl,

    /// <summary>The warning of something about to burst, closing in on where it will.</summary>
    Swell,
}
