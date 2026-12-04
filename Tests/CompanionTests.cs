namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Another player as drawn from their reports.</summary>
internal sealed class CompanionTests(Node testScene) : TestClass(testScene)
{
    private readonly List<BowShot> shots = [];
    private readonly List<Appearance> worn = [];
    private Companion companion = null!;

    /// <summary>Makes a companion whose art is mocked.</summary>
    [Setup]
    public void Create()
    {
        worn.Clear();
        Mock<IOutfitter> outfitter = new Mock<IOutfitter>();
        outfitter.Setup(o => o.Dress(The<Appearance>.IsAnyValue, The<CancellationToken>.IsAnyValue))
            .Returns<Appearance, CancellationToken>((appearance, _) =>
            {
                worn.Add(appearance);
                return Task.FromResult<Texture2D>(new PlaceholderTexture2D { ResourceName = "Standing", Size = new Vector2(768, 768) });
            });
        shots.Clear();
        Mock<IArcher> archer = new Mock<IArcher>();
        archer.Setup(a => a.Picture(The<BowShot>.IsAnyValue)).Returns<BowShot>(shot =>
        {
            shots.Add(shot);
            return new PlaceholderTexture2D();
        });
        outfitter.Setup(o => o.Arm(The<Appearance>.IsAnyValue, The<CancellationToken>.IsAnyValue))
            .Returns(Task.FromResult<IArcher?>(archer.Object));
        outfitter.Setup(o => o.DressRider(The<Appearance>.IsAnyValue, The<CancellationToken>.IsAnyValue))
            .Returns(Task.FromResult<Texture2D>(new PlaceholderTexture2D { ResourceName = "Seated", Size = new Vector2(768, 768) }));
        companion = new Companion { Player = 2, Outfitter = outfitter.Object, MountArt = kind => new PlaceholderTexture2D { ResourceName = kind.ToString(), Size = new Vector2(768, 512) } };
        TestScene.AddChild(companion);
    }

    /// <summary>Removes it.</summary>
    [Cleanup]
    public void Remove() => companion.Free();

    /// <summary>Nothing is known or drawn before the first report.</summary>
    [Test]
    public void WaitsForAReport()
    {
        companion.Visible.ShouldBeFalse();
        (companion.Location, companion.Describe(), companion.Title).ShouldBe((null, null, "Player 2"));
        new Companion { Player = 1 }.Title.ShouldBe("Host");
    }

    /// <summary>A report places, poses and dresses them, with the weapon they show in hand.</summary>
    [Test]
    public void FollowsReports()
    {
        companion.Appearance = new Appearance { Hat = Hat.Crown };

        companion.Apply(Report(100));
        companion.Apply(Report(100));

        companion.Position.ShouldBe(new Vector2(100, 358));
        companion.Location.ShouldBe(Location.Wilds);
        worn.ShouldHaveSingleItem().ShouldBe(new Appearance { Hat = Hat.Crown, Weapon = Weapon.Bow });
        Sprite2D sprite = companion.GetNode<Sprite2D>("Sprite");
        (sprite.Frame, sprite.FlipH, sprite.Texture!.ResourceName).ShouldBe((PlayerSheet.Facing(3, false), true, "Standing"));

        PlayerUpdate mounted = Report(500);
        mounted.Mounted = true;
        mounted.Mount = (int)MountKind.Wolf;
        mounted.Away = true;
        companion.Apply(mounted);

        companion.Position.X.ShouldBe(500);
        sprite.Texture!.ResourceName.ShouldBe("Seated");
        Sprite2D steed = companion.GetNode<Sprite2D>("Mount");
        (steed.Visible, steed.Texture!.ResourceName).ShouldBe((true, "Wolf"));
        companion.Modulate.A.ShouldBeLessThan(1);
    }

    /// <summary>Their bow is drawn pointing where they say it does, and their figure returns once it is loosed.</summary>
    [Test]
    public void AimsAsTheySay()
    {
        PlayerUpdate aiming = Report(100);
        aiming.Aiming = true;
        aiming.Aim = 35;
        aiming.Draw = 2;

        companion.Apply(aiming);
        companion.Apply(aiming);

        (companion.GetNode<Sprite2D>("Sprite").Visible, companion.GetNode<ArcherSprite>("Aiming").Visible).ShouldBe((false, true));
        shots[^1].ShouldBe(new BowShot(35, 2, false));

        companion.Apply(Report(100));
        (companion.GetNode<Sprite2D>("Sprite").Visible, companion.GetNode<ArcherSprite>("Aiming").Visible).ShouldBe((true, false));
    }

    /// <summary>The weapon shown is the one they say they show, which lags behind the one equipped while they change over.</summary>
    [Test]
    public void ShowsTheWeaponTheyShow()
    {
        PlayerUpdate changing = Report(100);
        changing.Style = (int)PlayStyle.Mage;
        changing.Weapon = (int)Weapon.Staff;

        companion.Apply(changing);

        worn.ShouldHaveSingleItem().Weapon.ShouldBe(Weapon.Bow);
        companion.Describe()!.Style.ShouldBe(PlayStyle.Mage);
    }

    /// <summary>Their traits arrive with them, for what is resolved here.</summary>
    [Test]
    public void BringsTheirTraits()
    {
        PlayerUpdate trained = Report(100);
        trained.Traits = TraitSet.Of(Trait.Wildfire, Trait.Paragon).Bits;

        companion.Apply(trained);

        companion.Describe()!.Traits.ShouldBe(TraitSet.Of(Trait.Wildfire, Trait.Paragon));
    }

    /// <summary>Between reports they carry on the way they were going, and no further than a moment.</summary>
    [Test]
    public void CarriesOnBetweenReports()
    {
        PlayerUpdate walking = Report(100);
        walking.VelocityX = 100;
        companion.Apply(walking);

        for (int i = 0; i < 120; i++)
        {
            companion._PhysicsProcess(1.0 / 60);
        }

        companion.Position.X.ShouldBe(110, 0.5);
    }

    /// <summary>The fight sees them as reported, with nothing beyond what the game could produce.</summary>
    [Test]
    public void DescribesThemToTheFight()
    {
        PlayerUpdate report = Report(100);
        report.Melee = 1000;
        report.BodyHeight = float.NaN;
        report.Weapon = 77;
        companion.Apply(report);

        Fighter fighter = companion.Describe()!;

        (fighter.Id, fighter.Style, fighter.Weapon, fighter.Melee).ShouldBe((2, PlayStyle.Ranger, Weapon.Sword, 5f));
        fighter.Body.ShouldBe(new Rect2(93, 358, 14, 0));
    }

    /// <summary>A report with anything impossible in it is ignored.</summary>
    [Test]
    public void IgnoresImpossibleReports()
    {
        PlayerUpdate lost = Report(float.PositiveInfinity);
        PlayerUpdate nowhere = Report(1);
        nowhere.Location = 99;
        PlayerUpdate unarmed = Report(1);
        unarmed.Worn = 99;

        companion.Apply(lost);
        companion.Apply(nowhere);
        companion.Apply(unarmed);

        companion.State.ShouldBeNull();
    }

    /// <summary>A look survives the trip, and unknown choices give way to the starting ones.</summary>
    [Test]
    public void CarriesALook()
    {
        Appearance chosen = new() { Body = BodyType.Feminine, Hat = Hat.Wizard, Hair = HairStyle.Bob, Outfit = Outfit.Robe, Weapon = Weapon.Axe };

        chosen.ToLook().ToAppearance().ShouldBe(chosen);
        (chosen with { Shield = Shield.Kite }).ToLook().ToAppearance().Shield.ShouldBe(Shield.Kite);
        new Look { Weapon = (int)Weapon.Halberd, Shield = (int)Shield.Kite }.ToAppearance().Shield.ShouldBe(Shield.None);
        new Look { Shield = 90 }.ToAppearance().Shield.ShouldBe(Shield.None);
        new Look { Hat = 500, Skin = -1 }.ToAppearance().Hat.ShouldBe(new Appearance().Hat);
        new Look { Body = 7 }.ToAppearance().Body.ShouldBe(BodyType.Masculine);
        new Look { Outfit = (int)Outfit.Dress }.ToAppearance().Outfit.ShouldBe(Outfit.Tunic);
        new Look { Body = (int)BodyType.Feminine, Outfit = (int)Outfit.Dress }.ToAppearance().Outfit.ShouldBe(Outfit.Dress);
    }

    private PlayerUpdate Report(float x)
        => new()
        {
            Location = (int)Location.Wilds,
            X = x,
            Y = 358,
            Style = (int)PlayStyle.Ranger,
            Worn = (int)Weapon.Bow,
            Weapon = (int)Weapon.Bow,
            Frame = 3,
            BodyWidth = 14,
            BodyHeight = 42,
        };
}
