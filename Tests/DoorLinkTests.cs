namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks that every door in a hand-made scene arrives at a door that exists and leads back.</summary>
internal sealed class DoorLinkTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Every door names a door that exists at its far end, and a door to another scene is answered by one back (a slide within a scene is one way).</summary>
    [Test]
    public void ArrivesAtADoorThatLeadsBack()
    {
        AreaNetwork network = new();
        int checkedDoors = 0;
        foreach (Location place in Enum.GetValues<Location>().Where(place => Exists(place) && network.RoadAt(place) is null))
        {
            Level level = Load(place);
            foreach (Door door in level.Doors.Where(door => Exists(door.Destination)))
            {
                string where = $"{place} {door.Name}";
                Level target = Load(door.Destination);
                target.GetNodeOrNull<Door>($"Doors/{door.DestinationDoor}").ShouldNotBeNull(where);
                if (door.Destination != place)
                {
                    target.Door(door.DestinationDoor).Destination.ShouldBe(place, where);
                }

                target.Free();
                checkedDoors++;
            }

            level.Free();
        }

        checkedDoors.ShouldBeGreaterThan(30);
    }

    private bool Exists(Location place)
        => ResourceLoader.Exists($"res://Scenes/{SceneName(place)}.tscn");

    private string SceneName(Location place)
        => place == Location.Village ? "Level" : place.ToString();

    private Level Load(Location place)
        => GD.Load<PackedScene>($"res://Scenes/{SceneName(place)}.tscn").Instantiate<Level>();
}
