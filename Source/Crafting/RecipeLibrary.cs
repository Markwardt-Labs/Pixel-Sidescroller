namespace Markwardt.PixelSidescroller;

/// <summary>Reads the game's items and recipes.</summary>
internal interface IRecipeLibrary
{
    /// <summary>Loads them.</summary>
    /// <param name="cancellation">Cancels the load.</param>
    /// <returns>The book.</returns>
    /// <exception cref="JsonException">The file lacks something it must have.</exception>
    Task<CraftingBook> Load(CancellationToken cancellation = default);
}

/// <inheritdoc cref="IRecipeLibrary" />
internal sealed class RecipeLibrary([FromKeyedServices(DataKeys.Recipes)] IAsset<Json> asset) : IRecipeLibrary
{
    private readonly JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter(null, false), new WholeNumberConverter() } };

    /// <inheritdoc />
    public async Task<CraftingBook> Load(CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        Json file = await asset.Load();

        // Unsorted, so that items keep the order they are written in, which menus show.
        return JsonSerializer.Deserialize<CraftingBook>(Json.Stringify(file.Data, string.Empty, false), options) ?? throw new JsonException("The recipe file is empty.");
    }
}
