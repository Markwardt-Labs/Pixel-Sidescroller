namespace Markwardt.PixelSidescroller.Tests;

/// <summary>The game's real item and recipe book, read the way the game reads it.</summary>
internal static class Books
{
    /// <summary>Loads the book.</summary>
    /// <returns>The book.</returns>
    public static async Task<CraftingBook> Load()
    {
        Mock<IAsset<Json>> asset = new Mock<IAsset<Json>>();
        asset.Setup(a => a.Load()).Returns(Task.FromResult(GD.Load<Json>("res://Assets/Crafting/Recipes.json")));
        return await new RecipeLibrary(asset.Object).Load();
    }
}
