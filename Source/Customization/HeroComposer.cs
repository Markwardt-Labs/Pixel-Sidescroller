namespace Markwardt.PixelSidescroller;

/// <summary>Stacks and colors the layers of an appearance into one animation sheet.</summary>
internal interface IHeroComposer
{
    /// <summary>Builds the sheet.</summary>
    /// <param name="appearance">The choices, which decide the colors and how the layers meet.</param>
    /// <param name="layers">The art for those choices.</param>
    /// <returns>A sheet laid out as <see cref="PlayerSheet"/> describes.</returns>
    PixelImage Compose(Appearance appearance, HeroLayers layers);
}

/// <inheritdoc cref="IHeroComposer" />
/// <remarks>
/// A pixel with alpha 254 is a marker: red / 40 names what it is (1 skin, 2 outfit color, 3 trim color,
/// 4 weapon hand, 5 hair, 6 flushed skin) and green is its shade level. Every other pixel is drawn as it is.
/// A marker with blue 254, and any other pixel with alpha 253, is part of the outer arm where it can cross a scabbard
/// at the hip. The scabbard hangs between that arm and the body, from the point of the belt that
/// <see cref="HipAnchors"/> gives for the pose: facing right the arm lies over it, and facing left it lies over the arm,
/// with the rest of the body over it. The art of a blade put away has a second row, for the poses
/// where it trails.
/// </remarks>
internal sealed class HeroComposer(IPalette palette) : IHeroComposer
{
    private readonly byte markerAlpha = 254;
    private readonly byte armAlpha = 253;
    private readonly byte armBlue = 254;
    private readonly int handZone = 4;
    private readonly int flushZone = 6;

    /// <inheritdoc />
    public PixelImage Compose(Appearance appearance, HeroLayers layers)
    {
        int width = PlayerSheet.CellWidth * PlayerSheet.Columns;
        int height = PlayerSheet.CellHeight * PlayerSheet.Rows;
        byte[] canvas = new byte[width * height * 4];
        Color[] zones = Zones(appearance);
        bool atHip = layers.Stow is not null && !appearance.Weapon.StowsOnBack;
        for (int frame = 0; frame < PlayerSheet.Frames; frame++)
        {
            Figure(canvas, width, appearance, layers, zones, frame, true);
            if (atHip)
            {
                Figure(canvas, width, appearance, layers, zones, frame, false);
            }
        }

        // With nothing at one hip, a figure is the same from either side.
        if (!atHip)
        {
            canvas.AsSpan(0, canvas.Length / 2).CopyTo(canvas.AsSpan(canvas.Length / 2));
        }

        return new PixelImage(width, height, canvas);
    }

    // Near: whether this is the side a scabbard at the hip is seen on, which is the case facing right.
    private void Figure(byte[] canvas, int width, Appearance appearance, HeroLayers layers, Color[] zones, int frame, bool near)
    {
        IReadOnlyList<FrameAnchor> anchors = Anchors(appearance.Outfit);
        bool onBack = appearance.Weapon.StowsOnBack;
        FramePlan plan = PlayerSheet.Plan(frame, appearance.Weapon);
        FrameAnchor anchor = anchors[plan.Pose];
        Rect2I cell = Cell(PlayerSheet.Facing(frame, near));
        Vector2I origin = cell.Position - new Vector2I(0, layers.Seat is null ? 0 : PlayerSheet.RiderRise);
        Rect2I pose = Cell(plan.Pose);
        int waist = Math.Min(anchor.HeadY + PlayerSheet.TorsoHeight, PlayerSheet.CellHeight);
        int middle = Middle(layers.Body, pose, waist, anchor.HeadX);
        int overlap = plan.Pose != plan.Legs && plan.Legs == PlayerSheet.IdleRow * PlayerSheet.Columns ? Overlap(appearance.Outfit) : 0;

        // A figure joined from two poses has the upper one moved to sit on the lower one's waist.
        Vector2I shift = plan.Pose == plan.Legs
            ? Vector2I.Zero
            : new Vector2I(
                Middle(layers.Body, Cell(plan.Legs), anchors[plan.Legs].HeadY + PlayerSheet.TorsoHeight, anchors[plan.Legs].HeadX) - middle,
                anchors[plan.Legs].HeadY - anchor.HeadY);
        Vector2I crown = new Vector2I(anchor.HeadX, anchor.HeadY) + shift;
        Vector2I head = origin + crown - PlayerSheet.PartAnchor;
        Vector2I hand = origin + new Vector2I(anchor.HandX, anchor.HandY) + shift - PlayerSheet.WeaponGrip;

        // A weapon on the back hangs from the spine at the chest, a scabbard from the belt.
        HipAnchor hip = Hips(appearance.Outfit)[plan.Pose];
        Vector2I stowed = onBack
            ? new Vector2I(((anchor.HeadX + middle) / 2) + shift.X - 5, crown.Y + 17)
            : crown + new Vector2I(hip.X, hip.Y);
        Vector2I stow = origin + stowed - (Vector2I.One * (PlayerSheet.StowCell / 2));
        Rect2I stowFrame = new(
            plan.Held is null ? 0 : PlayerSheet.StowCell,
            !onBack && hip.Trailing ? PlayerSheet.StowCell : 0,
            PlayerSheet.StowCell,
            PlayerSheet.StowCell);
        bool behind = plan.Behind || (plan.Pulling && !near);

        // Whatever is on the far side of the body goes down first.
        if (layers.Stow is PixelImage under && (onBack || !near))
        {
            Draw(canvas, width, cell, under, stowFrame, stow, zones);
        }

        if (layers.Weapon is PixelImage back && behind && plan.Held is int hidden)
        {
            Draw(canvas, width, cell, back, WeaponFrame(hidden), hand, zones);
        }

        if (layers.Seat is PixelImage seat)
        {
            // A rider keeps the body above the waist; the legs are swapped for seated ones.
            Draw(canvas, width, cell, layers.Body, new Rect2I(pose.Position, new Vector2I(pose.Size.X, waist)), origin + shift, zones);
            Vector2I seated = origin + shift + new Vector2I(middle, waist) - PlayerSheet.SeatHip;
            Draw(canvas, width, cell, seat, new Rect2I(0, 0, seat.Width, seat.Height), seated, zones);
        }
        else if (plan.Pose != plan.Legs)
        {
            int cut = Math.Min(anchors[plan.Legs].HeadY + PlayerSheet.TorsoHeight + overlap, PlayerSheet.CellHeight);
            Rect2I legs = Cell(plan.Legs);
            Draw(canvas, width, cell, layers.Body, new Rect2I(legs.Position + new Vector2I(0, cut), new Vector2I(legs.Size.X, legs.Size.Y - cut)), origin + new Vector2I(0, cut), zones);
            Draw(canvas, width, cell, layers.Body, new Rect2I(pose.Position, new Vector2I(pose.Size.X, waist + overlap)), origin + shift, zones);
        }
        else
        {
            Draw(canvas, width, cell, layers.Body, pose, origin, zones);
        }

        // A rider's hand hangs below the waist, over the seated legs.
        if (layers.Seat is not null)
        {
            Draw(canvas, width, cell, layers.Body, pose, origin + shift, zones, onlyArm: true);
        }

        // Facing left the scabbard is in the background, still between the body and that arm, which is now behind it.
        if (!near && !onBack && layers.Stow is PixelImage crossing)
        {
            foreach ((Rect2I source, Vector2I at) in Showing())
            {
                Draw(canvas, width, cell, crossing, stowFrame, stow, zones, behindArm: (layers.Body, source, at));
                if (plan.Pulling && layers.Weapon is PixelImage drawn && plan.Held is int blade)
                {
                    Draw(canvas, width, cell, drawn, WeaponFrame(blade), hand, zones, behindArm: (layers.Body, source, at));
                }
            }
        }

        bool wielded = false;
        if (near && !onBack && layers.Stow is PixelImage hung)
        {
            Draw(canvas, width, cell, hung, stowFrame, stow, zones);
            if (plan.Gripping)
            {
                Draw(canvas, width, cell, layers.Body, pose, origin + shift, zones, handZone);
            }

            if (plan.Pulling)
            {
                Wield();
                wielded = true;
            }

            // The outer arm goes back over the scabbard, and over whatever is coming out of it.
            bool whole = layers.Seat is not null || plan.Pose == plan.Legs;
            Rect2I upper = whole ? pose : new Rect2I(pose.Position, new Vector2I(pose.Size.X, waist + overlap));
            Draw(canvas, width, cell, layers.Body, upper, origin + shift, zones, onlyArm: true);
        }

        if (layers.Hair is PixelImage hair)
        {
            int cut = HairCut(appearance.Hat);

            // A style that would be left hanging in the air by the cut has a picture of its own for wearing a hat.
            int worn = cut > 0 && hair.Width >= PlayerSheet.PartCell * 2 ? PlayerSheet.PartCell : 0;
            Rect2I shown = new(worn, cut, Math.Min(hair.Width, PlayerSheet.PartCell), hair.Height - cut);
            Draw(canvas, width, cell, hair, shown, head + new Vector2I(0, cut), zones);
        }

        if (layers.Hat is PixelImage hat)
        {
            Draw(canvas, width, cell, hat, new Rect2I(0, 0, hat.Width, hat.Height), head, zones);
        }

        if (!behind && !wielded)
        {
            Wield();
        }

        // The parts of the body art that are on show, and where, which is where an outer arm can be.
        (Rect2I Source, Vector2I At)[] Showing()
        {
            if (layers.Seat is not null)
            {
                return [(pose, origin + shift)];
            }

            if (plan.Pose == plan.Legs)
            {
                return [(pose, origin)];
            }

            int cut = Math.Min(anchors[plan.Legs].HeadY + PlayerSheet.TorsoHeight + overlap, PlayerSheet.CellHeight);
            Rect2I legs = Cell(plan.Legs);
            return
            [
                (new Rect2I(pose.Position, new Vector2I(pose.Size.X, waist + overlap)), origin + shift),
                (new Rect2I(legs.Position + new Vector2I(0, cut), new Vector2I(legs.Size.X, legs.Size.Y - cut)), origin + new Vector2I(0, cut)),
            ];
        }

        void Wield()
        {
            if (layers.Weapon is PixelImage front && plan.Held is int shown)
            {
                Draw(canvas, width, cell, front, WeaponFrame(shown), hand, zones);

                // The fist goes back on top so that it wraps the grip.
                Draw(canvas, width, cell, layers.Body, pose, origin + shift, zones, handZone);
            }
        }
    }

    private Rect2I Cell(int frame)
        => new((frame % PlayerSheet.Columns) * PlayerSheet.CellWidth, (frame / PlayerSheet.Columns) * PlayerSheet.CellHeight, PlayerSheet.CellWidth, PlayerSheet.CellHeight);

    private Rect2I WeaponFrame(int frame)
        => new((frame % PlayerSheet.Columns) * PlayerSheet.WeaponCell, (frame / PlayerSheet.Columns) * PlayerSheet.WeaponCell, PlayerSheet.WeaponCell, PlayerSheet.WeaponCell);

    // The middle of the clothing just above the waist, which is where the legs join.
    private int Middle(PixelImage body, Rect2I cell, int waist, int otherwise)
    {
        ReadOnlySpan<byte> pixels = body.Pixels.Span;
        int sum = 0;
        int count = 0;
        for (int y = Math.Max(waist - 4, 0); y < waist; y++)
        {
            for (int x = 0; x < cell.Size.X; x++)
            {
                int at = (((cell.Position.Y + y) * body.Width) + cell.Position.X + x) * 4;
                if (pixels[at + 3] == markerAlpha && pixels[at] / 40 is 2 or 3)
                {
                    sum += x;
                    count++;
                }
            }
        }

        return count == 0 ? otherwise : sum / count;
    }

    private Color[] Zones(Appearance appearance)
    {
        Color skin = palette.Of(appearance.Skin);
        Color hand = appearance.Outfit == Outfit.Armor ? Color.Color8(150, 152, 164) : skin;
        return [default, skin, palette.Of(appearance.OutfitColor), palette.Of(appearance.TrimColor), hand, palette.Of(appearance.HairColor)];
    }

    private IReadOnlyList<FrameAnchor> Anchors(Outfit outfit)
        => outfit switch
        {
            Outfit.Tunic => BodyAnchors.Tunic,
            Outfit.Armor => BodyAnchors.Armor,
            Outfit.Robe => BodyAnchors.Robe,
            _ => BodyAnchors.Dress,
        };

    private IReadOnlyList<HipAnchor> Hips(Outfit outfit)
        => outfit switch
        {
            Outfit.Tunic => HipAnchors.Tunic,
            Outfit.Armor => HipAnchors.Armor,
            Outfit.Robe => HipAnchors.Robe,
            _ => HipAnchors.Dress,
        };

    // Standing legs have a hand hanging just below the waist, which would be a third one over another pose's upper
    // body: that body is kept this many rows further down. A plate skirt and a dress show none, and would gape.
    private int Overlap(Outfit outfit)
        => outfit switch
        {
            Outfit.Tunic => 2,
            Outfit.Robe => 3,
            _ => 0,
        };

    // How many rows from the top of the hair image the hat hides.
    private int HairCut(Hat hat)
        => hat switch
        {
            Hat.Wizard => PlayerSheet.PartAnchor.Y + 4,
            Hat.Bandana => PlayerSheet.PartAnchor.Y + 3,
            Hat.Straw or Hat.Feather => PlayerSheet.PartAnchor.Y + 1,
            Hat.Helmet => PlayerSheet.PartAnchor.Y + 4,
            _ => 0,
        };

    private bool IsArm(uint pixel)
    {
        byte alpha = (byte)(pixel >> 24);
        return alpha == armAlpha || (alpha == markerAlpha && (byte)(pixel >> 16) == armBlue);
    }

    // Whether a part of the body art, placed on the canvas, has its outer arm at a point of the canvas.
    private bool HasArm((PixelImage Body, Rect2I Source, Vector2I At) part, Vector2I point)
    {
        Vector2I within = point - part.At;
        if (within.X < 0 || within.Y < 0 || within.X >= part.Source.Size.X || within.Y >= part.Source.Size.Y)
        {
            return false;
        }

        Vector2I from = part.Source.Position + within;
        return IsArm(MemoryMarshal.Cast<byte, uint>(part.Body.Pixels.Span)[(from.Y * part.Body.Width) + from.X]);
    }

    // This runs for every pixel of every layer of every frame, so the clipping is worked out once and runs of clear
    // pixels, which most of the art is, are skipped whole. Given the outer arm that something passes in front of, only
    // what crosses that arm is drawn.
    private void Draw(Span<byte> canvas, int canvasWidth, Rect2I clip, PixelImage image, Rect2I source, Vector2I at, Color[] zones, int? onlyZone = null, bool onlyArm = false, (PixelImage Body, Rect2I Source, Vector2I At)? behindArm = null)
    {
        ReadOnlySpan<uint> pixels = MemoryMarshal.Cast<byte, uint>(image.Pixels.Span);
        Span<uint> target = MemoryMarshal.Cast<byte, uint>(canvas);
        int left = Math.Max(clip.Position.X - at.X, 0);
        int right = Math.Min(clip.End.X - at.X, source.Size.X);
        int bottom = Math.Min(clip.End.Y - at.Y, source.Size.Y);
        for (int y = Math.Max(clip.Position.Y - at.Y, 0); y < bottom && left < right; y++)
        {
            ReadOnlySpan<uint> row = pixels.Slice(((source.Position.Y + y) * image.Width) + source.Position.X + left, right - left);
            Span<uint> onto = target.Slice(((at.Y + y) * canvasWidth) + at.X + left, right - left);
            for (int x = row.IndexOfAnyExcept(0u); x >= 0 && x < row.Length; x++)
            {
                uint pixel = row[x];
                if (pixel == 0)
                {
                    int skip = row[x..].IndexOfAnyExcept(0u);
                    if (skip < 0)
                    {
                        break;
                    }

                    x += skip;
                    pixel = row[x];
                }

                // Bytes are red, green, blue and alpha, which a little-endian machine reads from the lowest up.
                byte alpha = (byte)(pixel >> 24);
                bool marker = alpha == markerAlpha;
                int zone = marker ? (byte)pixel / 40 : 0;
                if (alpha == 0 || (onlyZone is int wanted && zone != wanted) || (onlyArm && !IsArm(pixel)))
                {
                    continue;
                }

                if (behindArm is (PixelImage, Rect2I, Vector2I) crossed && !HasArm(crossed, new Vector2I(at.X + left + x, at.Y + y)))
                {
                    continue;
                }

                if (marker)
                {
                    int level = (byte)(pixel >> 8);
                    Color color = zone == flushZone ? palette.Flush(zones[1], level) : palette.Shade(zones[zone], level);
                    onto[x] = 0xFF000000u | ((uint)color.B8 << 16) | ((uint)color.G8 << 8) | (uint)color.R8;
                }
                else
                {
                    onto[x] = pixel | 0xFF000000u;
                }
            }
        }
    }
}
