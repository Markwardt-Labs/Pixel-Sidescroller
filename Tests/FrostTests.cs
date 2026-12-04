namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the cold, the ice, the rotten ledges and the creatures of Frostfell, apart from any level.</summary>
internal sealed class FrostTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Calm cold takes its time, and storm, night and wool each change how long.</summary>
    [Test]
    public void FreezesFasterInStormAndDark()
    {
        Chilled(new Climate(true), 37.5).ShouldBe(0.5f, 0.001f);
        Chilled(new Climate(true, Storm: 1), 37.5).ShouldBe(1, 0.001f);
        Chilled(new Climate(true, Night: 1), 25).ShouldBe(0.5f, 0.001f);
        Chilled(new Climate(true, Insulation: 0.5f), 37.5).ShouldBe(0.25f, 0.001f);
        Chilled(new Climate(false), 75).ShouldBe(0);
    }

    /// <summary>A fire, a mild place or the Winter Heart thaws quickly, and a warming draught slowly.</summary>
    [Test]
    public void ThawsByFireAndMoreSlowlyOnADraught()
    {
        foreach (Climate warm in new Climate[] { new(true, ByFire: true), new(false), new(true, Warded: true) })
        {
            Exposure cold = Frozen();
            cold.Step(warm, 2);
            cold.Chill.ShouldBe(0.5f, 0.001f);
        }

        Exposure warmed = Frozen();
        warmed.Step(new Climate(true, Warmed: true), 3);
        warmed.Chill.ShouldBe(0.75f, 0.001f);
    }

    /// <summary>Once frostbitten the player stays so until warmed through a good way.</summary>
    [Test]
    public void StaysFrostbittenUntilWellThawed()
    {
        Exposure cold = Frozen();
        cold.Frostbitten.ShouldBeTrue();

        cold.Step(new Climate(false), 0.8);
        cold.Frostbitten.ShouldBeTrue();
        cold.Step(new Climate(false), 0.4);
        cold.Frostbitten.ShouldBeFalse();

        cold.Reset();
        (cold.Chill, cold.Frostbitten).ShouldBe((0, false));
    }

    /// <summary>A snowball chills at once, less through a draught and wool, and not at all through the charm.</summary>
    [Test]
    public void ChillsAtOnceFromASnowball()
    {
        foreach ((Climate around, float expected) in new (Climate, float)[]
        {
            (new Climate(true), 0.2f),
            (new Climate(true, Warmed: true), 0.1f),
            (new Climate(true, Insulation: 0.5f), 0.1f),
            (new Climate(true, Warded: true), 0),
        })
        {
            Exposure cold = new();
            cold.Step(around, 0);
            cold.Numb(0.2f);
            cold.Chill.ShouldBe(expected, 0.001f);
        }
    }

    /// <summary>A ledge holds a moment, falls, and forms again only once nothing is in the way.</summary>
    [Test]
    public void CrumblesAndFormsAgain()
    {
        Crumble ledge = new() { Position = new Vector2(100, 358) };
        TestScene.AddChild(ledge);
        ledge.Bears(new Vector2(130, 358)).ShouldBeTrue();
        ledge.Bears(new Vector2(145, 358)).ShouldBeFalse();
        ledge.Bears(new Vector2(100, 340)).ShouldBeFalse();
        ledge.Advance(10).ShouldBeFalse();

        ledge.Tread().ShouldBeTrue();
        ledge.Tread().ShouldBeFalse();
        ledge.Advance(0.5).ShouldBeFalse();
        ledge.State.ShouldBe(CrumbleState.Cracking);
        ledge.Advance(0.2).ShouldBeTrue();
        (ledge.State, ledge.Bears(ledge.Position)).ShouldBe((CrumbleState.Fallen, false));

        ledge.Advance(5, true);
        ledge.State.ShouldBe(CrumbleState.Fallen);
        ledge.Advance(0.1);
        ledge.State.ShouldBe(CrumbleState.Whole);

        ledge.Tread();
        ledge.Restore();
        ledge.State.ShouldBe(CrumbleState.Whole);
        ledge.Free();
    }

    /// <summary>Ice lies from where it is placed to its width, and only underfoot.</summary>
    [Test]
    public void CoversOnlyWhatStandsOnTheIce()
    {
        IcePatch patch = new() { Position = new Vector2(100, 358), Width = 64 };

        patch.Covers(new Vector2(100, 358)).ShouldBeTrue();
        patch.Covers(new Vector2(164, 355)).ShouldBeTrue();
        patch.Covers(new Vector2(99, 358)).ShouldBeFalse();
        patch.Covers(new Vector2(130, 330)).ShouldBeFalse();
        patch.Free();
    }

    /// <summary>What was born in the cold is seared by fire, shrugs off frost and cannot be frozen.</summary>
    [Test]
    public void BurnsWhatWasBornInTheCold()
    {
        foreach (EnemyKind kind in new[] { EnemyKind.FrostWolf, EnemyKind.Imp, EnemyKind.Troll })
        {
            EnemyBrain brain = Brain(kind);
            brain.Ignite(0);
            brain.Meet(new Hit(10, HitKind.Fire, 0)).Damage.ShouldBeGreaterThanOrEqualTo(15, kind.ToString());

            for (int i = 0; i < 5; i++)
            {
                brain.Chill().ShouldBeFalse();
            }

            (brain.Alight, brain.Chilled, brain.State == EnemyState.Frozen).ShouldBe((false, false, false), kind.ToString());
        }

        Brain(EnemyKind.Imp).Meet(new Hit(10, HitKind.Frost, 0)).Damage.ShouldBe(4, 0.001f);
    }

    /// <summary>The troll's ice turns blades until fire strips it, and frost or time puts it back.</summary>
    [Test]
    public void ArmorsTheTrollInIceUntilItIsMelted()
    {
        EnemyBrain troll = Brain(EnemyKind.Troll);
        Hit light = new(20, HitKind.Light, 0, 5);

        Hit turned = troll.Meet(light);
        (turned.Glanced, turned.Damage, turned.Knockback).ShouldBe((true, 7, 0));
        troll.Meet(new Hit(20, HitKind.Heavy, 0)).Glanced.ShouldBeFalse();
        troll.Meet(light with { Coating = Coating.Cinder }).Glanced.ShouldBeFalse();

        troll.Ignite(0);
        troll.Bared.ShouldBeTrue();
        Hit bit = troll.Meet(light);
        (bit.Glanced, bit.Damage).ShouldBe((false, 30));

        troll.Chill();
        troll.Bared.ShouldBeFalse();
        troll.Meet(light).Glanced.ShouldBeTrue();

        troll.Ignite(0);
        for (int i = 0; i < 60 * 9; i++)
        {
            troll.Step(new EnemyView(5000, 0, 0), 1.0 / 60);
        }

        troll.Bared.ShouldBeFalse();
    }

    /// <summary>A frost wolf runs on its fifth row, crouches, and carries its bite across the gap in one leap.</summary>
    [Test]
    public void PouncesFromAWayOff()
    {
        EnemyBrain wolf = Brain(EnemyKind.FrostWolf, 100);
        float quarry = 205;
        wolf.Rouse(quarry);
        List<EnemyStep> steps = [];
        for (int i = 0; i < 240 && !steps.Any(step => step.Strikes); i++)
        {
            steps.Add(wolf.Step(new EnemyView(quarry, 0, 5), 1.0 / 60));
        }

        EnemyStep bite = steps[^1];
        bite.Strikes.ShouldBeTrue();
        bite.Row.ShouldBe(2);
        bite.Column.ShouldBeInRange(1, 3);
        Math.Abs(quarry - bite.X).ShouldBeLessThan(60);
        steps.ShouldContain(step => step.Row == 2 && step.Column == 0);

        EnemyBrain far = Brain(EnemyKind.FrostWolf, 100);
        far.Rouse(400);
        List<int> rows = [.. Enumerable.Range(0, 90).Select(_ => far.Step(new EnemyView(400, 0, 5), 1.0 / 60).Row)];
        rows.ShouldContain(4);
        rows.ShouldNotContain(1);
    }

    /// <summary>Ice water gives up its own fish.</summary>
    [Test]
    public void CatchesCharThroughTheIce()
    {
        double roll = 0;
        Angler angler = new() { Roll = () => roll };
        List<string> caught = [];
        for (int i = 0; i < 100; i++)
        {
            roll = 0;
            angler.Cast(Waters.Ice, false);
            while (angler.State != AnglerState.Bite)
            {
                angler.Step(0.1, false);
            }

            roll = i / 100.0;
            caught.Add(angler.Step(0.01, true).Item!);
        }

        caught.Distinct().Order().ShouldBe(["boot", "char", "minnow"]);
        caught.Count(item => item == "char").ShouldBeGreaterThan(50);
    }

    /// <summary>The Winter Heart keeps its wearer's feet, and wool in the lining slows the cold.</summary>
    [Test]
    public async Task WardsOffTheColdWithCharmAndLining()
    {
        Satchel satchel = new();
        Charms charms = new(satchel, new Progression(satchel));
        charms.Enhance(new Boons(), 1).SureFooted.ShouldBeFalse();
        charms.Grant(Charm.Winter);
        charms.Enhance(new Boons(), 1).SureFooted.ShouldBeTrue();
        charms.Info(Charm.Winter).Price.ShouldBe(0);

        Workshop workshop = new(satchel, new Buffs()) { Book = await Books.Load() };
        workshop.Boons.Insulation.ShouldBe(0);
        satchel.Add("pelt", 2);
        satchel.Add("leather", 1);
        workshop.Forge(workshop.Book.Upgrades.Single(upgrade => upgrade.Id == "lining")).ShouldBeTrue();
        workshop.Boons.Insulation.ShouldBe(0.2f, 0.001f);
    }

    /// <summary>Snow falls as thick as it is told to, drifts down, and stays whole in the view.</summary>
    [Test]
    public void SnowsAsThickAsItsStrength()
    {
        Ambience snow = new() { Kind = AmbienceKind.Snow };
        snow.Count.ShouldBe(0);
        snow.Strength = 1;
        snow.Count.ShouldBeGreaterThan(150);

        Rect2 view = new(0, 0, 640, 360);
        Rect2 before = snow.Speck(3, 1, view);
        Rect2 after = snow.Speck(3, 1.1, view);

        after.Position.Y.ShouldBeGreaterThan(before.Position.Y);
        view.Grow(2).Encloses(after).ShouldBeTrue();
        snow.Free();
    }

    private Exposure Frozen()
    {
        Exposure cold = new();
        cold.Step(new Climate(true), 100);
        return cold;
    }

    private float Chilled(Climate climate, double seconds)
    {
        Exposure cold = new();
        cold.Step(climate, seconds);
        return cold.Chill;
    }

    // One standing at a spot and facing right, with room both ways.
    private EnemyBrain Brain(EnemyKind kind, float at = 100)
    {
        EnemyBrain brain = new();
        brain.Begin(kind, at, 0, 0, 600, true);
        return brain;
    }
}
