namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the things drifting in a level's air.</summary>
internal sealed class AmbienceTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Whatever drifts stays in view, in whole units, and keeps moving.</summary>
    [Test]
    public void DriftsWithinTheView()
    {
        Rect2 view = new(900, 20, 640, 360);
        foreach (AmbienceKind kind in Enum.GetValues<AmbienceKind>())
        {
            Ambience air = new() { Kind = kind, Strength = 1 };
            for (int i = 0; i < air.Count; i++)
            {
                Rect2 first = air.Speck(i, 0, view);
                foreach (double time in new[] { 0.0, 3.5, 100.25 })
                {
                    Rect2 speck = air.Speck(i, time, view);
                    view.Grow(1).HasPoint(speck.Position).ShouldBeTrue($"{kind} {i} {speck}");
                    speck.Position.ShouldBe(speck.Position.Floor());
                }

                air.Speck(i, 0.7, view).ShouldNotBe(first, $"{kind} {i}");
            }

            air.Free();
        }
    }

    /// <summary>Each outdoor and underground level has its own.</summary>
    [Test]
    public void FillsTheLevels()
    {
        (string Scene, AmbienceKind Kind)[] expected = [("Level", AmbienceKind.Leaves), ("Wilds", AmbienceKind.Leaves), ("Cave", AmbienceKind.Drips), ("Barrow", AmbienceKind.Motes)];
        foreach ((string scene, AmbienceKind kind) in expected)
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{scene}.tscn").Instantiate<Level>();
            TestScene.AddChild(level);
            level.GetNode<Ambience>("Ambience").Kind.ShouldBe(kind, scene);
            level.Free();
        }
    }
}
