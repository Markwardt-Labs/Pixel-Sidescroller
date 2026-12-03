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

        PixelImage result = new HeroComposer(palette).Compose(appearance, new HeroLayers { Body = body });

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

            PixelImage result = new HeroComposer(palette).Compose(appearance with { Skin = tone }, new HeroLayers { Body = body });

            Get(result, 0, 10, 20).ShouldBe(Rounded(palette.Flush(skin, 0)), tone.ToString());
            Get(result, 0, 11, 20).ShouldBe(Rounded(palette.Flush(skin, 1)), tone.ToString());
            Get(result, 0, 10, 20).ShouldNotBe(Rounded(skin), tone.ToString());
            Get(result, 0, 11, 20).ShouldNotBe(Get(result, 0, 10, 20), tone.ToString());
        }
    }

    /// <summary>The weapon is held in front of the body with the fist over it, except while wound up.</summary>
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

        PixelImage result = new HeroComposer(palette).Compose(appearance, new HeroLayers { Body = body, Weapon = weapon });

        Get(result, 0, idle.HandX, idle.HandY).ShouldBe(Rounded(palette.Of(SkinTone.Fair)));
        Get(result, 0, idle.HandX + 1, idle.HandY).ShouldBe(steel);
        Get(result, windUp, swing.HandX + 1, swing.HandY).ShouldBe(Color.Color8(9, 9, 9));
    }

    /// <summary>
    /// On the move the weapon passes behind the body, except a dagger on the run and a bow whose hand is forward.
    /// </summary>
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
                FrameAnchor anchor = BodyAnchors.Tunic[frame];
                Put(body, frame, anchor.HandX, anchor.HandY, cloth);
                int held = PlayerSheet.Plan(frame, kind).Held.ShouldNotBeNull();
                int x = ((held % PlayerSheet.Columns) * PlayerSheet.WeaponCell) + PlayerSheet.WeaponGrip.X;
                int y = ((held / PlayerSheet.Columns) * PlayerSheet.WeaponCell) + PlayerSheet.WeaponGrip.Y;
                Set(weapon, x, y, steel);
                Set(weapon, x + 1, y, steel);
            }

            PixelImage result = new HeroComposer(palette).Compose(appearance with { Weapon = kind }, new HeroLayers { Body = body, Weapon = weapon });

            foreach (int frame in frames)
            {
                FrameAnchor anchor = BodyAnchors.Tunic[frame];
                bool front = frame < sprint && (kind == Weapon.Dagger || (kind == Weapon.Bow && frame < run + (PlayerSheet.Columns / 2)));
                Get(result, frame, anchor.HandX, anchor.HandY).ShouldBe(front ? steel : cloth, $"{kind} frame {frame}");
                Get(result, frame, anchor.HandX + 1, anchor.HandY).ShouldBe(steel, $"{kind} frame {frame}");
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

        PixelImage bare = new HeroComposer(palette).Compose(appearance, layers);
        PixelImage hatted = new HeroComposer(palette).Compose(appearance with { Hat = Hat.Helmet }, layers);

        Get(bare, 0, x, top + 14).A.ShouldBe(1);
        Get(hatted, 0, x, top + 14).A.ShouldBe(0);
        Get(hatted, 0, x, top + 40).A.ShouldBe(1);
    }

    private PixelImage Image(int width, int height) => new(width, height, new byte[width * height * 4]);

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

    private void Put(PixelImage sheet, int frame, int x, int y, Color color)
        => Set(sheet, ((frame % PlayerSheet.Columns) * PlayerSheet.CellWidth) + x, ((frame / PlayerSheet.Columns) * PlayerSheet.CellHeight) + y, color);

    private Color Get(PixelImage sheet, int frame, int x, int y)
    {
        int at = (((((frame / PlayerSheet.Columns) * PlayerSheet.CellHeight) + y) * sheet.Width) + ((frame % PlayerSheet.Columns) * PlayerSheet.CellWidth) + x) * 4;
        ReadOnlySpan<byte> pixels = sheet.Pixels.Span;
        return Color.Color8(pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]);
    }
}
