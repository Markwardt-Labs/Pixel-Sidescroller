namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks how layers are stacked and colored, using single-pixel stand-ins for the art.</summary>
internal sealed class HeroComposerTests(Node testScene) : TestClass(testScene)
{
    private readonly Palette palette = new();
    private readonly Appearance appearance = new() { OutfitColor = ClothColor.Blue };

    /// <summary>Marker pixels take the chosen color at their shade level.</summary>
    [Test]
    public void ColorsMarkerPixels()
    {
        PixelImage body = Sheet();
        Put(body, 0, 10, 20, Marker(2, 0));
        Put(body, 0, 11, 20, Marker(1, 2));
        Put(body, 0, 12, 20, Color.Color8(1, 2, 3));

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance, new HeroLayers { Body = body });

        Get(result, 0, 10, 20).ShouldBe(Rounded(palette.Shade(palette.Of(ClothColor.Blue), 0)));
        Get(result, 0, 11, 20).ShouldBe(Rounded(palette.Of(SkinTone.Fair)));
        Get(result, 0, 12, 20).ShouldBe(Color.Color8(1, 2, 3));
        Get(result, 0, 13, 20).A.ShouldBe(0);
    }

    /// <summary>Blush and lips are shades of whichever skin is chosen, each its own.</summary>
    [Test]
    public void FlushesTheChosenSkin()
    {
        PixelImage body = Sheet();
        Put(body, 0, 10, 20, Marker(6, 0));
        Put(body, 0, 11, 20, Marker(6, 1));

        foreach (SkinTone tone in Enum.GetValues<SkinTone>())
        {
            Color skin = palette.Of(tone);

            PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance with { Skin = tone }, new HeroLayers { Body = body });

            Get(result, 0, 10, 20).ShouldBe(Rounded(palette.Flush(skin, 0)), tone.ToString());
            Get(result, 0, 11, 20).ShouldBe(Rounded(palette.Flush(skin, 1)), tone.ToString());
            Get(result, 0, 10, 20).ShouldNotBe(Rounded(skin), tone.ToString());
            Get(result, 0, 11, 20).ShouldNotBe(Get(result, 0, 10, 20), tone.ToString());
        }
    }

    /// <summary>
    /// The weapon is held in front of the body with the fist over it. Facing left, where the far hand holds it, it passes
    /// behind the body while wound up; facing right the near hand holds it, in front.
    /// </summary>
    [Test]
    public void LayersTheWeaponAroundTheBody()
    {
        int windUp = (PlayerSheet.AttackRow * PlayerSheet.Columns) + 2;
        FrameAnchor idle = BodyAnchors.Tunic[0];
        FrameAnchor swing = BodyAnchors.Tunic[windUp];
        PixelImage body = Sheet();
        Put(body, 0, idle.HandX, idle.HandY, Marker(4, 2));
        Put(body, 0, idle.HandX + 1, idle.HandY, Color.Color8(9, 9, 9));
        Put(body, windUp, swing.HandX + 1, swing.HandY, Color.Color8(9, 9, 9));
        Color steel = Color.Color8(200, 200, 210);
        PixelImage weapon = Image(PlayerSheet.WeaponCell * PlayerSheet.Columns, PlayerSheet.WeaponCell * PlayerSheet.Rows);
        foreach (int frame in new[] { 0, windUp })
        {
            int x = ((frame % PlayerSheet.Columns) * PlayerSheet.WeaponCell) + PlayerSheet.WeaponGrip.X;
            int y = ((frame / PlayerSheet.Columns) * PlayerSheet.WeaponCell) + PlayerSheet.WeaponGrip.Y;
            Set(weapon, x, y, steel);
            Set(weapon, x + 1, y, steel);
        }

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance, new HeroLayers { Body = body, Weapon = weapon });

        foreach (bool right in new[] { true, false })
        {
            Get(result, PlayerSheet.Facing(0, right), idle.HandX, idle.HandY).ShouldBe(Rounded(palette.Of(SkinTone.Fair)));
            Get(result, PlayerSheet.Facing(0, right), idle.HandX + 1, idle.HandY).ShouldBe(steel);
        }

        Get(result, PlayerSheet.Facing(windUp, false), swing.HandX + 1, swing.HandY).ShouldBe(Color.Color8(9, 9, 9));
        Get(result, windUp, swing.HandX + 1, swing.HandY).ShouldBe(steel);
    }

    /// <summary>On the move facing left, the weapon, held by the far hand, passes behind the body.</summary>
    [Test]
    public void CarriesTheWeaponBehindTheBodyOnTheMove()
    {
        int run = PlayerSheet.RunRow * PlayerSheet.Columns;
        int sprint = PlayerSheet.SprintRow * PlayerSheet.Columns;
        Color cloth = Color.Color8(9, 9, 9);
        Color steel = Color.Color8(200, 200, 210);
        int[] frames = [.. Enumerable.Range(run, PlayerSheet.Columns), .. Enumerable.Range(sprint, PlayerSheet.Columns)];
        foreach (Weapon kind in new[] { Weapon.Sword, Weapon.Dagger, Weapon.Bow })
        {
            PixelImage body = Sheet();
            PixelImage weapon = Image(PlayerSheet.WeaponCell * PlayerSheet.Columns, PlayerSheet.WeaponCell * PlayerSheet.Rows);
            foreach (int frame in frames)
            {
                int pose = PlayerSheet.Plan(frame, kind, false).Pose;
                FrameAnchor anchor = BodyAnchors.Tunic[pose];
                Put(body, pose, anchor.HandX, anchor.HandY, cloth);
                int held = PlayerSheet.Plan(frame, kind, false).Held.ShouldNotBeNull();
                int x = ((held % PlayerSheet.Columns) * PlayerSheet.WeaponCell) + PlayerSheet.WeaponGrip.X;
                int y = ((held / PlayerSheet.Columns) * PlayerSheet.WeaponCell) + PlayerSheet.WeaponGrip.Y;
                Set(weapon, x, y, steel);
                Set(weapon, x + 1, y, steel);
            }

            PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance with { Weapon = kind }, new HeroLayers { Body = body, Weapon = weapon });

            foreach (int frame in frames)
            {
                FrameAnchor anchor = BodyAnchors.Tunic[PlayerSheet.Plan(frame, kind, false).Pose];
                int left = PlayerSheet.Facing(frame, false);
                Get(result, left, anchor.HandX, anchor.HandY).ShouldBe(cloth, $"{kind} frame {frame}");
                Get(result, left, anchor.HandX + 1, anchor.HandY).ShouldBe(steel, $"{kind} frame {frame}");
            }
        }
    }

    /// <summary>A hat hides the hair under it but not the hair hanging below.</summary>
    [Test]
    public void HidesHairUnderAHat()
    {
        FrameAnchor anchor = BodyAnchors.Tunic[0];
        PixelImage hair = Image(48, 48);
        Set(hair, 20, 14, Marker(5, 2));
        Set(hair, 20, 40, Marker(5, 2));
        int x = anchor.HeadX - PlayerSheet.PartAnchor.X + 20;
        int top = anchor.HeadY - PlayerSheet.PartAnchor.Y;
        HeroLayers layers = new() { Body = Sheet(), Hair = hair };

        PixelImage bare = new HeroComposer(palette, new BowSketch()).Compose(appearance, layers);
        PixelImage hatted = new HeroComposer(palette, new BowSketch()).Compose(appearance with { Hat = Hat.Helmet }, layers);

        Get(bare, 0, x, top + 14).A.ShouldBe(1);
        Get(hatted, 0, x, top + 14).A.ShouldBe(0);
        Get(hatted, 0, x, top + 40).A.ShouldBe(1);
    }

    /// <summary>
    /// Hair with a second picture shows that one under a hat that hides part of it, and the first one otherwise.
    /// </summary>
    [Test]
    public void WearsTheSecondPictureOfHairUnderAHat()
    {
        FrameAnchor anchor = BodyAnchors.Tunic[0];
        PixelImage hair = Image(PlayerSheet.PartCell * 2, PlayerSheet.PartCell);
        Set(hair, 20, 40, Marker(5, 2));
        Set(hair, PlayerSheet.PartCell + 24, 40, Marker(5, 2));
        int left = anchor.HeadX - PlayerSheet.PartAnchor.X;
        int row = anchor.HeadY - PlayerSheet.PartAnchor.Y + 40;
        HeroLayers layers = new() { Body = Sheet(), Hair = hair };

        PixelImage bare = new HeroComposer(palette, new BowSketch()).Compose(appearance, layers);
        PixelImage crowned = new HeroComposer(palette, new BowSketch()).Compose(appearance with { Hat = Hat.Crown }, layers);
        PixelImage hatted = new HeroComposer(palette, new BowSketch()).Compose(appearance with { Hat = Hat.Straw }, layers);

        foreach (PixelImage worn in new[] { bare, crowned })
        {
            new[] { Get(worn, 0, left + 20, row).A, Get(worn, 0, left + 24, row).A }.ShouldBe([1, 0]);
        }

        new[] { Get(hatted, 0, left + 20, row).A, Get(hatted, 0, left + 24, row).A }.ShouldBe([0, 1]);
    }

    /// <summary>
    /// A scabbard on the near hip lies over the body and the far arm and under the near one. On the far hip it lies
    /// over the far arm and under the body and the near arm.
    /// </summary>
    [Test]
    public void LayersTheScabbardByTheSideItHangsOn()
    {
        (int x, int y) = Mouth(0);
        Color cloth = Color.Color8(9, 9, 9);
        Color plate = Color.Color8(120, 120, 130);
        Color leather = Color.Color8(130, 80, 50);
        PixelImage body = Sheet();
        Put(body, 0, x - 2, y, Color.Color8(40, 2, 253, 254));
        Put(body, 0, x - 1, y, Color.Color8(40, 2, 254, 254));
        Put(body, 0, x, y, cloth);
        Put(body, 0, x + 1, y, Color.Color8(120, 120, 130, 253));
        Put(body, 0, x + 2, y, Color.Color8(120, 120, 130, 252));
        PixelImage stow = Image(PlayerSheet.StowCell * 2, PlayerSheet.StowCell * 2);
        foreach (int across in new[] { -2, -1, 0, 1, 2 })
        {
            Set(stow, (PlayerSheet.StowCell / 2) + across, PlayerSheet.StowCell / 2, leather);
        }

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance, new HeroLayers { Body = body, Stow = stow });

        Color skin = Rounded(palette.Of(SkinTone.Fair));
        Color[] Row(bool right) => [.. Enumerable.Range(x - 2, 5).Select(at => Get(result, PlayerSheet.Facing(PlayerSheet.Stowed, right), at, y))];
        Row(true).ShouldBe([leather, skin, leather, plate, leather]);
        Row(false).ShouldBe([leather, skin, cloth, plate, leather]);
    }

    /// <summary>A weapon on the back lies over the far arm and under the body and the near arm, facing either way.</summary>
    [Test]
    public void LayersAWeaponOnTheBackBetweenTheFarArmAndTheBody()
    {
        int x = BodyAnchors.Tunic[0].HeadX - 5;
        int y = BodyAnchors.Tunic[0].HeadY + 17;
        Color cloth = Color.Color8(9, 9, 9);
        Color plate = Color.Color8(120, 120, 130);
        Color wood = Color.Color8(130, 80, 50);
        PixelImage body = Sheet();
        Put(body, 0, x - 1, y, Color.Color8(120, 120, 130, 252));
        Put(body, 0, x, y, cloth);
        Put(body, 0, x + 1, y, Color.Color8(120, 120, 130, 253));
        PixelImage stow = Image(PlayerSheet.StowCell * 2, PlayerSheet.StowCell * 3);
        foreach (int across in new[] { -1, 0, 1 })
        {
            Set(stow, (PlayerSheet.StowCell / 2) + across, PlayerSheet.StowCell / 2, wood);
        }

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance with { Weapon = Weapon.Axe }, new HeroLayers { Body = body, Stow = stow });

        new[] { Get(result, PlayerSheet.Stowed, x - 1, y), Get(result, PlayerSheet.Stowed, x, y), Get(result, PlayerSheet.Stowed, x + 1, y) }
            .ShouldBe([wood, cloth, plate]);
    }

    /// <summary>
    /// A weapon on the back takes the art slanted for how far the pose bends the back: upright standing, tipped walking
    /// and creeping, and further, higher on the back, sprinting.
    /// </summary>
    [Test]
    public void SlantsAWeaponOnTheBackWithThePose()
    {
        Color[] leans = [Color.Color8(130, 80, 50), Color.Color8(60, 40, 30), Color.Color8(90, 60, 40)];
        PixelImage stow = Image(PlayerSheet.StowCell * 2, PlayerSheet.StowCell * leans.Length);
        for (int lean = 0; lean < leans.Length; lean++)
        {
            Set(stow, PlayerSheet.StowCell / 2, (lean * PlayerSheet.StowCell) + (PlayerSheet.StowCell / 2), leans[lean]);
        }

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance with { Weapon = Weapon.Spear }, new HeroLayers { Body = Sheet(), Stow = stow });

        int run = PlayerSheet.RunRow * PlayerSheet.Columns;
        int creep = (PlayerSheet.CrouchRow * PlayerSheet.Columns) + 2;
        int sprint = PlayerSheet.SprintRow * PlayerSheet.Columns;
        foreach ((int pose, int lean, int x, int y) in new[] { (0, 0, -5, 17), (run, 1, -5, 17), (creep, 1, -5, 17), (sprint, 2, -11, 13) })
        {
            FrameAnchor anchor = BodyAnchors.Tunic[pose];
            foreach (bool right in new[] { true, false })
            {
                Get(result, PlayerSheet.Facing(PlayerSheet.Stowed + pose, right), anchor.HeadX + x, anchor.HeadY + y).ShouldBe(leans[lean], $"pose {pose}");
            }
        }
    }

    /// <summary>The near arm is in front of the hair and of the weapon held out by the far one.</summary>
    [Test]
    public void KeepsTheNearArmOverHairAndTheWeaponInTheFarHand()
    {
        FrameAnchor anchor = BodyAnchors.Tunic[0];
        Color cloth = Color.Color8(9, 9, 9);
        Color plate = Color.Color8(120, 120, 130);
        Color steel = Color.Color8(200, 200, 210);
        PixelImage body = Sheet();
        Put(body, 0, anchor.HandX, anchor.HandY, Color.Color8(120, 120, 130, 253));
        Put(body, 0, anchor.HandX + 1, anchor.HandY, cloth);
        Put(body, 0, anchor.HeadX, anchor.HeadY, Color.Color8(120, 120, 130, 253));
        Put(body, 0, anchor.HeadX + 1, anchor.HeadY, cloth);
        PixelImage weapon = Image(PlayerSheet.WeaponCell * PlayerSheet.Columns, PlayerSheet.WeaponCell * PlayerSheet.Rows);
        Set(weapon, PlayerSheet.WeaponGrip.X, PlayerSheet.WeaponGrip.Y, steel);
        Set(weapon, PlayerSheet.WeaponGrip.X + 1, PlayerSheet.WeaponGrip.Y, steel);
        PixelImage hair = Image(PlayerSheet.PartCell, PlayerSheet.PartCell);
        Set(hair, PlayerSheet.PartAnchor.X, PlayerSheet.PartAnchor.Y, steel);
        Set(hair, PlayerSheet.PartAnchor.X + 1, PlayerSheet.PartAnchor.Y, steel);

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance, new HeroLayers { Body = body, Weapon = weapon, Hair = hair });

        int left = PlayerSheet.Facing(0, false);
        new[] { Get(result, left, anchor.HandX, anchor.HandY), Get(result, left, anchor.HandX + 1, anchor.HandY) }.ShouldBe([plate, steel]);
        new[] { Get(result, left, anchor.HeadX, anchor.HeadY), Get(result, left, anchor.HeadX + 1, anchor.HeadY) }.ShouldBe([plate, steel]);
    }

    /// <summary>
    /// Facing right the near hand holds the weapon, which is in front of that arm, with the hand wrapped round it.
    /// </summary>
    [Test]
    public void HoldsAWeaponInFrontOfTheNearArmFacingRight()
    {
        int strike = (PlayerSheet.AttackRow * PlayerSheet.Columns) + 3;
        FrameAnchor anchor = BodyAnchors.Tunic[strike];
        Color steel = Color.Color8(200, 200, 210);
        PixelImage body = Sheet();
        Put(body, strike, anchor.HandX, anchor.HandY, Color.Color8(160, 2, 254, 254));
        Put(body, strike, anchor.HandX - 1, anchor.HandY, Color.Color8(120, 120, 130, 253));
        PixelImage weapon = Image(PlayerSheet.WeaponCell * PlayerSheet.Columns, PlayerSheet.WeaponCell * PlayerSheet.Rows);
        int left = ((strike % PlayerSheet.Columns) * PlayerSheet.WeaponCell) + PlayerSheet.WeaponGrip.X;
        int top = ((strike / PlayerSheet.Columns) * PlayerSheet.WeaponCell) + PlayerSheet.WeaponGrip.Y;
        Set(weapon, left - 1, top, steel);
        Set(weapon, left, top, steel);

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance, new HeroLayers { Body = body, Weapon = weapon });

        new[] { Get(result, strike, anchor.HandX - 1, anchor.HandY), Get(result, strike, anchor.HandX, anchor.HandY) }
            .ShouldBe([steel, Rounded(palette.Of(SkinTone.Fair))]);
    }

    /// <summary>
    /// A blade just leaving the scabbard on the far side passes over the far arm and under the body, with the hand
    /// drawing it wrapped round it.
    /// </summary>
    [Test]
    public void DrawsABladeLeavingTheFarScabbardUnderTheBody()
    {
        int frame = PlayerSheet.Switching(PlayerSheet.SwitchStanding, 1);
        FramePlan plan = PlayerSheet.Plan(frame, Weapon.Sword);
        FrameAnchor anchor = BodyAnchors.Tunic[plan.Pose];

        // The upper pose is moved to sit on the legs under it.
        int x = anchor.HandX + BodyAnchors.Tunic[plan.Legs].HeadX - anchor.HeadX;
        int y = anchor.HandY + BodyAnchors.Tunic[plan.Legs].HeadY - anchor.HeadY;
        Color cloth = Color.Color8(9, 9, 9);
        Color steel = Color.Color8(200, 200, 210);
        PixelImage body = Sheet();
        Put(body, plan.Pose, anchor.HandX, anchor.HandY, Color.Color8(160, 2, 253, 254));
        Put(body, plan.Pose, anchor.HandX + 1, anchor.HandY, Color.Color8(120, 120, 130, 252));
        Put(body, plan.Pose, anchor.HandX + 2, anchor.HandY, cloth);
        PixelImage weapon = Image(PlayerSheet.WeaponCell * PlayerSheet.Columns, PlayerSheet.WeaponCell * PlayerSheet.Rows);
        int held = plan.Held.ShouldNotBeNull();
        foreach (int across in new[] { 0, 1, 2 })
        {
            Set(weapon, ((held % PlayerSheet.Columns) * PlayerSheet.WeaponCell) + PlayerSheet.WeaponGrip.X + across, ((held / PlayerSheet.Columns) * PlayerSheet.WeaponCell) + PlayerSheet.WeaponGrip.Y, steel);
        }

        PixelImage stow = Image(PlayerSheet.StowCell * 2, PlayerSheet.StowCell * 2);

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance, new HeroLayers { Body = body, Weapon = weapon, Stow = stow });

        int far = PlayerSheet.Facing(frame, false);
        new[] { Get(result, far, x, y), Get(result, far, x + 1, y), Get(result, far, x + 2, y) }
            .ShouldBe([Rounded(palette.Of(SkinTone.Fair)), steel, cloth]);
    }

    /// <summary>
    /// A scabbard goes where the belt of each pose is, and takes the trailing art of its second row where the body is
    /// bent or crouched.
    /// </summary>
    [Test]
    public void HangsTheScabbardFromTheBeltOfEachPose()
    {
        Color hanging = Color.Color8(130, 80, 50);
        Color trailing = Color.Color8(60, 40, 30);
        PixelImage stow = Image(PlayerSheet.StowCell * 2, PlayerSheet.StowCell * 2);
        Set(stow, PlayerSheet.StowCell / 2, PlayerSheet.StowCell / 2, hanging);
        Set(stow, PlayerSheet.StowCell / 2, PlayerSheet.StowCell + (PlayerSheet.StowCell / 2), trailing);

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance, new HeroLayers { Body = Sheet(), Stow = stow });

        int sprint = PlayerSheet.SprintRow * PlayerSheet.Columns;
        int creep = (PlayerSheet.CrouchRow * PlayerSheet.Columns) + 2;
        int dodge = sprint + 2;
        int run = PlayerSheet.RunRow * PlayerSheet.Columns;
        foreach ((int pose, Color shown) in new[] { (0, hanging), (run, hanging), (sprint, trailing), (creep, trailing), (dodge, trailing) })
        {
            (int x, int y) = Mouth(pose);

            Get(result, PlayerSheet.Stowed + pose, x, y).ShouldBe(shown, $"pose {pose}");
        }
    }

    /// <summary>
    /// A shield in hand lies behind the body facing right, showing its back past it, and over the body and the near arm
    /// facing left, showing its face.
    /// </summary>
    [Test]
    public void LayersAShieldByTheSideItsArmIsOn()
    {
        FrameAnchor idle = BodyAnchors.Tunic[0];
        Vector2I held = new Vector2I(idle.HeadX, idle.HeadY) + ShieldAnchors.Hands[0];
        Color body = Color.Color8(9, 9, 9);
        Color face = Color.Color8(200, 0, 0);
        Color back = Color.Color8(0, 200, 0);
        PixelImage figure = Sheet();
        Put(figure, 0, held.X + 1, held.Y, body);
        PixelImage shield = Shields();
        int cell = PlayerSheet.ShieldCell;
        int middle = cell / 2;
        foreach (int across in new[] { -1, 0, 1 })
        {
            Set(shield, middle + across, middle, face);
        }

        // The back is held further forward than the face, so the same spot of the body is under its pictures' own columns.
        foreach (int across in new[] { -4, -3 })
        {
            Set(shield, cell + middle + across, middle, back);
        }

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance with { Shield = Shield.Kite }, new HeroLayers { Body = figure, Shield = shield });

        int right = PlayerSheet.Facing(0, true);
        (Get(result, right, held.X + 1, held.Y), Get(result, right, held.X + 2, held.Y)).ShouldBe((body, back));
        Get(result, PlayerSheet.Facing(0, false), held.X + 1, held.Y).ShouldBe(face);
    }

    /// <summary>
    /// Where the other hand is engaged the body is drawn from the art posed for it; with the weapon away it is drawn
    /// from the plain art, and the shield rides on the back, behind the body.
    /// </summary>
    [Test]
    public void SwapsInTheEngagedArmAndSlingsTheShield()
    {
        Color plain = Color.Color8(9, 9, 9);
        Color engaged = Color.Color8(90, 90, 90);
        Color slung = Color.Color8(0, 0, 200);
        PixelImage figure = Sheet();
        Put(figure, 0, 10, 20, plain);
        PixelImage posed = Sheet();
        Put(posed, 0, 10, 20, engaged);
        PixelImage shield = Shields();
        Set(shield, (2 * PlayerSheet.ShieldCell) + (PlayerSheet.ShieldCell / 2), PlayerSheet.ShieldCell / 2, slung);
        HeroLayers layers = new() { Body = figure, Braced = posed, Shield = shield };

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance with { Shield = Shield.Buckler }, layers);

        Get(result, 0, 10, 20).ShouldBe(engaged);
        Get(result, PlayerSheet.Stowed, 10, 20).ShouldBe(plain);
        FrameAnchor idle = BodyAnchors.Tunic[0];
        Enumerable.Range(idle.HeadY, PlayerSheet.CellHeight - idle.HeadY)
            .SelectMany(y => Enumerable.Range(0, idle.HeadX).Select(x => (X: x, Y: y)))
            .Count(at => Get(result, PlayerSheet.Stowed, at.X, at.Y) == slung)
            .ShouldBe(1);
    }

    /// <summary>With empty hands and nothing at a hip, the figure is the same facing either way.</summary>
    [Test]
    public void RepeatsTheFramesWithEmptyHands()
    {
        PixelImage body = Sheet();
        Put(body, 0, 10, 20, Color.Color8(9, 9, 9));

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance with { Weapon = Weapon.None }, new HeroLayers { Body = body });

        int half = result.Pixels.Length / 2;
        result.Pixels.Span[half..].SequenceEqual(result.Pixels.Span[..half]).ShouldBeTrue();
        Get(result, PlayerSheet.Facing(0, false), 10, 20).ShouldBe(Color.Color8(9, 9, 9));
    }

    /// <summary>
    /// Changing a weapon over while standing keeps a tunic's upper pose far enough down to hide the hand hanging by
    /// the legs, which armor, showing none there, does not do.
    /// </summary>
    [Test]
    public void HidesTheHangingHandOfStandingLegsInATunic()
    {
        int changing = PlayerSheet.Switching(PlayerSheet.SwitchStanding, 0);
        int waist = BodyAnchors.Tunic[0].HeadY + PlayerSheet.TorsoHeight;
        Color hanging = Color.Color8(9, 9, 9);
        PixelImage body = Sheet();
        Put(body, 0, 40, waist + 1, hanging);
        Put(body, 0, 40, waist + 8, hanging);

        PixelImage tunic = new HeroComposer(palette, new BowSketch()).Compose(appearance, new HeroLayers { Body = body });
        PixelImage armor = new HeroComposer(palette, new BowSketch()).Compose(appearance with { Outfit = Outfit.Armor }, new HeroLayers { Body = body });

        Get(tunic, changing, 40, waist + 1).A.ShouldBe(0);
        Get(tunic, changing, 40, waist + 8).ShouldBe(hanging);
        Get(armor, changing, 40, BodyAnchors.Armor[0].HeadY + PlayerSheet.TorsoHeight + 1).ShouldBe(hanging);
    }

    /// <summary>A rider's near arm hangs below the waist, in front of the seated legs.</summary>
    [Test]
    public void KeepsTheNearArmOverTheSeatedLegs()
    {
        int below = BodyAnchors.Tunic[0].HeadY + PlayerSheet.TorsoHeight + 4;
        Color arm = Color.Color8(9, 9, 9, 253);
        Color trunk = Color.Color8(8, 8, 8);
        PixelImage body = Sheet();
        Put(body, 0, 40, below, arm);
        Put(body, 0, 41, below, trunk);

        PixelImage result = new HeroComposer(palette, new BowSketch()).Compose(appearance, new HeroLayers { Body = body, Seat = Image(24, 24) });

        Get(result, 0, 40, below - PlayerSheet.RiderRise).ShouldBe(Color.Color8(9, 9, 9));
        Get(result, 0, 41, below - PlayerSheet.RiderRise).A.ShouldBe(0);
    }

    private (int X, int Y) Mouth(int pose)
        => (BodyAnchors.Tunic[pose].HeadX + HipAnchors.Tunic[pose].X, BodyAnchors.Tunic[pose].HeadY + HipAnchors.Tunic[pose].Y);

    private PixelImage Image(int width, int height) => new(width, height, new byte[width * height * 4]);

    private PixelImage Shields() => Image(PlayerSheet.ShieldCell * 5, PlayerSheet.ShieldCell);

    private PixelImage Sheet() => Image(PlayerSheet.CellWidth * PlayerSheet.Columns, PlayerSheet.CellHeight * PlayerSheet.Rows);

    private Color Marker(byte zone, byte level) => Color.Color8((byte)(zone * 40), level, 255, 254);

    private Color Rounded(Color color) => Color.Color8((byte)color.R8, (byte)color.G8, (byte)color.B8);

    private void Set(PixelImage image, int x, int y, Color color)
    {
        MemoryMarshal.TryGetArray(image.Pixels, out ArraySegment<byte> bytes).ShouldBeTrue();
        int at = ((y * image.Width) + x) * 4;
        bytes.Array![at] = (byte)color.R8;
        bytes.Array[at + 1] = (byte)color.G8;
        bytes.Array[at + 2] = (byte)color.B8;
        bytes.Array[at + 3] = (byte)color.A8;
    }

    // A pose of stand-in body art, which is the same whichever hand holds the weapon.
    private void Put(PixelImage sheet, int pose, int x, int y, Color color)
    {
        foreach (int art in new[] { pose, pose + PlayerSheet.NearHandArt })
        {
            Set(sheet, ((art % PlayerSheet.Columns) * PlayerSheet.CellWidth) + x, ((art / PlayerSheet.Columns) * PlayerSheet.CellHeight) + y, color);
        }
    }

    private Color Get(PixelImage sheet, int frame, int x, int y)
    {
        int at = (((((frame / PlayerSheet.Columns) * PlayerSheet.CellHeight) + y) * sheet.Width) + ((frame % PlayerSheet.Columns) * PlayerSheet.CellWidth) + x) * 4;
        ReadOnlySpan<byte> pixels = sheet.Pixels.Span;
        return Color.Color8(pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]);
    }
}
