namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the game's real recipe file against itself and the levels.</summary>
internal sealed class RecipeBookTests(Node testScene) : TestClass(testScene)
{
    private CraftingBook book = null!;

    /// <summary>Loads the book.</summary>
    [Setup]
    public async Task Load() => book = await Books.Load();

    /// <summary>Nothing refers to an item that does not exist, and icons are distinct frames of the strip.</summary>
    [Test]
    public void HasNoDanglingReferences()
    {
        IEnumerable<string> named = book.Brews.SelectMany(brew => brew.Ingredients.Keys.Append(brew.Result))
            .Concat(book.Upgrades.SelectMany(upgrade => upgrade.Costs.SelectMany(cost => cost.Keys)))
            .Concat(book.Drops.Values.SelectMany(drop => drop.Keys));
        named.ShouldAllBe(item => book.Items.ContainsKey(item));
        book.Drops.Keys.ShouldAllBe(kind => Enum.IsDefined(typeof(EnemyKind), kind));
        book.Items.Values.Select(item => item.Icon).Distinct().Count().ShouldBe(book.Items.Count);
        Vector2I strip = (Vector2I)GD.Load<Texture2D>("res://Assets/Items/Icons.png").GetSize();
        book.Items.Values.ShouldAllBe(item => item.Icon >= 0 && (item.Icon + 1) * 18 <= strip.X);
    }

    /// <summary>Every potion can be brewed, each mixture is its own, fits the pot and has a clue if hidden.</summary>
    [Test]
    public void BrewsEveryPotion()
    {
        book.Brews.Select(brew => brew.Result).Order().ShouldBe(book.Items.Where(pair => pair.Value.Effect != PotionEffect.None).Select(pair => pair.Key).Order());
        book.Brews.Select(brew => string.Join(",", brew.Ingredients.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}{pair.Value}"))).Distinct().Count().ShouldBe(book.Brews.Count);
        book.Brews.ShouldAllBe(brew => brew.Ingredients.Values.Sum() <= 3);
        book.Brews.ShouldAllBe(brew => brew.Known || brew.Hint.Length > 0);
    }

    /// <summary>Every material that anything asks for can be gathered, fished for or taken from an enemy.</summary>
    [Test]
    public void CanObtainEveryMaterial()
    {
        HashSet<string> sources = [.. book.Drops.Values.SelectMany(drop => drop.Keys), .. Catches.All(), Champions.Trophy];
        foreach (string name in new[] { "Level", "Cottage", "Tavern", "Cave", "Wilds", "Barrow", "Frostfell", "Mirefen", "Pit", "Spire" })
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            foreach (Gatherable plant in level.Gatherables)
            {
                book.Items.ContainsKey(plant.Item).ShouldBeTrue($"{name} {plant.Name}");
                sources.Add(plant.Item);
            }

            level.Free();
        }

        IEnumerable<string> wanted = book.Brews.SelectMany(brew => brew.Ingredients.Keys).Concat(book.Upgrades.SelectMany(upgrade => upgrade.Costs.SelectMany(cost => cost.Keys)));
        wanted.Distinct().ShouldAllBe(item => sources.Contains(item));
    }

    /// <summary>Gatherables and stations stand on ground, clear of doorways, and stations clear of characters.</summary>
    [Test]
    public void PlacesThingsWithinReach()
    {
        foreach (string name in new[] { "Level", "Cottage", "Cave", "Wilds", "Barrow", "Frostfell", "Mirefen", "Pit", "Spire" })
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            TileMapLayer? terrain = level.GetNodeOrNull<TileMapLayer>("Terrain");
            List<Node2D> things = [.. level.Gatherables, .. level.GetNodeOrNull("Stations")?.GetChildren().Cast<Node2D>() ?? []];
            things.ShouldNotBeEmpty(name);
            foreach (Node2D thing in things)
            {
                if (terrain is not null)
                {
                    terrain.GetCellSourceId(terrain.LocalToMap(thing.Position + new Vector2(0, 8))).ShouldBeGreaterThanOrEqualTo(0, $"{name} {thing.Name}");
                    terrain.GetCellSourceId(terrain.LocalToMap(thing.Position + new Vector2(0, -24))).ShouldBeLessThan(0, $"{name} {thing.Name} is buried");
                }

                level.GetNode("Doors").GetChildren().Cast<Door>().Any(door => door.Reaches(thing.Position)).ShouldBeFalse($"{name} {thing.Name} is in a doorway");
            }

            foreach (Station station in level.GetNodeOrNull("Stations")?.GetChildren().Cast<Station>() ?? [])
            {
                IEnumerable<Npc> people = level.GetNodeOrNull("Npcs")?.GetChildren().Cast<Npc>() ?? [];
                people.ShouldAllBe(npc => Mathf.Abs(npc.Position.X - station.Position.X) > 40);
            }

            level.Free();
        }
    }

    /// <summary>A file with a fraction where a count belongs is refused.</summary>
    [Test]
    public async Task RefusesAFractionalCount()
    {
        Mock<IAsset<Json>> asset = new Mock<IAsset<Json>>();
        Json broken = new() { Data = Json.ParseString("{\"items\":{\"a\":{\"name\":\"A\",\"description\":\"\",\"icon\":1.5}},\"brews\":[],\"upgrades\":[],\"drops\":{}}") };
        asset.Setup(a => a.Load()).Returns(Task.FromResult(broken));

        await Should.ThrowAsync<System.Text.Json.JsonException>(() => new RecipeLibrary(asset.Object).Load());
    }
}
