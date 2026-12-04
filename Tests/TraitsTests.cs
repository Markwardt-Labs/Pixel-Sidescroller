namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the trait trees: what can be trained and given up, what is kept and what it adds to.</summary>
internal sealed class TraitsTests(Node testScene) : TestClass(testScene)
{
    private Satchel satchel = null!;
    private Traits traits = null!;

    /// <summary>Starts with every trait discovered and nothing trained.</summary>
    [Setup]
    public void Start()
    {
        satchel = new Satchel();
        traits = new Traits(satchel, new Progression(satchel));
        foreach (Trait trait in Enum.GetValues<Trait>())
        {
            traits.Learn(trait);
        }
    }

    /// <summary>A trait must be discovered to be trained, and stays discovered from then on.</summary>
    [Test]
    public void TrainsOnlyWhatIsDiscovered()
    {
        satchel.Restore(new SatchelState { Experience = 1_000_000 });
        (traits.Known(Trait.Vigor), traits.CanTrain(Trait.Vigor), traits.Train(Trait.Vigor)).ShouldBe((false, false, false));

        traits.Learn(Trait.Vigor).ShouldBeTrue();
        traits.Learn(Trait.Vigor).ShouldBeFalse();
        traits.Train(Trait.Vigor).ShouldBeTrue();
        traits.Untrain(Trait.Vigor).ShouldBeTrue();
        traits.Known(Trait.Vigor).ShouldBeTrue();

        Satchel other = new();
        other.Restore(satchel.Snapshot());
        Traits restored = new(other, new Progression(other));
        Enum.GetValues<Trait>().Where(restored.Known).ShouldBe([Trait.Vigor]);
    }

    /// <summary>What a save has trained counts as discovered, even from before discovery was kept.</summary>
    [Test]
    public void KnowsWhatWasTrainedBefore()
    {
        satchel.Restore(new SatchelState { Experience = 1_000_000, Traits = ["Vigor", "Warding"] });
        Enum.GetValues<Trait>().Where(traits.Known).ShouldBe([Trait.Vigor, Trait.Warding]);

        traits.Untrain(Trait.Vigor);

        Enum.GetValues<Trait>().Where(traits.Known).ShouldBe([Trait.Vigor, Trait.Warding]);
    }

    /// <summary>Every path is a root, two branches of two and a crown that needs both, ten points in all.</summary>
    [Test]
    public void GivesEveryPathATree()
    {
        Enum.GetValues<TraitPath>().SelectMany(traits.Of).ShouldBe(Enum.GetValues<Trait>());
        foreach (TraitPath path in Enum.GetValues<TraitPath>())
        {
            IReadOnlyList<Trait> tree = traits.Of(path);
            tree.Select(trait => traits.Info(trait).Path).ShouldAllBe(of => of == path);
            tree.Select(trait => traits.Info(trait).Tier).ShouldBe([1, 2, 3, 2, 3, 4]);
            tree.Select(trait => traits.Info(trait).Branch).ShouldBe([0, -1, -1, 1, 1, 0]);
            tree.Sum(trait => traits.Info(trait).Cost).ShouldBe(10);
            traits.Info(tree[0]).Requires.ShouldBeEmpty();
            traits.Info(tree[2]).Requires.ShouldBe([tree[1]]);
            traits.Info(tree[3]).Requires.ShouldBe([tree[0]]);
            traits.Info(tree[5]).Requires.ShouldBe([tree[2], tree[4]]);
        }

        Enum.GetValues<Trait>().Select(trait => traits.Info(trait).Name).ShouldBeUnique();
        Enum.GetValues<Trait>().ShouldAllBe(trait => traits.Info(trait).Description.Length > 0);
    }

    /// <summary>A trait needs the ones below it and the points it costs.</summary>
    [Test]
    public void TrainsUpTheTree()
    {
        traits.Train(Trait.HeavyHands).ShouldBeFalse();
        satchel.Train(60);
        traits.Points.ShouldBe(2);
        traits.CanTrain(Trait.ShieldArm).ShouldBeFalse();

        traits.Train(Trait.HeavyHands).ShouldBeTrue();
        traits.Train(Trait.HeavyHands).ShouldBeFalse();
        traits.Train(Trait.ShieldArm).ShouldBeTrue();

        traits.Points.ShouldBe(0);
        traits.CanTrain(Trait.Sunder).ShouldBeFalse();
        satchel.Train(1_000_000);
        traits.Train(Trait.LastStand).ShouldBeFalse();
        foreach (Trait trait in traits.Of(TraitPath.Warrior).Skip(2))
        {
            traits.Train(trait).ShouldBeTrue();
        }

        traits.Points.ShouldBe(12);
        traits.Trained(Trait.LastStand).ShouldBeTrue();
    }

    /// <summary>Giving a trait up takes what stands on it along, and returns all their points.</summary>
    [Test]
    public void UntrainsWithWhatStandsOnIt()
    {
        satchel.Train(1_000_000);
        Fill(TraitPath.Mage);
        traits.Untrain(Trait.Vigor).ShouldBeFalse();

        traits.Dependents(Trait.Wildfire).ShouldBe([Trait.ChainLightning, Trait.ManaWard]);
        traits.Dependents(Trait.ArcaneStudy).Count.ShouldBe(5);
        traits.Dependents(Trait.ManaWard).ShouldBeEmpty();
        traits.Untrain(Trait.Wildfire).ShouldBeTrue();

        traits.Of(TraitPath.Mage).Where(traits.Trained).ShouldBe([Trait.ArcaneStudy, Trait.ClearMind, Trait.DeepWinter]);
        traits.Points.ShouldBe(18);
        traits.Untrain(Trait.ArcaneStudy).ShouldBeTrue();
        traits.Points.ShouldBe(22);
    }

    /// <summary>The points of the highest level fill two paths and a little more.</summary>
    [Test]
    public void CannotHaveEverything()
    {
        satchel.Train(1_000_000);
        Fill(TraitPath.Warrior);
        Fill(TraitPath.Wayfarer);

        traits.Train(Trait.Horsemanship).ShouldBeTrue();
        traits.Train(Trait.LongWind).ShouldBeTrue();
        traits.CanTrain(Trait.ThunderCharge).ShouldBeFalse();
        traits.Points.ShouldBe(0);
    }

    /// <summary>What is trained is part of what the satchel saves.</summary>
    [Test]
    public void SurvivesSaving()
    {
        satchel.Train(200);
        traits.Train(Trait.Vigor);
        traits.Train(Trait.Fortune);
        Satchel other = new();

        other.Restore(satchel.Snapshot());

        Traits restored = new(other, new Progression(other));
        (restored.Trained(Trait.Vigor), restored.Trained(Trait.Fortune), restored.Points).ShouldBe((true, true, 2));
    }

    /// <summary>A saved file cannot name its way past the tree or the points.</summary>
    [Test]
    public void IgnoresWhatASaveCannotHave()
    {
        satchel.Restore(new SatchelState { Experience = 60, Traits = ["Nonsense", "999", "LastStand", "Vigor", "Vigor", "Warding", "Fortune"] });

        Enum.GetValues<Trait>().Where(traits.Trained).ShouldBe([Trait.Vigor, Trait.Warding]);
        traits.Points.ShouldBe(0);
    }

    /// <summary>A fighting path counts only in its own way of fighting; the rider's and wayfarer's always.</summary>
    [Test]
    public void CountsAPathWhenItShould()
    {
        satchel.Train(1_000_000);
        traits.Train(Trait.HeavyHands);
        traits.Train(Trait.ArcaneStudy);
        traits.Train(Trait.SteadyAim);
        traits.Train(Trait.Horsemanship);
        traits.Train(Trait.Vigor);

        TraitSet warrior = traits.Active(PlayStyle.Warrior);
        (warrior.Has(Trait.HeavyHands), warrior.Has(Trait.ArcaneStudy), warrior.Has(Trait.Horsemanship), warrior.Has(Trait.Vigor)).ShouldBe((true, false, true, true));
        traits.Active(PlayStyle.Mage).Has(Trait.ArcaneStudy).ShouldBeTrue();
        traits.Active(PlayStyle.Rogue).ShouldBe(TraitSet.Of(Trait.Horsemanship, Trait.Vigor));
        traits.Enhance(Boons.None, PlayStyle.Warrior).Melee.ShouldBe(1.1f, 0.001f);
        traits.Enhance(Boons.None, PlayStyle.Mage).Melee.ShouldBe(1);
        traits.Enhance(Boons.None, PlayStyle.Mage).Spells.ShouldBe(1.1f, 0.001f);
        traits.Enhance(Boons.None, PlayStyle.Ranger).Arrows.ShouldBe(1.1f, 0.001f);
        traits.Enhance(Boons.None, PlayStyle.Rogue).Traits.ShouldBe(traits.Active(PlayStyle.Rogue));
    }

    /// <summary>The rider and the wayfarer add what they promise, on top of gear.</summary>
    [Test]
    public void AddsWhatItPromises()
    {
        ItemInfo item = new() { Name = "A", Description = string.Empty, Icon = 0, Amount = 50, Seconds = 20 };
        (traits.Vigor, traits.Haste, traits.Fortunate(10), traits.Brewed(item).Amount).ShouldBe((0, 1, 10, 50));
        satchel.Train(1_000_000);
        Fill(TraitPath.Wayfarer);
        Fill(TraitPath.Rider);

        (traits.Vigor, traits.Haste, traits.Fortunate(10)).ShouldBe((40, 1.3f, 15));
        traits.Brewed(item).Amount.ShouldBe(70, 0.001f);
        traits.Brewed(item).Seconds.ShouldBe(28, 0.001);
        Boons boons = traits.Enhance(new Boons { Melee = 2, Taken = 0.5f, MountTaken = 0.5f }, PlayStyle.Warrior);
        boons.Melee.ShouldBe(2.2f, 0.001f);
        boons.Spells.ShouldBe(1.1f, 0.001f);
        boons.Taken.ShouldBe(0.45f, 0.001f);
        boons.MountTaken.ShouldBe(0.34f, 0.001f);
    }

    private void Fill(TraitPath path)
    {
        foreach (Trait trait in traits.Of(path))
        {
            traits.Train(trait).ShouldBeTrue();
        }
    }
}
