namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the network of areas and the wilderness generated between them.</summary>
internal sealed class WildernessTests(Node testScene) : TestClass(testScene)
{
    private readonly AreaNetwork network = new();
    private readonly WildernessBuilder builder = new(new WildernessPlanner(), new BlendedTiles());

    /// <summary>Every road's ends have a door leading onto it, which comes out at the wilderness's door back.</summary>
    [Test]
    public void JoinsAreasByTheirDoors()
    {
        foreach (Road road in network.Roads)
        {
            foreach ((Location area, string end) in new[] { (road.West, "West"), (road.East, "East") })
            {
                Level level = Scene(area);
                Door door = level.Door(road.DoorIn(area));
                (door.Destination, door.DestinationDoor).ShouldBe((road.Way, end), $"{area} onto {road.Way}");
                level.Doors.Count(one => network.Areas.Contains(one.Destination)).ShouldBe(0, $"{area} leads straight to another area");
                level.Free();
            }
        }

        network.Neighbors(Location.Village).ShouldBe([Location.Frostfell, Location.Mirefen, Location.Wilds], true);
        network.Neighbors(Location.Wilds).ShouldBe([Location.Village, Location.Ashlands, Location.Icefall], true);
        network.Neighbors(Location.Ashlands).ShouldBe([Location.Wilds, Location.Glasslands], true);
        network.Neighbors(Location.Mirefen).ShouldBe([Location.Village, Location.Coast], true);
        network.Neighbors(Location.Icefall).ShouldBe([Location.Wilds]);
        network.Neighbors(Location.Coast).ShouldBe([Location.Mirefen]);
        network.Neighbors(Location.Glasslands).ShouldBe([Location.Ashlands]);
        network.Neighbors(Location.Cave).ShouldBeEmpty();
        network.Areas.ShouldAllBe(area => network.RoadAt(area) == null);
    }

    /// <summary>Whatever the seed, the ground can be crossed both ways on foot and both ends are open and level.</summary>
    [Test]
    public void LaysGroundThatCanAlwaysBeCrossed()
    {
        WildernessPlanner planner = new();
        for (int seed = 0; seed < 400; seed++)
        {
            WildernessPlan plan = planner.Plan(new Random(seed));
            IReadOnlyList<int?> heights = plan.Heights;
            string where = $"seed {seed}";

            heights.Take(6).Concat(heights.TakeLast(6)).ShouldAllBe(height => height == 0, where);
            plan.Ledges.ShouldNotBeEmpty(where);
            for (int x = 1; x < heights.Count; x++)
            {
                if (heights[x - 1] is int before && heights[x] is int here)
                {
                    Math.Abs(here - before).ShouldBeLessThanOrEqualTo(1, where);
                }
            }

            for (int x = 0; x < heights.Count; x++)
            {
                if (heights[x] is null && heights[x - 1] is not null)
                {
                    int wide = heights.Skip(x).TakeWhile(height => height is null).Count();
                    wide.ShouldBe(2, where);
                    (heights[x - 1], heights[x + wide]).ShouldBe((0, 0), where);
                }
            }

            foreach (WildernessLedge ledge in plan.Ledges)
            {
                Enumerable.Range(ledge.Column, ledge.Width).ShouldAllBe(x => heights[x] != null && ledge.Row == 11 - heights[x] - 2, where);
            }
        }
    }

    /// <summary>The same road in the same world is the same ground, and another world's is not.</summary>
    [Test]
    public void BuildsTheSameForTheSameWorld()
    {
        Road road = network.Roads[2];
        string Print(string world)
        {
            Level level = Build(road, world);
            TileMapLayer terrain = level.GetNode<TileMapLayer>("Terrain");
            string print = string.Join(';', terrain.GetUsedCells().Select(cell => $"{cell}{terrain.GetCellAtlasCoords(cell)}"))
                + string.Join(';', level.Enemies.Select(enemy => $"{enemy.Kind}{enemy.Position}"))
                + string.Join(';', level.Gatherables.Select(plant => $"{plant.Name}{plant.Item}{plant.Position}"));
            level.Free();
            return print;
        }

        Print("one").ShouldBe(Print("one"));
        Print("one").ShouldNotBe(Print("two"));
    }

    /// <summary>
    /// A wilderness leads from one area's country into the other's: its ground, light and cold go over by degrees, and
    /// what lives and lies in it comes from whichever is nearer.
    /// </summary>
    [Test]
    public void ShiftsFromOneAreaToTheOther()
    {
        foreach (string world in new[] { "a", "b", "c", "d" })
        {
            Level pass = Build(network.Roads[0], world);
            float length = pass.Size.X;
            TileMapLayer terrain = pass.GetNode<TileMapLayer>("Terrain");

            (pass.ColdAt(0), pass.ColdAt(length)).ShouldBe((1, 0));
            pass.ColdAt(length / 2).ShouldBe(0.5f, 0.01f);
            pass.MarshAt(length / 2).ShouldBe(0);
            List<int> sources = [.. Enumerable.Range(0, (int)length / 32).Select(x => terrain.GetCellSourceId(new Vector2I(x, 12))).Where(source => source >= 0).Select(source => source / 4)];
            sources.ShouldBeInOrder();
            sources.Distinct().Count().ShouldBe(7);
            pass.Enemies.Where(enemy => enemy.Kind is EnemyKind.FrostWolf or EnemyKind.Imp).ShouldAllBe(enemy => enemy.Position.X < length * 0.8f);
            pass.Enemies.Any(enemy => enemy.Position.X > length * 0.8f).ShouldBeFalse("the village has no foes to lend");
            pass.GetNode("Ice").GetChildren().OfType<IcePatch>().ShouldAllBe(patch => patch.Position.X < length * 0.8f);
            pass.GetNode("Hearths").GetChildren().Count.ShouldBe(1);
            pass.Free();
        }
    }

    /// <summary>
    /// Each wilderness has its walls, a door at either end, checkpoints and something to find; what stands in it rests on
    /// ground, foes keep clear of the ends, and no boss or practice dummy strays into it.
    /// </summary>
    [Test]
    public void StandsEverythingOnTheGround()
    {
        foreach (Road road in network.Roads)
        {
            foreach (string world in new[] { "a", "b", "c", "d", "e", "f" })
            {
                Level level = Build(road, world);
                string where = $"{road.Way} {world}";

                (level.Door("West").Destination, level.Door("West").DestinationDoor).ShouldBe((road.West, road.WestDoor));
                (level.Door("East").Destination, level.Door("East").DestinationDoor).ShouldBe((road.East, road.EastDoor));
                level.Chests.Single().Id.ShouldBe($"road-{road.Way}");
                level.GetNode("Checkpoints").GetChildCount().ShouldBeGreaterThan(6, where);
                level.Enemies.ShouldNotBeEmpty(where);
                level.Gatherables.ShouldNotBeEmpty(where);
                level.Enemies.Select(enemy => enemy.Kind).ShouldNotContain(EnemyKind.Dummy);
                level.Enemies.ShouldAllBe(enemy => enemy.Title.Length == 0 && enemy.Dormant == enemy.Ambush && enemy.Position.X >= 384 && enemy.Position.X <= level.Size.X - 384);
                level.Enemies.Count(enemy => enemy.Ambush).ShouldBeOneOf(0, 2);
                level.Shrines.Single().Blessing.ShouldBe(road.Blessing, where);
                level.Tint.ShouldNotBeNull();

                IEnumerable<Node2D> standing = [.. level.Doors, .. level.Enemies, .. level.Gatherables, .. level.Urns, .. level.Kegs, .. level.Vents, .. level.Flames, .. level.Shrines, .. level.Chests, .. level.GetNode("Checkpoints").GetChildren().OfType<Marker2D>()];
                foreach (Node2D thing in standing)
                {
                    level.Covered(thing.Position + new Vector2(0, 4)).ShouldBeTrue($"{where} {thing.Name} {thing.Position}");
                    level.Covered(thing.Position - new Vector2(0, 12)).ShouldBeFalse($"{where} {thing.Name} {thing.Position}");
                }

                // Nothing to wade or slide on reaches over water or a step.
                foreach (Node2D patch in level.GetNode("Ice").GetChildren().Concat(level.GetNode("Bog").GetChildren()).OfType<Node2D>())
                {
                    float width = patch is IcePatch ice ? ice.Width : ((BogPatch)patch).Width;
                    for (float x = -16; x <= width + 16; x += 16)
                    {
                        level.Covered(patch.Position + new Vector2(x, 4)).ShouldBeTrue($"{where} {patch.Name}");
                        level.Covered(patch.Position + new Vector2(x, -12)).ShouldBeFalse($"{where} {patch.Name}");
                    }
                }

                level.Free();
            }
        }
    }

    /// <summary>
    /// Two lie in wait on most roads, and the road out to the Ashlands burns at its far end: its gaps there are filled
    /// with molten rock and its ground spits flame.
    /// </summary>
    [Test]
    public void SetsAmbushesAndBurnsTowardsTheAshlands()
    {
        int ambushed = 0;
        int molten = 0;
        int vents = 0;
        foreach (string world in new[] { "a", "b", "c", "d", "e", "f" })
        {
            Level level = Build(network.RoadAt(Location.AshRoad)!, world);
            float length = level.Size.X;

            (level.AshAt(0), level.AshAt(length)).ShouldBe((0, 1));
            ambushed += level.Enemies.Count(enemy => enemy.Ambush);
            molten += level.GetNode("Water").GetChildren().OfType<AnimatedSprite2D>()
                .Count(surface => ((AtlasTexture)surface.SpriteFrames.GetFrameTexture("default", 0)).Atlas.ResourcePath.EndsWith("Lava.png", StringComparison.Ordinal));
            vents += level.Flames.Count();
            level.Flames.ShouldAllBe(vent => vent.Position.X > length * 0.2f);
            level.Free();
        }

        ambushed.ShouldBeGreaterThan(0);
        molten.ShouldBeGreaterThan(0);
        vents.ShouldBeGreaterThan(0);
    }

    /// <summary>Its ground holds a body up as the areas' own does, planks included.</summary>
    [Test]
    public async Task BearsWeight()
    {
        Level level = Build(network.Roads[1], "weight");
        TestScene.AddChild(level);
        TileMapLayer terrain = level.GetNode<TileMapLayer>("Terrain");
        await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);

        Vector2I ledge = terrain.GetUsedCells().First(cell => terrain.GetCellAtlasCoords(cell).Y == 4);
        TileData plank = terrain.GetCellTileData(ledge);
        TileData ground = terrain.GetCellTileData(terrain.GetUsedCells().First(cell => cell.X == 1 && cell.Y == 12));

        (plank.GetCollisionPolygonsCount(0), plank.IsCollisionPolygonOneWay(0, 0)).ShouldBe((1, true));
        ground.GetCollisionPolygonsCount(0).ShouldBe(1);
        PhysicsPointQueryParameters2D under = new() { Position = new Vector2(48, 390) };
        level.GetWorld2D().DirectSpaceState.IntersectPoint(under).ShouldNotBeEmpty();
        level.Free();
    }

    private Level Scene(Location area)
        => GD.Load<PackedScene>($"res://Scenes/{(area == Location.Village ? "Level" : area.ToString())}.tscn").Instantiate<Level>();

    private Level Build(Road road, string world)
    {
        Level west = Scene(road.West);
        Level east = Scene(road.East);
        Level built = builder.Build(road, west, east, world);
        west.Free();
        east.Free();
        return built;
    }
}
