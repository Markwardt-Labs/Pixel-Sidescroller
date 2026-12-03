namespace Markwardt.PixelSidescroller;

/// <summary>Reads the game's quests.</summary>
internal interface IQuestLibrary
{
    /// <summary>Loads them.</summary>
    /// <param name="cancellation">Cancels the load.</param>
    /// <returns>The quests.</returns>
    /// <exception cref="JsonException">The file lacks something it must have.</exception>
    Task<QuestList> Load(CancellationToken cancellation = default);
}

/// <inheritdoc cref="IQuestLibrary" />
internal sealed class QuestLibrary([FromKeyedServices(DataKeys.Quests)] IAsset<Json> asset) : IQuestLibrary
{
    private readonly JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter(null, false), new WholeNumberConverter() } };

    /// <inheritdoc />
    public async Task<QuestList> Load(CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        Json file = await asset.Load();
        return JsonSerializer.Deserialize<QuestList>(Json.Stringify(file.Data, string.Empty, false), options) ?? throw new JsonException("The quest file is empty.");
    }
}
