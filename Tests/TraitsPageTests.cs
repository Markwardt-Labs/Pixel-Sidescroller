namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the traits tab's moving about, training and what it shows.</summary>
internal sealed class TraitsPageTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Traits traits = null!;
    private TraitsPage page = null!;
    private List<Sound> heard = null!;

    /// <summary>Shows the page to a ranger with every trait discovered and points to spend.</summary>
    [Setup]
    public void Show()
    {
        satchel = new Satchel();
        satchel.Train(1_000_000);
        traits = new Traits(satchel, new Progression(satchel));
        foreach (Trait trait in Enum.GetValues<Trait>())
        {
            traits.Learn(trait);
        }

        Sounds sounds = new();
        heard = [];
        sounds.Played += heard.Add;
        page = new TraitsPage { Traits = traits, Sounds = sounds };
        TestScene.AddChild(page);
        page.Present(PlayStyle.Ranger);
    }

    /// <summary>Removes the page.</summary>
    [Cleanup]
    public void Remove() => page.Free();

    /// <summary>The path first shown is that of the way of fighting, and afterwards the one last seen.</summary>
    [Test]
    public void RemembersThePathSeen()
    {
        (page.Path, page.Focus, page.Selected).ShouldBe((TraitPath.Ranger, TraitFocus.None, null));
        page.Change(1);
        page.Path.ShouldBe(TraitPath.Ranger);

        page.Enter().ShouldBeTrue();
        page.Enter().ShouldBeFalse();
        page.Change(-1);
        page.Change(-1);
        page.Change(-1);
        page.Path.ShouldBe(TraitPath.Wayfarer);

        page.Present(PlayStyle.Mage);
        (page.Path, page.Focus).ShouldBe((TraitPath.Wayfarer, TraitFocus.None));
        Find<Label>("TraitSubject").Text.ShouldBe("Wayfarer");
        Find<Label>("TraitStanding").Text.ShouldBeEmpty();
        Find<Button>("TraitAct").Visible.ShouldBeFalse();
    }

    /// <summary>Up climbs the tree from its root, either branch can be taken, and the top and bottom lead back out.</summary>
    [Test]
    public void ClimbsTheTree()
    {
        page.Move(-1);
        page.Focus.ShouldBe(TraitFocus.None);
        page.Move(1);
        page.Focus.ShouldBe(TraitFocus.Paths);
        page.Move(1);
        page.Selected.ShouldBe(Trait.SteadyAim);

        page.Move(-1);
        page.Selected.ShouldBe(Trait.QuickDraw);
        page.Change(1);
        page.Selected.ShouldBe(Trait.Fletcher);
        page.Move(-1);
        page.Selected.ShouldBe(Trait.WideFan);
        page.Move(-1);
        page.Selected.ShouldBe(Trait.ArrowStorm);
        page.Move(1);
        page.Selected.ShouldBe(Trait.WideFan);
        page.Change(-1);
        page.Selected.ShouldBe(Trait.PiercingArrows);
        page.Change(-1);
        page.Selected.ShouldBe(Trait.PiercingArrows);
        page.Move(1);
        page.Move(1);
        page.Selected.ShouldBe(Trait.SteadyAim);
        page.Change(1);
        page.Selected.ShouldBe(Trait.Fletcher);
        page.Move(1);
        page.Move(1);
        page.Focus.ShouldBe(TraitFocus.Paths);

        page.Move(1);
        for (int i = 0; i < 4; i++)
        {
            page.Move(-1);
        }

        page.Focus.ShouldBe(TraitFocus.Paths);
        page.Move(-1);
        page.Focus.ShouldBe(TraitFocus.None);
    }

    /// <summary>The selected trait is trained and given up, and the card says how it stands.</summary>
    [Test]
    public void TrainsAndUntrains()
    {
        page.Use();
        page.Use();
        page.Selected.ShouldBe(Trait.SteadyAim);
        Find<Label>("TraitStatus").Text.ShouldBeEmpty();
        Find<Label>("TraitStanding").Text.ShouldBe("Costs 1 point. Counts as a ranger.");

        heard.Clear();
        page.Use();

        traits.Trained(Trait.SteadyAim).ShouldBeTrue();
        heard.ShouldBe([Sound.MenuSelect]);
        Find<Button>("TraitAct").Text.ShouldBe("Untrain");
        Find<Button>("RangerPath").Text.ShouldBe("Ranger (1)");
        Find<Label>("TraitsHeader").Text.ShouldBe("21 trait points to spend.");
        page.Move(-1);
        page.Use();
        page.Move(1);
        Find<Label>("TraitAlong").Text.ShouldBe("Also gives up Quick Draw.");
        page.Use();
        traits.Points.ShouldBe(22);
    }

    /// <summary>A trait out of reach says why, and using it does nothing.</summary>
    [Test]
    public void SaysWhatIsLacking()
    {
        Press("Node5");
        page.Selected.ShouldBe(Trait.ArrowStorm);
        Find<Label>("TraitStatus").Text.ShouldBe("Locked");
        Find<Label>("TraitNeeds").Text.ShouldBe("Needs Piercing Arrows and Wide Fan");
        Find<Button>("TraitAct").Disabled.ShouldBeTrue();
        traits.Points.ShouldBe(22);

        satchel.Restore(new SatchelState { Learned = [.. Enum.GetNames<Trait>()] });
        Press("Node0");
        Find<Label>("TraitStatus").Text.ShouldBe("Not enough points");
        Find<Label>("TraitsHeader").Text.ShouldBe("No trait points to spend.");

        satchel.Train(60);
        page.Watch();
        Find<Label>("TraitStatus").Text.ShouldBeEmpty();
    }

    /// <summary>The mouse picks paths, and trains with a click on a trait or on the card.</summary>
    [Test]
    public void AnswersTheMouse()
    {
        Press("RiderPath");
        (page.Path, page.Focus).ShouldBe((TraitPath.Rider, TraitFocus.Paths));

        Press("Node0");
        traits.Trained(Trait.Horsemanship).ShouldBeTrue();
        Press("TraitAct");
        traits.Trained(Trait.Horsemanship).ShouldBeFalse();
        Find<Button>("Node3").EmitSignal(Control.SignalName.GuiInput, new InputEventMouseMotion());
        page.Selected.ShouldBe(Trait.SureSeat);
    }

    /// <summary>Only the paths and traits discovered are shown, and the keys move among them.</summary>
    [Test]
    public void ShowsOnlyWhatIsDiscovered()
    {
        satchel.Restore(new SatchelState { Experience = 1_000_000 });
        page.Present(PlayStyle.Ranger);
        (page.Stocked, page.Enter()).ShouldBe((false, false));
        page.Move(1);
        page.Focus.ShouldBe(TraitFocus.None);
        Find<Label>("TraitsEmpty").Visible.ShouldBeTrue();
        Enum.GetValues<TraitPath>().ShouldAllBe(path => !Find<Button>($"{path}Path").Visible);
        Enumerable.Range(0, 6).ShouldAllBe(node => !Find<Button>($"Node{node}").Visible);
        Find<Label>("TraitSubject").Visible.ShouldBeFalse();

        traits.Learn(Trait.ManaWard);
        traits.Learn(Trait.Horsemanship);
        page.Present(PlayStyle.Ranger);

        (page.Stocked, page.Path).ShouldBe((true, TraitPath.Mage));
        Find<Label>("TraitsEmpty").Visible.ShouldBeFalse();
        Enum.GetValues<TraitPath>().Where(path => Find<Button>($"{path}Path").Visible).ShouldBe([TraitPath.Mage, TraitPath.Rider]);
        Find<Button>("RiderPath").Position.X.ShouldBeLessThan(180);
        Enumerable.Range(0, 6).Where(node => Find<Button>($"Node{node}").Visible).ShouldBe([5]);
        page.Move(1);
        page.Move(1);
        page.Selected.ShouldBe(Trait.ManaWard);
        Find<Label>("TraitNeeds").Text.ShouldBe("Needs something not yet learned");
        page.Change(-1);
        page.Selected.ShouldBe(Trait.ManaWard);
        page.Move(-1);
        page.Focus.ShouldBe(TraitFocus.Paths);
        page.Change(1);
        page.Path.ShouldBe(TraitPath.Rider);
        page.Change(1);
        page.Path.ShouldBe(TraitPath.Mage);

        traits.Learn(Trait.Wildfire);
        traits.Learn(Trait.DeepWinter);
        traits.Learn(Trait.ChainLightning);
        page.Present(PlayStyle.Mage);
        page.Move(1);
        page.Move(1);
        page.Move(-1);
        page.Move(-1);
        page.Selected.ShouldBe(Trait.ManaWard);
        Find<Label>("TraitNeeds").Text.ShouldBe("Needs Chain Lightning and Deep Winter");
    }

    private T Find<T>(string name)
        where T : Node
        => (T)page.FindChild(name, true, false);

    private void Press(string name) => Find<Button>(name).EmitSignal(BaseButton.SignalName.Pressed);
}
