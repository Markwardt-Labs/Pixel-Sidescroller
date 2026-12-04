namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the rules of fishing, the banks it is done from, how the line is drawn and when it rains.</summary>
internal sealed class FishingTests(Node testScene) : TestClass(testScene)
{
    private Angler angler = null!;
    private double roll;

    /// <summary>Gives an angler whose chances the test sets.</summary>
    [Setup]
    public void Make()
    {
        roll = 0;
        angler = new Angler { Roll = () => roll };
    }

    /// <summary>A bite follows a wait, and pulling then brings something up.</summary>
    [Test]
    public void CatchesOnABite()
    {
        angler.Step(1, true).Outcome.ShouldBe(FishingOutcome.None);

        angler.Cast(Waters.River, false);
        Pass(1.1);
        angler.State.ShouldBe(AnglerState.Waiting);
        Pass(0.2);
        angler.State.ShouldBe(AnglerState.Bite);

        FishingStep caught = angler.Step(0.01, true);

        caught.Outcome.ShouldBe(FishingOutcome.Caught);
        caught.Item.ShouldBe("minnow");
        angler.State.ShouldBe(AnglerState.Idle);
    }

    /// <summary>Pulling at a nibble, or before anything, scares the fish and the wait begins again.</summary>
    [Test]
    public void ScaresWhatOnlyNibbles()
    {
        roll = 0.5;
        angler.Cast(Waters.River, false);
        angler.Step(0.1, true).Outcome.ShouldBe(FishingOutcome.Scared);

        Pass(2.8);
        angler.State.ShouldBe(AnglerState.Nibble);
        angler.Step(0.01, true).Outcome.ShouldBe(FishingOutcome.Scared);
        angler.State.ShouldBe(AnglerState.Waiting);

        Pass(2.8);
        Pass(0.25);
        angler.State.ShouldBe(AnglerState.Waiting);
        Pass(1.1);
        angler.State.ShouldBe(AnglerState.Bite);
    }

    /// <summary>A bite left too long gets away, and the line stays out until taken in.</summary>
    [Test]
    public void LosesWhatIsLeftTooLong()
    {
        angler.Cast(Waters.River, false);
        Pass(1.3);

        angler.Step(0.8, false).Outcome.ShouldBe(FishingOutcome.Escaped);
        angler.State.ShouldBe(AnglerState.Waiting);

        angler.Stop();
        angler.State.ShouldBe(AnglerState.Idle);
    }

    /// <summary>Rain brings bites twice as soon, and eels up in open water only.</summary>
    [Test]
    public void FishesDifferentlyInRain()
    {
        angler.Cast(Waters.River, true);
        Pass(0.65);
        angler.State.ShouldBe(AnglerState.Bite);

        Catches.In(Waters.River, false).ShouldBe(["minnow", "trout", "boot", "goldscale"], ignoreOrder: true);
        Catches.In(Waters.River, true).ShouldBe(["minnow", "trout", "boot", "goldscale", "eel"], ignoreOrder: true);
        Catches.In(Waters.Cave, true).ShouldBe(["glowfin", "minnow", "boot"], ignoreOrder: true);
    }

    /// <summary>Everything caught is in the item book and the market will take it.</summary>
    [Test]
    public async Task SellsEveryCatch()
    {
        CraftingBook book = await Books.Load();
        foreach (string item in Catches.All())
        {
            book.Items.ContainsKey(item).ShouldBeTrue(item);
            book.Market.Wanted.ContainsKey(item).ShouldBeTrue(item);
        }
    }

    /// <summary>Every bank is solid ground with water where the float lands, clear of everything else that can be used.</summary>
    [Test]
    public void PutsEveryBankByWater()
    {
        int spots = 0;
        foreach (string name in new[] { "Level", "Cottage", "Tavern", "Cave", "Wilds", "Barrow", "Frostfell", "Mirefen", "Pit", "Spire" })
        {
            Level level = GD.Load<PackedScene>($"res://Scenes/{name}.tscn").Instantiate<Level>();
            foreach (FishingSpot spot in level.Fishing)
            {
                spots++;
                string what = $"{name} {spot.Name}";
                TileMapLayer terrain = level.GetNode<TileMapLayer>("Terrain");
                terrain.GetCellSourceId(terrain.LocalToMap(spot.Position + new Vector2(0, 8))).ShouldBeGreaterThanOrEqualTo(0, what);
                terrain.GetCellSourceId(terrain.LocalToMap(spot.Position + new Vector2(0, -24))).ShouldBeLessThan(0, what);
                level.GetNode("Water").GetChildren().OfType<AnimatedSprite2D>()
                    .Any(water => spot.Float.X >= water.Position.X && spot.Float.X < water.Position.X + 32 && Mathf.Abs(spot.Float.Y - (water.Position.Y + 3)) <= 2)
                    .ShouldBeTrue(what);
                level.DoorAt(spot.Position).ShouldBeNull(what);
                level.StationAt(spot.Position).ShouldBeNull(what);
                level.GatherableAt(spot.Position).ShouldBeNull(what);
                level.ChestAt(spot.Position).ShouldBeNull(what);
                level.NpcAt(spot.Position).ShouldBeNull(what);
                level.FishingAt(spot.Position).ShouldBe(spot, what);
                level.FishingAt(spot.Position + new Vector2(40, 0)).ShouldBeNull(what);
            }

            level.Free();
        }

        spots.ShouldBeGreaterThanOrEqualTo(3);
    }

    /// <summary>The float dips when nibbled, goes under when bitten and the catch flies to the player.</summary>
    [Test]
    public void DrawsTheLine()
    {
        FishingLine line = new();
        TestScene.AddChild(line);
        line.Out.ShouldBeFalse();

        line.Hold(new Vector2(100, 100), new Vector2(136, 131), AnglerState.Waiting);
        line.Out.ShouldBeTrue();
        float riding = line.Bobber.Y;
        riding.ShouldBe(131, 1);
        line.Tip.X.ShouldBeGreaterThan(100);

        line.Hold(new Vector2(100, 100), new Vector2(136, 131), AnglerState.Nibble);
        line.Bobber.Y.ShouldBe(132);

        line.Hold(new Vector2(100, 100), new Vector2(64, 131), AnglerState.Bite);
        line.Bobber.Y.ShouldBe(134);
        line.Tip.X.ShouldBeLessThan(100);

        line.Land(24, new Vector2(100, 70));
        line.Reel();
        line.Out.ShouldBeFalse();
        line.Flying.ShouldBeTrue();
        line._Process(1);
        line.Flying.ShouldBeFalse();
        line.Free();
    }

    /// <summary>Showers come round by the clock, gathering and clearing gradually.</summary>
    [Test]
    public void RainsByTheClock()
    {
        Clock clock = new();
        Weather weather = new(clock);
        (double Seconds, float Rain)[] expected = [(0, 0), (169, 0), (173, 0.5f), (176, 1), (200, 1), (237, 0.5f), (240, 0), (240 + 200, 1)];

        foreach ((double seconds, float rain) in expected)
        {
            clock.Seconds = seconds;
            weather.Rain.ShouldBe(rain, 0.001f, $"{seconds}");
        }
    }

    /// <summary>A shower is as thick as it is heavy, and none at all under a clear sky.</summary>
    [Test]
    public void ThickensTheRain()
    {
        Ambience air = new() { Kind = AmbienceKind.Rain };
        air.Count.ShouldBe(0);
        air.Strength = 0.5f;
        int light = air.Count;
        air.Strength = 1;

        air.Count.ShouldBeGreaterThan(light);
        air.Speck(3, 1, new Rect2(0, 0, 640, 360)).Size.X.ShouldBe(1);
        air.Shows(new Rect2(10, 100, 1, 5)).ShouldBeTrue();
        air.Blocked = point => point.Y > 104;
        air.Shows(new Rect2(10, 100, 1, 5)).ShouldBeFalse();
        air.Shows(new Rect2(10, 90, 1, 5)).ShouldBeTrue();
        air.Free();
    }

    private void Pass(double seconds)
    {
        for (double passed = 0; passed < seconds - 0.001; passed += 0.05)
        {
            angler.Step(0.05, false).Outcome.ShouldBe(FishingOutcome.None);
        }
    }
}
