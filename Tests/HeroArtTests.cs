namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks the real character art against the code that puts it together.</summary>
internal sealed class HeroArtTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Every choice of every part composes into a sheet with a figure in each frame and no markers left over.</summary>
    [Test]
    [Timeout(60000)]
    public async Task ComposesEveryChoice()
    {
        Outfitter outfitter = new(new HeroComposer(new Palette(), new BowSketch()), Services());
        List<Appearance> looks = [];
        foreach (BodyType body in Enum.GetValues<BodyType>())
        {
            looks.AddRange(Enum.GetValues<Outfit>().Where(outfit => outfit.Fits(body)).Select(outfit => new Appearance { Body = body, Outfit = outfit }));
            looks.AddRange(Enum.GetValues<HairStyle>().Select(hair => new Appearance { Body = body, Hair = hair }));
            looks.AddRange(Enum.GetValues<Hat>().Select(hat => new Appearance { Body = body, Hat = hat }));
            looks.AddRange(Enum.GetValues<Weapon>().Select(weapon => new Appearance { Body = body, Weapon = weapon }));
            looks.AddRange(Enum.GetValues<Shield>().Select(shield => new Appearance { Body = body, Shield = shield }));
        }

        foreach (Appearance look in looks)
        {
            using Texture2D texture = await outfitter.Dress(look);
            using Image image = texture.GetImage();

            image.GetSize().ShouldBe(new Vector2I(768, PlayerSheet.Rows * 96));
            byte[] pixels = image.GetData();
            Enumerable.Range(0, pixels.Length / 4).Any(i => pixels[(i * 4) + 3] is not (0 or 255)).ShouldBeFalse(look.ToString());
            for (int frame = 0; frame < PlayerSheet.Frames; frame++)
            {
                Rect2I cell = new((frame % 6) * 128, (frame / 6) * 96, 128, 96);
                using Image figure = image.GetRegion(cell);
                figure.GetUsedRect().Size.Y.ShouldBeGreaterThan(24, look.ToString());
            }
        }
    }

    /// <summary>
    /// Every body can aim a bow, on foot and in the saddle: the arrow's point lies the way aimed from the grip, no marker
    /// is left over, and only a bow gets pictures of aiming.
    /// </summary>
    [Test]
    [Timeout(60000)]
    public async Task AimsEveryBody()
    {
        HeroComposer composer = new(new Palette(), new BowSketch());
        Outfitter outfitter = new(composer, Services());
        (await outfitter.Arm(new Appearance { Weapon = Weapon.Sword })).ShouldBeNull();
        foreach (BodyType body in Enum.GetValues<BodyType>())
        {
            foreach (Outfit outfit in Enum.GetValues<Outfit>().Where(outfit => outfit.Fits(body)))
            {
                Appearance look = new() { Body = body, Outfit = outfit, Weapon = Weapon.Bow, Hair = HairStyle.Bald };
                IArcher archer = (await outfitter.Arm(look)).ShouldNotBeNull();
                using Image first = archer.Picture(new BowShot(0, 2, true)).GetImage();
                first.GetSize().ShouldBe(new Vector2I(128, 96));
                archer.Picture(new BowShot(30, 2, false, true, true)).ShouldNotBeNull();

                string build = body == BodyType.Feminine ? "Feminine" : string.Empty;
                PixelImage stance = Art($"Body{outfit}{build}Aim");
                FrameAnchor anchor = (outfit switch { Outfit.Tunic => BodyAnchors.Tunic, Outfit.Armor => BodyAnchors.Armor, Outfit.Robe => BodyAnchors.Robe, _ => BodyAnchors.Dress })[38];
                foreach (float elevation in new[] { -55f, -30, 0, 45, 90 })
                {
                    PixelImage picture = composer.Aim(look, new HeroLayers { Body = stance, Aim = stance }, new BowShot(elevation, 2, true));
                    byte[] pixels = picture.Pixels.ToArray();
                    Enumerable.Range(0, pixels.Length / 4).Any(i => pixels[(i * 4) + 3] is not (0 or 255)).ShouldBeFalse(look.ToString());
                    Vector2 way = Vector2.Right.Rotated(Mathf.DegToRad(-elevation));
                    Vector2I tip = (Vector2I)(new Vector2(anchor.HeadX + 1, anchor.HeadY + 10) + (way * 33)).Round();
                    bool Steel(int x, int y) => pixels.AsSpan((((y * 128) + x) * 4), 3).SequenceEqual<byte>([214, 220, 232]);
                    Enumerable.Range(0, 9).Any(near => Steel(tip.X + (near % 3) - 1, tip.Y + (near / 3) - 1)).ShouldBeTrue($"{look} at {elevation}");
                }
            }
        }
    }

    /// <summary>
    /// Every body has a sheet with its other arm on a shield and one with it on a two-handed weapon. Both keep the head
    /// and the weapon hand of the plain sheet, so that hair, hats and weapons sit as they do, and change the arm.
    /// </summary>
    [Test]
    public void PosesTheOtherArmAroundTheSameHeadAndWeaponHand()
    {
        string[] worn = ["Tunic", "TunicFeminine", "Armor", "ArmorFeminine", "Robe", "RobeFeminine", "DressFeminine"];
        foreach ((string name, IReadOnlyList<FrameAnchor> anchors) in Bodies.Where(body => worn.Contains(body.Name)))
        {
            using Image plain = GD.Load<Texture2D>($"res://Assets/Hero/Body{name}.png").GetImage();
            foreach (string arm in new[] { "Shield", "Grip" })
            {
                using Image posed = GD.Load<Texture2D>($"res://Assets/Hero/Body{name}{arm}.png").GetImage();
                posed.GetSize().ShouldBe(plain.GetSize());
                for (int frame = 0; frame < Poses * 2; frame++)
                {
                    FrameAnchor anchor = anchors[frame % Poses];
                    // But for the arm itself, where it reached up past the head.
                    Vector2I crown = Corner(frame) + new Vector2I(anchor.HeadX - 4, anchor.HeadY - 1);
                    Enumerable.Range(0, 6).SelectMany(y => Enumerable.Range(0, 9).Select(x => crown + new Vector2I(x, y)))
                        .Where(at => !IsNear(plain.GetPixelv(at)) && !IsFar(plain.GetPixelv(at)))
                        .ShouldAllBe(at => posed.GetPixelv(at) == plain.GetPixelv(at) || (posed.GetPixelv(at).A8 == 0 && plain.GetPixelv(at).A8 == 0), $"{name} {arm} head, frame {frame}");
                    // Facing left the weapon hand is the far one, which the posed near arm may pass in front of.
                    bool far = frame < Poses;
                    Pixels().Select(at => Corner(frame) + at)
                        .Where(at => IsHand(plain.GetPixelv(at)))
                        .ShouldAllBe(at => IsHand(posed.GetPixelv(at)) || (far && IsNear(posed.GetPixelv(at))), $"{name} {arm} weapon hand, frame {frame}");
                }

                Rect2I standing = new(Vector2I.Zero, new Vector2I(PlayerSheet.CellWidth, PlayerSheet.CellHeight));
                posed.GetRegion(standing).GetData().ShouldNotBe(plain.GetRegion(standing).GetData(), $"{name} {arm}");
            }
        }
    }

    /// <summary>A shield shows on the arm and on the back, and each way of facing, and so does a gripping hand.</summary>
    [Test]
    [Timeout(60000)]
    public async Task ShowsShieldsAndTwoHandedGrips()
    {
        Outfitter outfitter = new(new HeroComposer(new Palette(), new BowSketch()), Services());
        using Image bare = (await outfitter.Dress(new Appearance())).GetImage();
        foreach (Shield shield in Enum.GetValues<Shield>().Where(shield => shield != Shield.None))
        {
            using Image carried = (await outfitter.Dress(new Appearance { Shield = shield })).GetImage();
            foreach (int frame in new[] { 0, PlayerSheet.Stowed, PlayerSheet.GuardWalkStart })
            {
                foreach (bool right in new[] { true, false })
                {
                    Rect2I cell = new(Corner(PlayerSheet.Facing(frame, right)), new Vector2I(PlayerSheet.CellWidth, PlayerSheet.CellHeight));
                    carried.GetRegion(cell).GetData().ShouldNotBe(bare.GetRegion(cell).GetData(), $"{shield} frame {frame} right {right}");
                }
            }
        }
    }

    /// <summary>Each part makes a visible difference.</summary>
    [Test]
    public async Task ShowsEachChoiceDifferently()
    {
        Outfitter outfitter = new(new HeroComposer(new Palette(), new BowSketch()), Services());
        Appearance plain = new();
        byte[] before = await Dressed(outfitter, plain);
        Appearance[] changes =
        [
            plain with { Body = BodyType.Feminine }, plain with { Outfit = Outfit.Robe }, plain with { OutfitColor = ClothColor.Green }, plain with { TrimColor = ClothColor.Blue },
            plain with { Skin = SkinTone.Deep }, plain with { Hair = HairStyle.Bald }, plain with { HairColor = HairColor.Blue },
            plain with { Hat = Hat.Crown }, plain with { Weapon = Weapon.Spear },
        ];

        foreach (Appearance change in changes)
        {
            (await Dressed(outfitter, change)).ShouldNotBe(before, change.ToString());
        }
    }

    /// <summary>
    /// A weapon put away is drawn on the figure, and a scabbard stays at the hip while its blade is out where nothing
    /// stays on the back.
    /// </summary>
    [Test]
    public async Task DrawsTheWeaponPutAway()
    {
        Outfitter outfitter = new(new HeroComposer(new Palette(), new BowSketch()), Services());
        using Texture2D unarmed = await outfitter.Dress(new Appearance { Weapon = Weapon.None });
        using Image bare = unarmed.GetImage();
        Rect2I standing = new(0, 0, PlayerSheet.CellWidth, PlayerSheet.CellHeight);
        Rect2I stowed = new(0, (PlayerSheet.Stowed / PlayerSheet.Columns) * PlayerSheet.CellHeight, PlayerSheet.CellWidth, PlayerSheet.CellHeight);
        byte[] empty = bare.GetRegion(standing).GetData();

        bare.GetRegion(stowed).GetData().ShouldBe(empty);
        foreach (Weapon weapon in Enum.GetValues<Weapon>().Where(weapon => weapon != Weapon.None))
        {
            using Texture2D texture = await outfitter.Dress(new Appearance { Weapon = weapon });
            using Image image = texture.GetImage();

            image.GetRegion(stowed).GetData().ShouldNotBe(empty, weapon.ToString());
            image.GetRegion(stowed).GetData().ShouldNotBe(image.GetRegion(standing).GetData(), weapon.ToString());
            Image left = GD.Load<Texture2D>($"res://Assets/Hero/Stow{weapon}.png").GetImage().GetRegion(new Rect2I(PlayerSheet.StowCell, 0, PlayerSheet.StowCell, PlayerSheet.StowCell));
            (left.GetUsedRect().Size == Vector2I.Zero).ShouldBe(weapon.StowsOnBack, weapon.ToString());
        }
    }

    /// <summary>The recorded hand position of every frame lies on that frame's hand.</summary>
    [Test]
    public void AnchorsMatchTheBodySheets()
    {
        foreach ((string name, IReadOnlyList<FrameAnchor> anchors) in Bodies)
        {
            using Image image = GD.Load<Texture2D>($"res://Assets/Hero/Body{name}.png").GetImage();
            anchors.Count.ShouldBe(Poses);
            for (int frame = 0; frame < Poses; frame++)
            {
                Vector2I at = new(((frame % 6) * 128) + anchors[frame].HandX, ((frame / 6) * 96) + anchors[frame].HandY);
                bool onHand = Enumerable.Range(-2, 5).Any(dx => Enumerable.Range(-2, 5).Any(dy => IsHand(image.GetPixelv(at + new Vector2I(dx, dy)))));
                onHand.ShouldBeTrue($"{name} frame {frame}");
            }
        }
    }

    /// <summary>
    /// Each feminine sheet is another figure with the same hands and the same crown of the head, so that weapons, hair and
    /// hats sit on it as they do on the masculine one. Its eyes are the masculine ones too, with only a softer brow.
    /// </summary>
    [Test]
    public void ReshapesTheFigureAroundTheSameHeadAndHands()
    {
        foreach ((string name, IReadOnlyList<FrameAnchor> anchors) in Bodies.Where(body => !body.Name.EndsWith("Feminine", StringComparison.Ordinal)))
        {
            using Image masculine = GD.Load<Texture2D>($"res://Assets/Hero/Body{name}.png").GetImage();
            using Image feminine = GD.Load<Texture2D>($"res://Assets/Hero/Body{name}Feminine.png").GetImage();
            feminine.GetSize().ShouldBe(masculine.GetSize());
            for (int frame = 0; frame < Poses; frame++)
            {
                Rect2I cell = new((frame % 6) * 128, (frame / 6) * 96, 128, 96);
                using Image one = masculine.GetRegion(cell);
                using Image other = feminine.GetRegion(cell);
                IEnumerable<Vector2I> pixels = Enumerable.Range(0, 96).SelectMany(y => Enumerable.Range(0, 128).Select(x => new Vector2I(x, y)));

                pixels.Where(at => IsHand(one.GetPixelv(at)) || IsHand(other.GetPixelv(at)))
                    .ShouldAllBe(at => one.GetPixelv(at) == other.GetPixelv(at), $"{name} hands, frame {frame}");
                Rect2I crown = new(anchors[frame].HeadX - 6, anchors[frame].HeadY - 2, 12, 4);
                using Image head = one.GetRegion(crown);
                using Image otherHead = other.GetRegion(crown);
                otherHead.GetData().ShouldBe(head.GetData(), $"{name} crown, frame {frame}");

                // From above the crown down past the eyes.
                Rect2I face = new(anchors[frame].HeadX - 4, anchors[frame].HeadY - 1, 10, 6);
                Vector2I brow = new(anchors[frame].HeadX + 2, anchors[frame].HeadY + 3);
                pixels.Where(at => face.HasPoint(at) && one.GetPixelv(at) != other.GetPixelv(at))
                    .ShouldAllBe(at => at == brow, $"{name} eyes, frame {frame}");
            }

            // Only the feminine face has color in its cheeks and lips.
            Rect2I standing = new(0, 0, PlayerSheet.CellWidth, PlayerSheet.CellHeight);
            using Image plain = masculine.GetRegion(standing);
            using Image flushed = feminine.GetRegion(standing);
            Flushed(plain).ShouldBeEmpty(name);
            Flushed(flushed).Distinct().ShouldBe([0, 1], ignoreOrder: true, name);

            // Standing, running and swinging all show it, not only the face.
            foreach (int frame in new[] { 0, 7, 18 })
            {
                Rect2I torso = new(((frame % 6) * 128) + anchors[frame].HeadX - 12, ((frame / 6) * 96) + anchors[frame].HeadY + 10, 24, 18);
                using Image chest = masculine.GetRegion(torso);
                using Image otherChest = feminine.GetRegion(torso);
                otherChest.GetData().ShouldNotBe(chest.GetData(), $"{name} torso, frame {frame}");
            }
        }
    }

    /// <summary>
    /// No hair comes down over the front of the face below the brow, where beside the mouth it would read as part of the
    /// profile.
    /// </summary>
    [Test]
    public void KeepsHairOffTheMouth()
    {
        Rect2I front = new(PlayerSheet.PartAnchor.X + 3, PlayerSheet.PartAnchor.Y + 4, 2, 5);
        foreach (HairStyle style in Enum.GetValues<HairStyle>().Where(style => style != HairStyle.Bald))
        {
            using Image image = GD.Load<Texture2D>($"res://Assets/Hero/Hair{style}.png").GetImage();
            for (int left = 0; left < image.GetWidth(); left += PlayerSheet.PartCell)
            {
                using Image mouth = image.GetRegion(new Rect2I(front.Position + new Vector2I(left, 0), front.Size));

                mouth.IsInvisible().ShouldBeTrue($"{style} at {left}");
            }
        }
    }

    /// <summary>
    /// Running or sprinting armed, the weapon hand stays in front of the figure, swaying a little with the stride, while
    /// the legs are those of the run.
    /// </summary>
    [Test]
    public void KeepsTheWeaponInFrontOnTheMove()
    {
        foreach ((string name, IReadOnlyList<FrameAnchor> anchors) in Bodies)
        {
            using Image image = GD.Load<Texture2D>($"res://Assets/Hero/Body{name}.png").GetImage();
            List<int> reach = [];
            for (int column = 0; column < PlayerSheet.Columns; column++)
            {
                int frame = PlayerSheet.Plan((PlayerSheet.RunRow * PlayerSheet.Columns) + column, Weapon.Sword).Pose;
                frame.ShouldBe((PlayerSheet.CarryRow * PlayerSheet.Columns) + column);
                FrameAnchor carried = anchors[frame];
                FrameAnchor sprint = anchors[(PlayerSheet.SprintRow * PlayerSheet.Columns) + column];
                reach.Add(carried.HandX - carried.HeadX);

                sprint.HandX.ShouldBeGreaterThanOrEqualTo(sprint.HeadX - 2, $"{name} sprint {column}");
                using Image armed = image.GetRegion(new Rect2I(column * 128, PlayerSheet.CarryRow * 96, 128, 96));
                using Image run = image.GetRegion(new Rect2I(column * 128, PlayerSheet.RunRow * 96, 128, 96));
                Pixels().Where(at => IsHand(armed.GetPixelv(at))).ShouldAllBe(at => at.X > carried.HeadX + 1, $"{name} hand behind, {column}");
                // The carried hand may reach the waist, and the legs begin under it.
                int under = carried.HeadY + PlayerSheet.TorsoHeight + 1;
                // Color left in clear pixels by the import does not count.
                Pixels().Where(at => at.Y >= under && (armed.GetPixelv(at).A8 > 0 || run.GetPixelv(at).A8 > 0))
                    .ShouldAllBe(at => armed.GetPixelv(at) == run.GetPixelv(at), $"{name} legs, {column}");
            }

            reach.Min().ShouldBeGreaterThanOrEqualTo(4, name);
            (reach.Max() - reach.Min()).ShouldBeInRange(2, 4, name);
        }
    }

    /// <summary>
    /// Walking behind a guard, the figure above the waist is the standing guard, give or take the pixel it sinks, while
    /// the feet go through a stride of their own, and every step is planted on the ground.
    /// </summary>
    [Test]
    public void WalksUnderAnUnchangedGuard()
    {
        int guard = (PlayerSheet.GuardRow * PlayerSheet.Columns) + 1;
        foreach ((string name, IReadOnlyList<FrameAnchor> anchors) in Bodies)
        {
            using Image image = GD.Load<Texture2D>($"res://Assets/Hero/Body{name}.png").GetImage();
            using Image held = image.GetRegion(new Rect2I(128, PlayerSheet.GuardRow * 96, 128, 96));
            List<string> feet = [];
            for (int column = 0; column < PlayerSheet.Columns; column++)
            {
                int frame = PlayerSheet.Plan(PlayerSheet.GuardWalkStart + column, Weapon.Sword).Pose;
                frame.ShouldBe((PlayerSheet.GuardWalkRow * PlayerSheet.Columns) + column);
                using Image walking = image.GetRegion(new Rect2I(column * 128, PlayerSheet.GuardWalkRow * 96, 128, 96));
                FrameAnchor anchor = anchors[frame];
                int sunk = anchor.HeadY - anchors[guard].HeadY;

                sunk.ShouldBeInRange(0, 1, $"{name} {column}");
                (anchor.HandX, anchor.HandY - sunk).ShouldBe((anchors[guard].HandX, anchors[guard].HandY), $"{name} {column}");
                Rect2I chest = new(anchors[guard].HeadX - 8, anchors[guard].HeadY - 1, 20, 18);
                using Image above = walking.GetRegion(new Rect2I(chest.Position + new Vector2I(0, sunk), chest.Size));
                using Image standing = held.GetRegion(chest);
                above.GetData().ShouldBe(standing.GetData(), $"{name} guard, {column}");
                walking.GetUsedRect().End.Y.ShouldBe(96, $"{name} floats, {column}");
                using Image below = walking.GetRegion(new Rect2I(0, 90, 128, 6));
                feet.Add(Convert.ToBase64String(below.GetData()));
            }

            feet.Distinct().Count().ShouldBeGreaterThanOrEqualTo(4, name);
        }
    }

    /// <summary>With nothing to carry, a run swings both arms as drawn.</summary>
    [Test]
    public void RunsFreelyWithEmptyHands()
    {
        int run = PlayerSheet.RunRow * PlayerSheet.Columns;
        for (int frame = run; frame < run + PlayerSheet.Columns; frame++)
        {
            PlayerSheet.Plan(frame, Weapon.None).Pose.ShouldBe(frame);
            PlayerSheet.Plan(frame + PlayerSheet.Stowed, Weapon.Sword).Pose.ShouldBe(frame);
        }
    }

    /// <summary>Running, the weapon is held as it is standing and can be seen in every step of the stride.</summary>
    [Test]
    public void CarriesTheWeaponFacingOneWayOnTheMove()
    {
        HeroComposer composer = new(new Palette(), new BowSketch());
        PixelImage body = Art("BodyTunic");
        foreach (Weapon weapon in Enum.GetValues<Weapon>().Where(weapon => weapon != Weapon.None))
        {
            Image sheet = GD.Load<Texture2D>($"res://Assets/Hero/Weapon{weapon}.png").GetImage();
            Appearance look = new() { Weapon = weapon };
            byte[] armed = composer.Compose(look, new HeroLayers { Body = body, Weapon = Art($"Weapon{weapon}") }).Pixels.ToArray();
            byte[] unarmed = composer.Compose(look, new HeroLayers { Body = body }).Pixels.ToArray();
            byte[] standing = sheet.GetRegion(new Rect2I(0, 0, 96, 96)).GetData();
            for (int column = 0; column < PlayerSheet.Columns; column++)
            {
                int frame = (PlayerSheet.RunRow * PlayerSheet.Columns) + column;
                int held = PlayerSheet.Plan(frame, weapon).Held.ShouldNotBeNull();
                byte[] picture = sheet.GetRegion(new Rect2I((held % 6) * 96, (held / 6) * 96, 96, 96)).GetData();
                picture.ShouldBe(standing, $"{weapon} {column}");

                int seen = Enumerable.Range(0, 96).Sum(y => Enumerable.Range(0, 128).Count(x =>
                {
                    int at = (((((frame / 6) * 96) + y) * 768) + ((frame % 6) * 128) + x) * 4;
                    return !armed.AsSpan(at, 4).SequenceEqual(unarmed.AsSpan(at, 4));
                }));
                seen.ShouldBeGreaterThan(8, $"{weapon} {column}");
            }
        }
    }

    /// <summary>Every pose is a single figure, and grounded ones reach the bottom of the frame.</summary>
    [Test]
    public void KeepsEveryPoseWholeAndGrounded()
    {
        foreach ((string outfit, _) in Bodies)
        {
            using Image image = GD.Load<Texture2D>($"res://Assets/Hero/Body{outfit}.png").GetImage();
            for (int frame = 0; frame < Poses; frame++)
            {
                using Image cell = image.GetRegion(new Rect2I((frame % 6) * 128, (frame / 6) * 96, 128, 96));
                int[] rows = [.. Enumerable.Range(0, 96).Where(y => Enumerable.Range(0, 128).Any(x => cell.GetPixel(x, y).A8 > 0))];

                rows.Length.ShouldBe(rows[^1] - rows[0] + 1, $"{outfit} frame {frame} has a detached piece");
                // A run lifts a little off the ground, and a sprint's flight frames more, as does a leap struck from one.
                int row = frame / 6;
                int lowest = row == PlayerSheet.SprintRow || row == PlayerSheet.AerialRow ? 84 : row == PlayerSheet.RunRow || row == PlayerSheet.CarryRow ? 89 : 95;
                rows[^1].ShouldBeGreaterThanOrEqualTo(lowest, $"{outfit} frame {frame} floats");
            }
        }
    }

    /// <summary>
    /// Under the drawn poses, each body sheet has every pose again with the weapon hand on the near side, one whole
    /// figure that stands where the drawn one does. Drawn, only the near arm's strikes have it there.
    /// </summary>
    [Test]
    [Timeout(60000)]
    public void HasEveryPoseWithTheWeaponInTheNearHand()
    {
        int[] near = [21, 22, 46, 54, 58, 73, 74, 75];
        foreach ((string name, IReadOnlyList<FrameAnchor> anchors) in Bodies)
        {
            using Image image = GD.Load<Texture2D>($"res://Assets/Hero/Body{name}.png").GetImage();
            image.GetSize().ShouldBe(new Vector2I(768, 2 * PlayerSheet.PoseRows * 96), name);
            for (int pose = 0; pose < Poses; pose++)
            {
                using Image drawn = image.GetRegion(new Rect2I(Corner(pose), new Vector2I(128, 96)));
                using Image other = image.GetRegion(new Rect2I(Corner(pose + PlayerSheet.NearHandArt), new Vector2I(128, 96)));
                Vector2I hand = new(anchors[pose].HandX, anchors[pose].HandY);
                Vector2I[] grip = [.. Enumerable.Range(-2, 5).SelectMany(x => Enumerable.Range(-2, 5).Select(y => hand + new Vector2I(x, y)))];

                grip.Any(at => IsHand(other.GetPixelv(at)) && IsNear(other.GetPixelv(at))).ShouldBeTrue($"{name} near hand, {pose}");
                Pixels().Any(at => IsHand(drawn.GetPixelv(at)) && IsNear(drawn.GetPixelv(at))).ShouldBe(near.Contains(pose), $"{name} drawn hand, {pose}");
                other.GetUsedRect().End.Y.ShouldBe(drawn.GetUsedRect().End.Y, $"{name} feet, {pose}");
                int[] rows = [.. Enumerable.Range(0, 96).Where(y => Enumerable.Range(0, 128).Any(x => other.GetPixel(x, y).A8 > 0))];
                rows.Length.ShouldBe(rows[^1] - rows[0] + 1, $"{name} frame {pose} has a detached piece");
            }
        }
    }

    /// <summary>
    /// Each weapon slung on the back is drawn upright and then tipped further forward walking and again sprinting: its
    /// upper end comes round the further each time.
    /// </summary>
    [Test]
    public void TipsEverySlungWeaponForwardWithTheBack()
    {
        foreach (Weapon weapon in Enum.GetValues<Weapon>().Where(weapon => weapon != Weapon.None && weapon.StowsOnBack))
        {
            using Image sheet = GD.Load<Texture2D>($"res://Assets/Hero/Stow{weapon}.png").GetImage();
            sheet.GetSize().ShouldBe(new Vector2I(2 * PlayerSheet.StowCell, 3 * PlayerSheet.StowCell), weapon.ToString());
            double[] forward = [.. Enumerable.Range(0, 3).Select(lean =>
            {
                using Image picture = sheet.GetRegion(new Rect2I(0, lean * PlayerSheet.StowCell, PlayerSheet.StowCell, PlayerSheet.StowCell));
                Vector2I[] solid = [.. Enumerable.Range(0, 96).SelectMany(x => Enumerable.Range(0, 96).Select(y => new Vector2I(x, y))).Where(at => picture.GetPixelv(at).A8 > 0)];
                double middleX = solid.Average(at => at.X);
                double middleY = solid.Average(at => at.Y);

                // The direction the picture is longest in, taken upwards.
                double angle = 0.5 * Math.Atan2(
                    2 * solid.Sum(at => (at.X - middleX) * (at.Y - middleY)),
                    solid.Sum(at => (at.X - middleX) * (at.X - middleX)) - solid.Sum(at => (at.Y - middleY) * (at.Y - middleY)));
                return Math.Sin(angle) > 0 ? -Math.Cos(angle) : Math.Cos(angle);
            })];

            forward[0].ShouldBeLessThan(0, weapon.ToString());
            forward[1].ShouldBeGreaterThan(forward[0] + 0.1, weapon.ToString());
            forward[2].ShouldBeGreaterThan(forward[1] + 0.1, weapon.ToString());
        }
    }

    /// <summary>A rider keeps the standing figure above the waist and sits below it.</summary>
    [Test]
    [Timeout(60000)]
    public async Task SeatsARiderInEveryOutfit()
    {
        Outfitter outfitter = new(new HeroComposer(new Palette(), new BowSketch()), Services());
        foreach ((BodyType body, Outfit outfit) in Enum.GetValues<BodyType>().SelectMany(body => Enum.GetValues<Outfit>().Where(outfit => outfit.Fits(body)).Select(outfit => (body, outfit))))
        {
            Appearance look = new() { Body = body, Outfit = outfit, Weapon = Weapon.None };
            using Texture2D afoot = await outfitter.Dress(look);
            using Texture2D mounted = await outfitter.DressRider(look);
            using Image standing = afoot.GetImage();
            using Image seated = mounted.GetImage();
            Rect2I frame = new(0, 0, PlayerSheet.CellWidth, PlayerSheet.CellHeight);
            Rect2I above = new(0, 0, PlayerSheet.CellWidth, PlayerSheet.WaistLine - 4 - PlayerSheet.RiderRise);
            Rect2I raised = new(0, PlayerSheet.RiderRise, above.Size.X, above.Size.Y);

            seated.GetRegion(above).GetData().ShouldBe(standing.GetRegion(raised).GetData(), outfit.ToString());
            seated.GetRegion(frame).GetData().ShouldNotBe(standing.GetRegion(frame).GetData(), outfit.ToString());
            int lowest = seated.GetRegion(frame).GetUsedRect().End.Y;

            // Short of the bottom edge: boots that ran into it would have lost their soles.
            lowest.ShouldBeInRange(PlayerSheet.WaistLine + 12, PlayerSheet.CellHeight - 1, outfit.ToString());
        }
    }

    /// <summary>
    /// The mouth of the scabbard is on the figure in every pose of every body, on the belt below the head, and trails
    /// where the body is crouched or sprinting.
    /// </summary>
    [Test]
    public void HangsEveryScabbardFromTheBody()
    {
        Dictionary<string, IReadOnlyList<HipAnchor>> belts = new()
        {
            ["Tunic"] = HipAnchors.Tunic,
            ["Armor"] = HipAnchors.Armor,
            ["Robe"] = HipAnchors.Robe,
            ["Dress"] = HipAnchors.Dress,
        };
        foreach ((string name, IReadOnlyList<FrameAnchor> anchors) in Bodies)
        {
            using Image image = GD.Load<Texture2D>($"res://Assets/Hero/Body{name}.png").GetImage();
            IReadOnlyList<HipAnchor> hips = belts[name.Replace("Feminine", "", StringComparison.Ordinal)];
            hips.Count.ShouldBe(Poses, name);
            for (int frame = 0; frame < Poses; frame++)
            {
                Vector2I mouth = Corner(frame) + new Vector2I(anchors[frame].HeadX + hips[frame].X, anchors[frame].HeadY + hips[frame].Y);
                int row = frame / PlayerSheet.Columns;

                image.GetPixelv(mouth).A8.ShouldBeGreaterThan(0, $"{name} frame {frame}");
                hips[frame].Y.ShouldBeInRange(13, 23, $"{name} frame {frame}");
                if (row == PlayerSheet.CrouchRow || row == PlayerSheet.SprintRow)
                {
                    hips[frame].Trailing.ShouldBeTrue($"{name} frame {frame}");
                }
            }
        }
    }

    /// <summary>
    /// In every pose with the weapon put away, the near arm is in front of it. A scabbard on the near hip lies over the
    /// rest of the figure; on the far hip, or slung on the back, it shows only past the figure and over the far arm.
    /// </summary>
    [Test]
    [Timeout(60000)]
    public async Task LayersGearPutAwayByDepthInEveryPose()
    {
        Outfitter outfitter = new(new HeroComposer(new Palette(), new BowSketch()), Services());
        foreach ((BodyType body, Outfit outfit) in Enum.GetValues<BodyType>().SelectMany(body => Enum.GetValues<Outfit>().Where(outfit => outfit.Fits(body)).Select(outfit => (body, outfit))))
        {
            Appearance look = new() { Body = body, Outfit = outfit, Hair = HairStyle.Bald, Weapon = Weapon.None };
            using Image bare = (await outfitter.Dress(look)).GetImage();
            using Image hip = (await outfitter.Dress(look with { Weapon = Weapon.Sword })).GetImage();
            using Image back = (await outfitter.Dress(look with { Weapon = Weapon.Spear })).GetImage();
            string suffix = body == BodyType.Feminine ? "Feminine" : "";
            using Image art = GD.Load<Texture2D>($"res://Assets/Hero/Body{outfit}{suffix}.png").GetImage();
            bool coversFarArm = false;
            for (int pose = 0; pose < PlayerSheet.Stowed; pose++)
            {
                string which = $"{body} {outfit} pose {pose}";
                Vector2I source = Corner(pose);
                Vector2I near = Corner(PlayerSheet.Facing(PlayerSheet.Stowed + pose, true));
                Vector2I far = Corner(PlayerSheet.Facing(PlayerSheet.Stowed + pose, false));
                Vector2I[] nearArm = [.. Pixels().Where(at => IsNear(art.GetPixelv(source + at)))];
                Vector2I[] farArm = [.. Pixels().Where(at => IsFar(art.GetPixelv(source + at)))];
                Vector2I[] torso = [.. Pixels().Where(at => bare.GetPixelv(near + at).A8 > 0).Except(farArm)];

                nearArm.ShouldAllBe(at => hip.GetPixelv(near + at) == bare.GetPixelv(near + at), which);
                nearArm.ShouldAllBe(at => hip.GetPixelv(far + at) == bare.GetPixelv(far + at), which);
                torso.ShouldAllBe(at => hip.GetPixelv(far + at) == bare.GetPixelv(far + at), which);
                torso.ShouldAllBe(at => back.GetPixelv(near + at) == bare.GetPixelv(near + at), which);
                torso.ShouldContain(at => hip.GetPixelv(near + at) != bare.GetPixelv(near + at), which);
                Pixels().ShouldContain(at => hip.GetPixelv(far + at) != bare.GetPixelv(far + at), which);
                coversFarArm |= farArm.Any(at => hip.GetPixelv(far + at) != bare.GetPixelv(far + at));
            }

            coversFarArm.ShouldBeTrue($"{body} {outfit}");
        }
    }

    /// <summary>
    /// Every pose that shows the weapon hand marks it on the far side, but for the swings made with the near arm, where
    /// it is marked on the near side. Standing, both arms are marked.
    /// </summary>
    [Test]
    public void MarksEachArmByItsSide()
    {
        int[] swinging = [21, 22, 46, 54, 58, 73, 74, 75];
        foreach ((string name, _) in Bodies)
        {
            using Image image = GD.Load<Texture2D>($"res://Assets/Hero/Body{name}.png").GetImage();
            for (int pose = 0; pose < Poses; pose++)
            {
                Color[] hand = [.. Pixels().Select(at => image.GetPixelv(Corner(pose) + at)).Where(IsHand)];

                hand.ShouldAllBe(color => swinging.Contains(pose) ? IsNear(color) : IsFar(color), $"{name} pose {pose}");
            }

            Pixels().Count(at => IsNear(image.GetPixelv(at))).ShouldBeGreaterThan(20, name);
            Pixels().Count(at => IsFar(image.GetPixelv(at))).ShouldBeGreaterThan(10, name);
        }
    }

    /// <summary>
    /// A blow in mid-air is struck over the legs of the jump, then over those of the sprint, none planted as the
    /// standing swing has them.
    /// </summary>
    [Test]
    public void StrikesInMidAirOverJumpingLegs()
    {
        int[] legs = [.. Enumerable.Range(2, 3).Select(column => (PlayerSheet.JumpRow * PlayerSheet.Columns) + column), .. new[] { 1, 2, 0 }.Select(column => (PlayerSheet.SprintRow * PlayerSheet.Columns) + column)];
        foreach ((string name, IReadOnlyList<FrameAnchor> anchors) in Bodies)
        {
            using Image image = GD.Load<Texture2D>($"res://Assets/Hero/Body{name}.png").GetImage();
            for (int column = 0; column < PlayerSheet.Columns; column++)
            {
                FramePlan plan = PlayerSheet.Plan(PlayerSheet.AerialStart + column, Weapon.Sword);
                using Image struck = image.GetRegion(new Rect2I(column * 128, PlayerSheet.AerialRow * 96, 128, 96));
                using Image jumping = image.GetRegion(new Rect2I((legs[column] % 6) * 128, (legs[column] / 6) * 96, 128, 96));

                plan.Pose.ShouldBe((PlayerSheet.AerialRow * PlayerSheet.Columns) + column);
                (anchors[plan.Pose].HandX - anchors[plan.Pose].HeadX).ShouldBe(anchors[plan.Held!.Value].HandX - anchors[plan.Held.Value].HeadX, $"{name} hand, {column}");
                (anchors[plan.Pose].HandY - anchors[plan.Pose].HeadY).ShouldBe(anchors[plan.Held.Value].HandY - anchors[plan.Held.Value].HeadY, $"{name} hand, {column}");

                // Well under the belt, there is nothing but the legs. Color left in clear pixels by the import does not count.
                int under = anchors[legs[column]].HeadY + PlayerSheet.TorsoHeight + 6;
                Pixels().Where(at => at.Y >= under && (struck.GetPixelv(at).A8 > 0 || jumping.GetPixelv(at).A8 > 0))
                    .ShouldAllBe(at => struck.GetPixelv(at) == jumping.GetPixelv(at), $"{name} legs, {column}");
            }
        }
    }

    /// <summary>The player's sprite is cut the way the sheet is laid out.</summary>
    [Test]
    public void CutsThePlayerSpriteToTheSheet()
    {
        Player player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        Sprite2D sprite = player.GetNode<Sprite2D>("Sprite");

        sprite.Hframes.ShouldBe(PlayerSheet.Columns);
        sprite.Vframes.ShouldBe(PlayerSheet.Rows);
        sprite.Offset.ShouldBe(-PlayerSheet.Feet);
        player.Free();
    }

    private int Poses => PlayerSheet.Columns * PlayerSheet.PoseRows;

    // The pixels of a look, with nothing of it left behind for the engine to release at exit.
    private async Task<byte[]> Dressed(Outfitter outfitter, Appearance look)
    {
        using Texture2D texture = await outfitter.Dress(look);
        using Image image = texture.GetImage();
        return image.GetData();
    }

    // Every point of a frame.
    private IEnumerable<Vector2I> Pixels()
        => Enumerable.Range(0, 96).SelectMany(y => Enumerable.Range(0, 128).Select(x => new Vector2I(x, y)));

    // Every body sheet by the rest of its file name, each pair of figures sharing one set of anchors.
    private IEnumerable<(string Name, IReadOnlyList<FrameAnchor> Anchors)> Bodies
        => new (string Name, IReadOnlyList<FrameAnchor> Anchors)[]
        {
            ("Tunic", BodyAnchors.Tunic), ("Armor", BodyAnchors.Armor), ("Robe", BodyAnchors.Robe), ("Dress", BodyAnchors.Dress),
        }.SelectMany(body => new[] { body, (body.Name + "Feminine", body.Anchors) });

    private PixelImage Art(string key)
    {
        Image image = GD.Load<Texture2D>($"res://Assets/Hero/{key}.png").GetImage();
        image.Convert(Image.Format.Rgba8);
        return new PixelImage(image.GetWidth(), image.GetHeight(), image.GetData());
    }

    private bool IsHand(Color color) => color.A8 == 254 && color.R8 == 160;

    private bool IsNear(Color color) => color.A8 == 253 || (color.A8 == 254 && color.B8 == 254);

    private bool IsFar(Color color) => color.A8 == 252 || (color.A8 == 254 && color.B8 == 253);

    private Vector2I Corner(int frame)
        => new((frame % PlayerSheet.Columns) * PlayerSheet.CellWidth, (frame / PlayerSheet.Columns) * PlayerSheet.CellHeight);

    // The levels of every pixel marked as flushed skin.
    private IEnumerable<int> Flushed(Image cell)
        => Enumerable.Range(0, cell.GetHeight())
            .SelectMany(y => Enumerable.Range(0, cell.GetWidth()).Select(x => cell.GetPixel(x, y)))
            .Where(color => color.A8 == 254 && color.R8 == 240)
            .Select(color => color.G8);

    private IServiceProvider Services()
    {
        ServiceCollection services = new();
        foreach (FieldInfo field in typeof(TextureKeys).GetFields(BindingFlags.NonPublic | BindingFlags.Static))
        {
            string key = (string)field.GetRawConstantValue()!;
            Mock<IAsset<Texture2D>> asset = new Mock<IAsset<Texture2D>>();
            asset.Setup(a => a.Load()).Returns(Task.FromResult(GD.Load<Texture2D>($"res://Assets/Hero/{key}.png")));
            services.AddKeyedSingleton(key, asset.Object);
        }

        return services.BuildServiceProvider();
    }
}
