namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks attuning, the travel menu and where the stones stand.</summary>
internal sealed class WaystoneTests(Node testScene) : TestClass(testScene)
{
    private readonly List<string> scenes = ["Level", "Wilds", "Cave", "Barrow", "Frostfell", "Mirefen", "Spire"];
    private Satchel satchel = null!;
    private Waystones waystones = null!;
    private WaystoneMenu menu = null!;
    private List<WayPoint> stones = [];

    /// <summary>Starts with nothing attuned and two stones.</summary>
    [Setup]
    public void Reset()
    {
        satchel = new Satchel();
        waystones = new Waystones(satchel);
        menu = new WaystoneMenu(waystones);
        stones =
        [
            new WayPoint { Id = "a", Title = "First field", Location = Location.Village, Position = new Vector2(1, 2) },
            new WayPoint { Id = "b", Title = "Second field", Location = Location.Cave, Position = new Vector2(3, 4) },
        ];
    }

    /// <summary>A stone stays attuned in the satchel, which is what is saved.</summary>
    [Test]
    public void RemembersAttunedStones()
    {
        waystones.Attuned("a").ShouldBeFalse();

        waystones.Attune("a");
        waystones.Attune("a");

        waystones.Attuned("a").ShouldBeTrue();
        Satchel restored = new();
        restored.Restore(satchel.Snapshot());
        new Waystones(restored).Attuned("a").ShouldBeTrue();
        restored.Level("way:a").ShouldBe(1);
    }

    /// <summary>Only attuned stones other than the one being touched can be travelled to, and choosing one closes the menu.</summary>
    [Test]
    public void OffersTheOtherAttunedStones()
    {
        waystones.Attune("a");
        menu.Offer("a", stones);
        menu.Open();
        menu.Header.ShouldBe("First field. 1 of 2 stones attuned.");
        menu.Rows.Select(row => row.Label).ShouldBe(["??? (not yet attuned)", "Close"]);
        menu.Accept().ShouldBeTrue();

        waystones.Attune("b");
        WayPoint? chosen = null;
        menu.Chosen += point => chosen = point;
        menu.Open();
        menu.Rows.Select(row => row.Label).ShouldBe(["Second field", "Close"]);

        menu.Accept().ShouldBeFalse();

        chosen.ShouldBe(stones[1]);
    }

    /// <summary>Every stone has its own name and stands clear of everything else that can be used, and of enemies.</summary>
    [Test]
    public void StandsClearOfEverything()
    {
        List<string> ids = [];
        foreach (string name in scenes)
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            foreach (Waystone stone in level.Waystones)
            {
                ids.Add(stone.Id);
                stone.Title.ShouldNotBeEmpty();
                Vector2 feet = stone.Position + new Vector2(0, -1);
                foreach (float x in new[] { feet.X - 18, feet.X, feet.X + 18 })
                {
                    Vector2 at = new(x, feet.Y);
                    level.NpcAt(at).ShouldBeNull($"{stone.Id} at {x}");
                    level.ChestAt(at).ShouldBeNull($"{stone.Id} at {x}");
                    level.GatherableAt(at).ShouldBeNull($"{stone.Id} at {x}");
                    level.StationAt(at).ShouldBeNull($"{stone.Id} at {x}");
                    level.FishingAt(at).ShouldBeNull($"{stone.Id} at {x}");
                    level.GetNode("Doors").GetChildren().OfType<Door>().Any(door => door.Reaches(at)).ShouldBeFalse($"{stone.Id} at {x}");
                }

                // Enemies notice nobody a floor above or below them.
                float floor = 90;
                foreach (Enemy enemy in level.Enemies.Where(enemy => Math.Abs(enemy.Position.Y - stone.Position.Y) <= floor || !level.Storeyed))
                {
                    EnemyBrain brain = new();
                    brain.Begin(enemy.Kind, enemy.Position.X, enemy.PatrolRange, 0, level.Size.X, true);

                    // A practice dummy sees nothing, but would still be drawn over the stone.
                    (Math.Abs(enemy.Position.X - stone.Position.X) - enemy.PatrolRange).ShouldBeGreaterThan(Math.Max(brain.Stats.Sight, 32), $"{enemy.Name} is too near {stone.Id}");
                }
            }

            level.Free();
        }

        ids.Count.ShouldBe(7);
        ids.Distinct().Count().ShouldBe(ids.Count);
    }
}
