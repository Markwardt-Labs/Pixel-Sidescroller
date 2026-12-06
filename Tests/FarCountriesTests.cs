namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the Icefall, the Coast and the Glasslands: the boss at each far end and the hall each one keeps.</summary>
internal sealed class FarCountriesTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Each country ends in one named boss that sets the flag its quest waits for.</summary>
    [Test]
    public void EndsInANamedBoss()
    {
        (string Scene, EnemyKind Kind, string Called, string Marks)[] bosses =
        [
            ("Icefall", EnemyKind.Troll, "Hrimgar the Elder", "icefall:elder"),
            ("Coast", EnemyKind.Gulper, "The Brine Mother", "coast:mother"),
            ("Glasslands", EnemyKind.Colossus, "The Obsidian Colossus", "glass:colossus"),
        ];
        foreach ((string scene, EnemyKind kind, string called, string marks) in bosses)
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{scene}.tscn").Instantiate<Level>();
            Enemy boss = level.Enemies.Single(enemy => enemy.Kind == kind);
            (boss.Called, boss.Marks).ShouldBe((called, marks), scene);
            level.Enemies.Count(enemy => enemy.Marks.Length > 0).ShouldBe(1, scene);
            level.Free();
        }
    }

    /// <summary>Each country holds a hall with a keeper, and the keeper's door leads out to the country.</summary>
    [Test]
    public void KeepsAHallWithAKeeper()
    {
        (string Country, string Hall, string Door, string Keeper)[] halls =
        [
            ("Icefall", "Longhouse", "Longhouse", "sigrun"),
            ("Coast", "Lighthouse", "Lighthouse", "maren"),
            ("Glasslands", "Glassworks", "Glassworks", "orsolya"),
        ];
        foreach ((string country, string hall, string door, string keeper) in halls)
        {
            Level outside = GD.Load<PackedScene>($"res://Scenes/{country}.tscn").Instantiate<Level>();
            Level inside = GD.Load<PackedScene>($"res://Scenes/{hall}.tscn").Instantiate<Level>();
            outside.Door(door).Destination.ToString().ShouldBe(hall);
            inside.Door("Exit").Destination.ToString().ShouldBe(country);
            inside.Npcs.Select(npc => npc.Character).ShouldBe([keeper], hall);
            outside.Free();
            inside.Free();
        }
    }
}
