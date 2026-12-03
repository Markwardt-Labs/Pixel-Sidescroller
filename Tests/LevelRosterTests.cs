namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Who simulates which level.</summary>
internal sealed class LevelRosterTests(Node testScene) : TestClass(testScene)
{
    /// <summary>The first in a level owns it, and the next longest there takes over.</summary>
    [Test]
    public void HandsALevelToWhoeverHasBeenThereLongest()
    {
        LevelRoster roster = new();

        roster.Place(1, Location.Wilds).ShouldBeTrue();
        roster.Place(2, Location.Wilds);
        roster.Place(3, Location.Wilds);
        roster.Place(2, Location.Wilds).ShouldBeFalse();
        roster.Owners[Location.Wilds].ShouldBe(1);
        roster.In(Location.Wilds).ShouldBe([1, 2, 3]);

        roster.Place(1, Location.Village);

        roster.Owners[Location.Wilds].ShouldBe(2);
        roster.Owners[Location.Village].ShouldBe(1);
        (roster.Of(1), roster.Of(9)).ShouldBe((Location.Village, null));
    }

    /// <summary>A level everyone has left has no owner.</summary>
    [Test]
    public void ForgetsThoseWhoLeave()
    {
        LevelRoster roster = new();
        roster.Place(1, Location.Cave);
        roster.Place(2, Location.Cave);

        roster.Remove(1);
        roster.Owners[Location.Cave].ShouldBe(2);
        roster.Remove(2);
        roster.Owners.ShouldBeEmpty();
        roster.In(Location.Barrow).ShouldBeEmpty();

        roster.Place(1, Location.Cave);
        roster.Clear();
        roster.Of(1).ShouldBeNull();
    }
}
