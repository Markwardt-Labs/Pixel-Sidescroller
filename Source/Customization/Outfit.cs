namespace Markwardt.PixelSidescroller;

/// <summary>What the player wears on their body.</summary>
internal enum Outfit
{
    /// <summary>Tunic, belt, trousers and boots.</summary>
    Tunic,

    /// <summary>Plate armor under a tabard.</summary>
    Armor,

    /// <summary>A long robe with a sash.</summary>
    Robe,

    /// <summary>A dress with a laced bodice, cut for the feminine figure alone.</summary>
    Dress,
}

/// <summary>Who an outfit is for.</summary>
internal static class OutfitExtensions
{
    extension(Outfit outfit)
    {
        /// <summary>Gets whether a figure can wear it.</summary>
        /// <param name="body">The figure.</param>
        /// <returns>True when it can.</returns>
        public bool Fits(BodyType body) => outfit != Outfit.Dress || body == BodyType.Feminine;
    }
}
