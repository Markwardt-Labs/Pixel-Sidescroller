namespace Markwardt.PixelSidescroller;

/// <summary>Reads the game's dialogue.</summary>
internal interface IDialogueLibrary
{
    /// <summary>Loads the dialogue.</summary>
    /// <param name="cancellation">Cancels the load.</param>
    /// <returns>The dialogue.</returns>
    /// <exception cref="JsonException">The dialogue file lacks something it must have.</exception>
    Task<DialogueScript> Load(CancellationToken cancellation = default);
}

/// <inheritdoc cref="IDialogueLibrary" />
internal sealed class DialogueLibrary([FromKeyedServices(DataKeys.Dialogue)] IAsset<Json> asset) : IDialogueLibrary
{
    private readonly JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter(), new WholeNumberConverter() } };

    /// <inheritdoc />
    public async Task<DialogueScript> Load(CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        Json file = await asset.Load();
        return JsonSerializer.Deserialize<DialogueScript>(Json.Stringify(file.Data), options)
            ?? throw new JsonException("The dialogue file is empty.");
    }
}
