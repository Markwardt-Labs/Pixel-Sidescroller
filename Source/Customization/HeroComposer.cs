namespace Markwardt.PixelSidescroller;

/// <summary>Stacks and colors the layers of an appearance into one animation sheet.</summary>
internal interface IHeroComposer
{
    /// <summary>Builds the sheet.</summary>
    /// <param name="appearance">The choices, which decide the colors and how the layers meet.</param>
    /// <param name="layers">The art for those choices.</param>
    /// <returns>A sheet laid out as <see cref="PlayerSheet"/> describes.</returns>
    PixelImage Compose(Appearance appearance, HeroLayers layers);

    /// <summary>Builds one picture of the character taking aim with a bow.</summary>
    /// <param name="appearance">The choices.</param>
    /// <param name="layers">The art for those choices, with <see cref="HeroLayers.Aim"/>.</param>
    /// <param name="shot">The aim.</param>
    /// <returns>One cell of the size of the sheet's frames.</returns>
    /// <exception cref="ArgumentException">The layers have no stance to aim from.</exception>
    PixelImage Aim(Appearance appearance, HeroLayers layers, BowShot shot);
}

/// <inheritdoc cref="IHeroComposer" />
/// <remarks>
/// A pixel with alpha 254 is a marker: red / 40 names what it is (1 skin, 2 outfit color, 3 trim color,
/// 4 weapon hand, 5 hair, 6 flushed skin) and green is its shade level. Every other pixel is drawn as it is.
/// The arms of the body art are marked by which side they are on: a marker by its blue (254 near, 253 far), any other
/// pixel by its alpha (253 near, 252 far). Parts are layered by the <see cref="HeroDepth"/> each is drawn at, not by
/// the order they are drawn in. A scabbard hangs from the point of the belt that <see cref="HipAnchors"/> gives for the
/// pose, and the art of a blade put away has a second row, for the poses where it trails. Facing right an armed figure
/// is built from the body art with the weapon in the near hand, and a weapon on the back takes the row of its art that
/// is slanted as far as the pose bends the back. Where the other hand is engaged the body is drawn from the art posed
/// for that, while every measurement is still taken from the plain art. A shield is held at the point
/// <see cref="ShieldAnchors"/> gives, behind the figure facing right and in front of it facing left, and otherwise
/// rides on the back. A bow aimed freely has no frames: its picture is the armless stance with arms and bow drawn onto
/// it by <see cref="IBowSketch"/>, at the same depths.
/// </remarks>
internal sealed class HeroComposer(IPalette palette, IBowSketch sketch) : IHeroComposer
{
    private readonly byte markerAlpha = 254;
    private readonly byte nearAlpha = 253;
    private readonly byte nearBlue = 254;
    private readonly byte farAlpha = 252;
    private readonly byte farBlue = 253;
    private readonly int handZone = 4;
    private readonly int flushZone = 6;
    private readonly int easedRows = 6;
    private readonly uint outline = 0xFF05070A;

    // How far a weapon on the back moves for each lean of the back: sprinting, the back is up and behind the head's reach.
    private readonly Vector2I[] slungShifts = [Vector2I.Zero, Vector2I.Zero, new(-6, -4)];

    /// <inheritdoc />
    public PixelImage Compose(Appearance appearance, HeroLayers layers)
    {
        int width = PlayerSheet.CellWidth * PlayerSheet.Columns;
        int height = PlayerSheet.CellHeight * PlayerSheet.Rows;
        byte[] canvas = new byte[width * height * 4];
        HeroDepth[] depths = new HeroDepth[width * height];
        Color[] zones = Zones(appearance);
        bool twoSided = appearance.Weapon != Weapon.None || appearance.Shield != Shield.None;
        for (int frame = 0; frame < PlayerSheet.Frames; frame++)
        {
            Figure(canvas, depths, width, appearance, layers, zones, frame, true);
            if (twoSided)
            {
                Figure(canvas, depths, width, appearance, layers, zones, frame, false);
            }
        }

        // Empty-handed, with nothing on either arm or at one hip, a figure is the same from either side.
        if (!twoSided)
        {
            canvas.AsSpan(0, canvas.Length / 2).CopyTo(canvas.AsSpan(canvas.Length / 2));
        }

        return new PixelImage(width, height, canvas);
    }

    /// <inheritdoc />
    public PixelImage Aim(Appearance appearance, HeroLayers layers, BowShot shot)
    {
        PixelImage body = layers.Aim ?? throw new ArgumentException("There is no stance to aim from.", nameof(layers));
        int width = PlayerSheet.CellWidth;
        int height = PlayerSheet.CellHeight;
        byte[] canvas = new byte[width * height * 4];
        HeroDepth[] depths = new HeroDepth[width * height];
        Color[] zones = Zones(appearance);
        Rect2I cell = new(0, 0, width, height);
        FrameAnchor anchor = Anchors(appearance.Outfit)[(PlayerSheet.BowRow * PlayerSheet.Columns) + 2];
        Vector2I crown = new(anchor.HeadX, anchor.HeadY);
        Vector2I origin = new(0, layers.Seat is null ? 0 : -PlayerSheet.RiderRise);
        Vector2I head = origin + crown - PlayerSheet.PartAnchor;
        int waist = Math.Min(anchor.HeadY + PlayerSheet.TorsoHeight, height);
        int middle = Middle(body, cell, waist, anchor.HeadX);

        void Put(PixelImage image, Rect2I source, Vector2I at, HeroDepth depth)
            => Draw(canvas, depths, width, cell, image, source, at, zones, depth, false, null, false);

        // A rider keeps the body above the waist.
        Put(body, new Rect2I(0, 0, width, layers.Seat is null ? height : waist), origin, HeroDepth.Body);
        if (layers.Hair is PixelImage hair)
        {
            int cut = HairCut(appearance.Hat);
            int worn = cut > 0 && hair.Width >= PlayerSheet.PartCell * 2 ? PlayerSheet.PartCell : 0;
            Put(hair, new Rect2I(worn, cut, Math.Min(hair.Width, PlayerSheet.PartCell), hair.Height - cut), head + new Vector2I(0, cut), HeroDepth.Hair);
        }

        if (layers.Hat is PixelImage hat)
        {
            Put(hat, new Rect2I(0, 0, hat.Width, hat.Height), head, HeroDepth.Hat);
        }

        // The weapon stays in the right hand, which is the near one facing right.
        BowLayers drawn = sketch.Draw(appearance, shot, crown);
        (HeroDepth holding, HeroDepth bow, HeroDepth fist, HeroDepth pulling) = shot.Near
            ? (HeroDepth.NearArm, HeroDepth.NearWeapon, HeroDepth.NearFist, HeroDepth.FarArm)
            : (HeroDepth.FarArm, HeroDepth.Weapon, HeroDepth.Fist, HeroDepth.NearArm);
        Put(drawn.BowArm, cell, origin, holding);
        Put(drawn.DrawArm, cell, origin, pulling);
        Put(drawn.DrawFist, cell, origin, pulling);
        Put(drawn.Bow, cell, origin, bow);
        Put(drawn.BowFist, cell, origin, fist);

        if (layers.Seat is PixelImage seat)
        {
            // Turned to shoot behind, everything above the saddle is mirrored about the waist.
            if (shot.Twisted)
            {
                Mirror(canvas, depths, width, middle);
            }

            Put(seat, new Rect2I(0, 0, seat.Width, seat.Height), origin + new Vector2I(middle, waist) - PlayerSheet.SeatHip, HeroDepth.Body);
        }

        return new PixelImage(width, height, canvas);
    }

    private void Mirror(byte[] canvas, HeroDepth[] depths, int width, int about)
    {
        Span<uint> pixels = MemoryMarshal.Cast<byte, uint>(canvas.AsSpan());
        uint[] before = pixels.ToArray();
        HeroDepth[] nearness = [.. depths];
        for (int at = 0; at < before.Length; at++)
        {
            int x = at % width;
            int from = (2 * about) - x;
            bool inside = from >= 0 && from < width;
            pixels[at] = inside ? before[at - x + from] : 0;
            depths[at] = inside ? nearness[at - x + from] : default;
        }
    }

    // Near: whether this is the side the right hand and a scabbard at the hip are seen on, which is the case facing right.
    private void Figure(byte[] canvas, HeroDepth[] depths, int width, Appearance appearance, HeroLayers layers, Color[] zones, int frame, bool near)
    {
        IReadOnlyList<FrameAnchor> anchors = Anchors(appearance.Outfit);
        bool onBack = appearance.Weapon.StowsOnBack;
        FramePlan plan = PlayerSheet.Plan(frame, appearance.Weapon, near, appearance.Shield != Shield.None);
        PixelImage body = plan.Braced && layers.Braced is PixelImage braced ? braced : layers.Body;
        FrameAnchor anchor = anchors[plan.Pose];
        Rect2I cell = Cell(PlayerSheet.Facing(frame, near));
        Vector2I origin = cell.Position - new Vector2I(0, layers.Seat is null ? 0 : PlayerSheet.RiderRise);
        Rect2I pose = Art(plan.Pose);
        int waist = Math.Min(anchor.HeadY + PlayerSheet.TorsoHeight, PlayerSheet.CellHeight);
        // Where the waist is is told by the drawn pose, whichever hand holds the weapon, so that both hang gear alike.
        int middle = Middle(layers.Body, Cell(plan.Pose), waist, anchor.HeadX);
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

        if (layers.Seat is PixelImage seat)
        {
            // A rider keeps the body above the waist; the legs are swapped for seated ones.
            Put(body, new Rect2I(pose.Position, new Vector2I(pose.Size.X, waist)), origin + shift, HeroDepth.Body, arms: true);
            Vector2I seated = origin + shift + new Vector2I(middle, waist) - PlayerSheet.SeatHip;
            Put(seat, new Rect2I(0, 0, seat.Width, seat.Height), seated, HeroDepth.Body);

            // A rider's near hand hangs below the waist, over the seated legs.
            Put(body, pose, origin + shift, HeroDepth.NearArm, onlyNear: true);
        }
        else if (plan.Pose != plan.Legs)
        {
            int cut = Math.Min(anchors[plan.Legs].HeadY + PlayerSheet.TorsoHeight + overlap, PlayerSheet.CellHeight);
            Rect2I legs = Art(plan.Legs);

            // Below the waist neither pose may be much wider than the waist itself, widening a pixel a row each side, so
            // that no stub or ledge of either sticks out at the join. The upper pose's rows there go down last.
            (int First, int Last)? torso = Extent(layers.Body, pose, waist - 1);
            int eased = torso is null ? 0 : Math.Min(easedRows, PlayerSheet.CellHeight - cut);
            for (int row = 0; row < eased; row++)
            {
                (int from, int to) = Eased(torso.GetValueOrDefault(), overlap + row);
                Trim(legs, from, to, cut + row, Vector2I.Zero);
            }

            Put(body, new Rect2I(legs.Position + new Vector2I(0, cut + eased), new Vector2I(legs.Size.X, legs.Size.Y - cut - eased)), origin + new Vector2I(0, cut + eased), HeroDepth.Body, arms: true);
            Put(body, new Rect2I(pose.Position, new Vector2I(pose.Size.X, waist + (torso is null ? overlap : 0))), origin + shift, HeroDepth.Body, arms: true);
            for (int row = 0; torso is not null && row < overlap && waist + row < PlayerSheet.CellHeight; row++)
            {
                (int from, int to) = Eased(torso.GetValueOrDefault(), row);
                Trim(pose, from - shift.X, to - shift.X, waist + row, shift);
            }

            // A hand that hangs below the join is left whole.
            Put(body, pose, origin + shift, HeroDepth.NearArm, onlyNear: true);
        }
        else
        {
            Put(body, pose, origin, HeroDepth.Body, arms: true);
        }

        if (layers.Stow is PixelImage stowed)
        {
            // A weapon on the back hangs from the spine at the chest, a scabbard from the belt.
            HipAnchor hip = Hips(appearance.Outfit)[plan.Pose];
            int lean = PlayerSheet.Lean(plan.Pose);
            Vector2I hung = onBack
                ? new Vector2I(((anchor.HeadX + middle) / 2) + shift.X - 5, crown.Y + 17) + slungShifts[lean]
                : crown + new Vector2I(hip.X, hip.Y);
            // The art of a weapon on the back has a row for each lean of the back, that of a blade one for trailing.
            int row = onBack ? lean : hip.Trailing ? 1 : 0;
            Rect2I source = new(
                plan.Held is null ? 0 : PlayerSheet.StowCell,
                row * PlayerSheet.StowCell,
                PlayerSheet.StowCell,
                PlayerSheet.StowCell);
            Put(stowed, source, origin + hung - (Vector2I.One * (PlayerSheet.StowCell / 2)), onBack || !near ? HeroDepth.FarGear : HeroDepth.NearGear);
        }

        if (layers.Shield is PixelImage shield)
        {
            int cellSize = PlayerSheet.ShieldCell;
            int lean = PlayerSheet.Lean(plan.Pose);

            // On the arm its face is out facing left and its back is what shows facing right; slung, it sits high on the
            // back with its rim showing past the shoulders.
            Vector2I centre = plan.Braced
                ? crown + ShieldAnchors.Hands[plan.Pose] + new Vector2I(near ? 5 : 1, 0)
                : new Vector2I(((anchor.HeadX + middle) / 2) + shift.X - 8, crown.Y + 19) + slungShifts[lean];
            int column = plan.Braced ? near ? 1 : 0 : 2 + lean;
            HeroDepth depth = !plan.Braced ? HeroDepth.FarGear : near ? HeroDepth.FarShield : HeroDepth.NearShield;
            Put(shield, new Rect2I(column * cellSize, 0, cellSize, cellSize), origin + centre - (Vector2I.One * (cellSize / 2)), depth);
        }

        if (layers.Hair is PixelImage hair)
        {
            int cut = HairCut(appearance.Hat);

            // A style that would be left hanging in the air by the cut has a picture of its own for wearing a hat.
            int worn = cut > 0 && hair.Width >= PlayerSheet.PartCell * 2 ? PlayerSheet.PartCell : 0;
            Rect2I shown = new(worn, cut, Math.Min(hair.Width, PlayerSheet.PartCell), hair.Height - cut);
            Put(hair, shown, head + new Vector2I(0, cut), HeroDepth.Hair);
        }

        if (layers.Hat is PixelImage hat)
        {
            Put(hat, new Rect2I(0, 0, hat.Width, hat.Height), head, HeroDepth.Hat);
        }

        // A hand on a weapon, put away or not, goes over it so that it wraps the grip.
        if (plan.Gripping)
        {
            Put(body, pose, origin + shift, HeroDepth.Reach, onlyZone: handZone);
        }

        if (layers.Weapon is PixelImage weapon && plan.Held is int held)
        {
            (HeroDepth blade, HeroDepth? fist) = plan switch
            {
                { NearHanded: true } => (HeroDepth.NearWeapon, (HeroDepth?)HeroDepth.NearFist),
                { Behind: true } => (HeroDepth.Behind, null),
                { Pulling: true } => (HeroDepth.FarGear, HeroDepth.Reach),
                _ => (HeroDepth.Weapon, HeroDepth.Fist),
            };
            Put(weapon, WeaponFrame(held), hand, blade);
            if (fist is HeroDepth wrapped)
            {
                Put(body, pose, origin + shift, wrapped, onlyZone: handZone);
            }
        }

        Rect2I Art(int shown) => Cell(plan.NearHanded ? shown + PlayerSheet.NearHandArt : shown);

        (int From, int To) Eased((int First, int Last) torso, int below)
            => (torso.First + shift.X - below - 1, torso.Last + shift.X + below + 1);

        // One row of a pose between two columns of it, with an outline wherever that cuts through the figure.
        void Trim(Rect2I from, int first, int last, int row, Vector2I moved)
        {
            first = Math.Max(first, 0);
            last = Math.Min(last, PlayerSheet.CellWidth - 1);
            Put(body, new Rect2I(from.Position + new Vector2I(first, row), new Vector2I(last - first + 1, 1)), origin + moved + new Vector2I(first, row), HeroDepth.Body, arms: true);
            foreach ((int beyond, int edge) in new[] { (first - 1, first), (last + 1, last) })
            {
                if (beyond >= 0 && beyond < PlayerSheet.CellWidth && Opaque(layers.Body, from.Position + new Vector2I(beyond, row)) && Opaque(layers.Body, from.Position + new Vector2I(edge, row)))
                {
                    Ink(canvas, depths, width, cell, origin + moved + new Vector2I(edge, row));
                }
            }
        }

        void Put(PixelImage image, Rect2I source, Vector2I at, HeroDepth depth, bool arms = false, int? onlyZone = null, bool onlyNear = false)
            => this.Draw(canvas, depths, width, cell, image, source, at, zones, depth, arms, onlyZone, onlyNear);
    }

    private bool Opaque(PixelImage image, Vector2I at) => image.Pixels.Span[(((at.Y * image.Width) + at.X) * 4) + 3] != 0;

    // How far across a row of a pose its body reaches, leaving the arms aside.
    private (int First, int Last)? Extent(PixelImage body, Rect2I cell, int row)
    {
        if (row < 0 || row >= cell.Size.Y)
        {
            return null;
        }

        ReadOnlySpan<uint> pixels = MemoryMarshal.Cast<byte, uint>(body.Pixels.Span).Slice(((cell.Position.Y + row) * body.Width) + cell.Position.X, cell.Size.X);
        int first = -1;
        int last = -1;
        for (int x = 0; x < pixels.Length; x++)
        {
            if (pixels[x] >> 24 != 0 && !IsNear(pixels[x]) && !IsFar(pixels[x]))
            {
                first = first < 0 ? x : first;
                last = x;
            }
        }

        return first < 0 ? null : (first, last);
    }

    // An outline pixel at the body's depth, over whatever of the body is already there.
    private void Ink(Span<byte> canvas, Span<HeroDepth> depths, int canvasWidth, Rect2I clip, Vector2I at)
    {
        int index = (at.Y * canvasWidth) + at.X;
        if (!clip.HasPoint(at) || depths[index] > HeroDepth.Body)
        {
            return;
        }

        depths[index] = HeroDepth.Body;
        MemoryMarshal.Cast<byte, uint>(canvas)[index] = outline;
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

    private bool IsNear(uint pixel) => IsMarked(pixel, nearAlpha, nearBlue);

    private bool IsFar(uint pixel) => IsMarked(pixel, farAlpha, farBlue);

    private bool IsMarked(uint pixel, byte raw, byte blue)
    {
        byte alpha = (byte)(pixel >> 24);
        return alpha == raw || (alpha == markerAlpha && (byte)(pixel >> 16) == blue);
    }

    // This runs for every pixel of every layer of every frame, so the clipping is worked out once and runs of clear
    // pixels, which most of the art is, are skipped whole. A pixel goes down only where nothing nearer is already, and
    // with arms the marked pixels of the body art take the depth of their arm in place of the one given.
    private void Draw(Span<byte> canvas, Span<HeroDepth> depths, int canvasWidth, Rect2I clip, PixelImage image, Rect2I source, Vector2I at, Color[] zones, HeroDepth depth, bool arms, int? onlyZone, bool onlyNear)
    {
        ReadOnlySpan<uint> pixels = MemoryMarshal.Cast<byte, uint>(image.Pixels.Span);
        Span<uint> target = MemoryMarshal.Cast<byte, uint>(canvas);
        int left = Math.Max(clip.Position.X - at.X, 0);
        int right = Math.Min(clip.End.X - at.X, source.Size.X);
        int bottom = Math.Min(clip.End.Y - at.Y, source.Size.Y);
        for (int y = Math.Max(clip.Position.Y - at.Y, 0); y < bottom && left < right; y++)
        {
            ReadOnlySpan<uint> row = pixels.Slice(((source.Position.Y + y) * image.Width) + source.Position.X + left, right - left);
            int start = ((at.Y + y) * canvasWidth) + at.X + left;
            Span<uint> onto = target.Slice(start, right - left);
            Span<HeroDepth> nearest = depths.Slice(start, right - left);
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
                if (alpha == 0 || (onlyZone is int wanted && zone != wanted) || (onlyNear && !IsNear(pixel)))
                {
                    continue;
                }

                HeroDepth own = !arms ? depth : IsNear(pixel) ? HeroDepth.NearArm : IsFar(pixel) ? HeroDepth.FarArm : depth;
                if (own < nearest[x])
                {
                    continue;
                }

                nearest[x] = own;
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
