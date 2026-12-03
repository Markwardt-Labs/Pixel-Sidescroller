namespace Markwardt.PixelSidescroller;

/// <summary>Which waystones the player has attuned.</summary>
internal interface IWaystones
{
    /// <summary>Gets whether a stone has been attuned.</summary>
    /// <param name="id">The stone.</param>
    /// <returns>Whether it has.</returns>
    bool Attuned(string id);

    /// <summary>Attunes a stone, so that it can be travelled to.</summary>
    /// <param name="id">The stone.</param>
    void Attune(string id);
}

/// <inheritdoc cref="IWaystones" />
internal sealed class Waystones(ISatchel satchel) : IWaystones
{
    /// <inheritdoc />
    public bool Attuned(string id) => satchel.Level(Key(id)) > 0;

    /// <inheritdoc />
    public void Attune(string id)
    {
        if (!Attuned(id))
        {
            satchel.Raise(Key(id));
        }
    }

    private string Key(string id) => $"way:{id}";
}
