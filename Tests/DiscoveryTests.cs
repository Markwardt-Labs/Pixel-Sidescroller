namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks that every trait can be discovered, and from one place only.</summary>
internal sealed class DiscoveryTests(Node testScene) : TestClass(testScene)
{
    private readonly string[] levels = ["Level", "Cottage", "Tavern", "Cave", "Wilds", "Barrow", "Frostfell", "Mirefen", "Pit", "Spire"];

    /// <summary>Between trainers, books, bosses and the pit there is exactly one way to each trait.</summary>
    [Test]
    public async Task GivesEveryTraitOneSource()
    {
        Mock<IAsset<Json>> asset = new Mock<IAsset<Json>>();
        asset.Setup(a => a.Load()).Returns(Task.FromResult(GD.Load<Json>("res://Assets/Dialogue/Dialogue.json")));
        DialogueScript script = await new DialogueLibrary(asset.Object).Load();
        Satchel satchel = new();
        Progression progression = new(satchel);
        Traits traits = new(satchel, progression);

        List<Trait> taught = [.. script.Characters.Values.SelectMany(speaker => speaker.Lesson?.Traits ?? [])];
        List<Trait> read = [];
        foreach (string name in levels)
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            read.AddRange(level.Tomes.Select(tome => tome.Trait));
            level.Free();
        }

        List<Trait> beaten = [.. Enum.GetValues<EnemyKind>().Select(traits.From).OfType<Trait>()];
        List<Trait> won = [.. new Trials(satchel, new Charms(satchel, progression)).All.Select(trial => trial.Trait).OfType<Trait>()];

        (taught.Count, read.Count, beaten.Count, won.Count).ShouldBe((18, 12, 5, 1));
        taught.Concat(read).Concat(beaten).Concat(won).Order().ShouldBe(Enum.GetValues<Trait>());
    }

    /// <summary>A book stands clear of whatever else would answer to the same key.</summary>
    [Test]
    public void KeepsBooksClearOfEverythingElse()
    {
        foreach (string name in levels)
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            List<Node2D> others = [.. level.Chests, .. level.Caches, .. level.Doors, .. level.Npcs, .. level.Beds, .. level.Gatherables];
            foreach (Tome tome in level.Tomes)
            {
                others.Where(other => other.Position.DistanceTo(tome.Position) < 40).Select(other => other.Name.ToString()).ShouldBeEmpty($"{name} {tome.Name}");
            }

            level.Free();
        }
    }
}
