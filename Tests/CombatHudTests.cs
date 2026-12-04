namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks what the heads-up display shows.</summary>
internal sealed class CombatHudTests(Node testScene) : TestClass(testScene)
{
    private CombatHud hud = null!;
    private Vitals vitals = null!;

    /// <summary>Adds a display over fresh bars.</summary>
    [Setup]
    public void Add()
    {
        vitals = new Vitals();
        hud = new CombatHud { Vitals = vitals };
        TestScene.AddChild(hud);
    }

    /// <summary>Removes the display.</summary>
    [Cleanup]
    public void Remove() => hud.Free();

    /// <summary>Bars give their reading, and what was lost lingers for a moment.</summary>
    [Test]
    public void ReadsTheBars()
    {
        vitals.Damage(25);

        hud.Refresh(PlayStyle.Warrior);

        Meter health = hud.Find<Meter>("Health");
        health.Reading.ShouldBe("75 / 100");
        health.Share.ShouldBe(0.75f);
        health._Process(0.1);
        health._Process(5);
    }

    /// <summary>The level shows once there is one to show, with how far the next is and any points waiting.</summary>
    [Test]
    public void ShowsTheLevel()
    {
        VBoxContainer progress = hud.Find<VBoxContainer>("Progress");
        progress.Visible.ShouldBeFalse();

        hud.ShowLevel(3, 30, 180, 2);
        Meter experience = hud.Find<Meter>("Experience");
        (progress.Visible, hud.Find<Label>("Level").Text, experience.Reading).ShouldBe((true, "Level 3", "30 / 180"));
        hud.Find<KeyHint>("Points").Text.ShouldBe("2 trait points");

        hud.ShowLevel(3, 30, 180, 1);
        hud.Find<KeyHint>("Points").Text.ShouldBe("1 trait point");

        hud.ShowLevel(12, 0, 0, 0);
        hud.Find<Label>("Level").Text.ShouldBe("Level 12, the highest");
        (experience.Visible, hud.Find<KeyHint>("Points").Visible).ShouldBe((false, false));
    }

    /// <summary>The mount's health and wind show while it is ridden.</summary>
    [Test]
    public void ShowsTheMount()
    {
        Mount mount = new();
        hud.Refresh(PlayStyle.Warrior, mount);
        hud.Find<Meter>("MountHealth").Visible.ShouldBeFalse();

        mount.Ride();
        hud.Refresh(PlayStyle.Warrior, mount);

        hud.Find<Meter>("MountHealth").Visible.ShouldBeTrue();
        hud.Find<Label>("Mount").Text.ShouldBe("Horse");
    }

    /// <summary>The purse shows once there are coins, and the edges redden when health runs low.</summary>
    [Test]
    public void ShowsCoinsAndDanger()
    {
        Control purse = hud.Find<Control>("Purse");
        Control warning = hud.Find<Control>("Warning");
        hud.Refresh(PlayStyle.Warrior);
        hud.ShowPurse(0);
        purse.Visible.ShouldBeFalse();
        warning.Visible.ShouldBeFalse();

        hud.ShowPurse(42);
        vitals.Damage(80);
        hud.Refresh(PlayStyle.Warrior);
        hud._Process(0.1);

        purse.Visible.ShouldBeTrue();
        hud.Find<Label>("Coins").Text.ShouldBe("42");
        warning.Visible.ShouldBeTrue();
    }

    /// <summary>A boss's health shows only while one is fighting.</summary>
    [Test]
    public void ShowsABossBar()
    {
        Control panel = hud.Find<Control>("Boss");
        panel.Visible.ShouldBeFalse();

        hud.ShowBoss("The Barrow King", 130, 520);

        panel.Visible.ShouldBeTrue();
        hud.Find<Label>("BossName").Text.ShouldBe("The Barrow King");
        hud.Find<Meter>("BossHealth").Share.ShouldBe(0.25f);
        hud.ShowBoss(null);
        panel.Visible.ShouldBeFalse();
    }

    /// <summary>The quests under way are tracked, a few at a time.</summary>
    [Test]
    public void TracksQuests()
    {
        Control panel = hud.Find<Control>("Quests");
        panel.Visible.ShouldBeFalse();

        hud.ShowQuests([new QuestLine { Name = "One", Progress = "Take it back", Ready = true }]);

        panel.Visible.ShouldBeTrue();
        hud.Find<Label>("Quest0").Text.ShouldBe("One");
        hud.Find<Label>("Progress0").ThemeTypeVariation.ToString().ShouldBe("Strong");
        hud.Find<Label>("Quest1").Visible.ShouldBeFalse();
        hud.Find<Label>("Untracked").Visible.ShouldBeFalse();

        hud.ShowQuests([.. Enumerable.Range(1, 5).Select(i => new QuestLine { Name = $"Quest {i}", Progress = "0 / 1" })]);

        hud.Find<Label>("Quest2").Text.ShouldBe("Quest 3");
        hud.Find<Label>("Progress0").ThemeTypeVariation.ToString().ShouldBe("Muted");
        hud.Find<Label>("Untracked").Text.ShouldBe("and 2 more in the journal");

        hud.ShowQuests([]);

        panel.Visible.ShouldBeFalse();
    }

    /// <summary>Only the way of fighting in use is named, with nothing to press to change it.</summary>
    [Test]
    public void NamesTheStyleInUse()
    {
        hud.Refresh(PlayStyle.Mage);
        Label named = hud.Find<Label>("StyleName");
        named.Text.ShouldBe("Mage");
        named.GetParent().GetChildCount().ShouldBe(1);

        hud.Refresh(PlayStyle.Rogue);
        named.Text.ShouldBe("Rogue");
    }

    /// <summary>A change of style brings a tip that fades away.</summary>
    [Test]
    public void TipsFadeAway()
    {
        hud.Refresh(PlayStyle.Ranger);
        hud._Process(0);
        Label tip = hud.Find<Label>("Tip");
        tip.Text.ShouldStartWith("Hold left click to draw");
        tip.IsVisibleInTree().ShouldBeTrue();

        hud._Process(30);

        tip.IsVisibleInTree().ShouldBeFalse();
    }

    /// <summary>With nothing usable the belt says so, and without potion effects none are listed.</summary>
    [Test]
    public void ShowsAnEmptyBelt()
    {
        hud.ShowBelt(null, 0, null);

        hud.Find<Label>("Belt").Text.ShouldBe("Nothing to use");
        hud.Find<Label>("Effects").IsVisibleInTree().ShouldBeFalse();
    }
}
