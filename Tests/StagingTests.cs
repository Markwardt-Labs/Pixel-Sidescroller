namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the things that come and go with the story: doors, characters, scenery and sleeping enemies.</summary>
internal sealed class StagingTests(Node testScene) : TestClass(testScene)
{
    /// <summary>A door that is shut is not in reach, and a scene's conditions are read as a list.</summary>
    [Test]
    public void ShutsADoor()
    {
        Door door = new() { Position = new Vector2(100, 300), Appears = "a; !b ;" };

        door.Conditions.ShouldBe(["a", "!b"]);
        door.Reaches(new Vector2(100, 300)).ShouldBeTrue();

        door.Shut = true;
        door.Reaches(new Vector2(100, 300)).ShouldBeFalse();
        door.Free();
    }

    /// <summary>Characters, scenery and enemies read their conditions the same way.</summary>
    [Test]
    public void ReadsConditionsFromEverything()
    {
        Npc npc = new() { Appears = "done:quiet;!ending:done" };
        Staged staged = new() { Appears = "moot:won" };
        Enemy enemy = new() { Awakens = "echo:wakes; !echo:fallen" };

        npc.Conditions.ShouldBe(["done:quiet", "!ending:done"]);
        staged.Conditions.ShouldBe(["moot:won"]);
        enemy.Conditions.ShouldBe(["echo:wakes", "!echo:fallen"]);
        new Npc().Conditions.ShouldBeEmpty();
        npc.Free();
        staged.Free();
        enemy.Free();
    }

    /// <summary>The belfry's enemy sleeps until the bell is struck, answers to its own name and marks the flag as it falls.</summary>
    [Test]
    public void KeepsTheEchoAsleep()
    {
        Level belfry = GD.Load<PackedScene>("res://Scenes/Belfry.tscn").Instantiate<Level>();
        Enemy echo = belfry.Enemies.Single();

        (echo.Kind, echo.Dormant, echo.Title, echo.Marks).ShouldBe((EnemyKind.BarrowKing, true, "The Hollow's Echo", "echo:fallen"));
        echo.Conditions.ShouldBe(["echo:wakes", "!echo:fallen"]);
        belfry.Hostile.ShouldBeTrue();
        belfry.Free();
    }

    /// <summary>What hangs in the belfry changes with how the bell was ended, and nothing of it shows before then.</summary>
    [Test]
    public void ShowsHowTheBellWasEnded()
    {
        Level belfry = GD.Load<PackedScene>("res://Scenes/Belfry.tscn").Instantiate<Level>();
        Story story = new(new Satchel());
        Staged Find(string name) => belfry.Staged.Single(staged => staged.Name == name);

        belfry.Staged.Where(staged => staged.Name != "Bell").ShouldAllBe(staged => !story.Holds(staged.Conditions));
        story.Holds(Find("Bell").Conditions).ShouldBeTrue();

        story.Set("echo:fight");
        story.Holds(Find("Bell").Conditions).ShouldBeFalse();
        story.Clear("echo:fight");
        story.Set("ending:league");

        (story.Holds(Find("Bell").Conditions), story.Holds(Find("End_league").Conditions), story.Holds(Find("End_covenant").Conditions)).ShouldBe((false, true, false));
        belfry.Free();
    }
}

