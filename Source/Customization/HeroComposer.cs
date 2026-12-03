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
/// </remarks>
internal sealed class HeroComposer(IPalette palette) : IHeroComposer
{
    private readonly byte markerAlpha = 254;
    private readonly int handZone = 4;
    private readonly int flushZone = 6;

    /// <inheritdoc />
    public PixelImage Compose(Appearance appearance, HeroLayers layers)
    {
        int width = PlayerSheet.CellWidth * PlayerSheet.Columns;
        int height = PlayerSheet.CellHeight * PlayerSheet.Rows;
        byte[] canvas = new byte[width * height * 4];
        Color[] zones = Zones(appearance);
        IReadOnlyList<FrameAnchor> anchors = Anchors(appearance.Outfit);
        int hairCut = HairCut(appearance.Hat);
        bool onBack = appearance.Weapon.StowsOnBack;

        for (int frame = 0; frame < PlayerSheet.Frames; frame++)
        {
            FramePlan plan = PlayerSheet.Plan(frame, appearance.Weapon);
            FrameAnchor anchor = anchors[plan.Pose];
            Rect2I cell = Cell(frame);
            Rect2I pose = Cell(plan.Pose);
            int waist = Math.Min(anchor.HeadY + PlayerSheet.TorsoHeight, PlayerSheet.CellHeight);
            int middle = Hip(layers.Body, pose, waist, anchor.HeadX);

            // A figure joined from two poses has the upper one moved to sit on the lower one's waist.
            Vector2I shift = plan.Pose == plan.Legs
                ? Vector2I.Zero
                : new Vector2I(
                    Hip(layers.Body, Cell(plan.Legs), anchors[plan.Legs].HeadY + PlayerSheet.TorsoHeight, anchors[plan.Legs].HeadX) - middle,
                    anchors[plan.Legs].HeadY - anchor.HeadY);
            Vector2I crown = new Vector2I(anchor.HeadX, anchor.HeadY) + shift;
            Vector2I head = cell.Position + crown - PlayerSheet.PartAnchor;
            Vector2I hand = cell.Position + new Vector2I(anchor.HandX, anchor.HandY) + shift - PlayerSheet.WeaponGrip;

            // A weapon on the back hangs from the spine at the chest, a scabbard from the belt toward the front.
            Vector2I stowed = onBack
                ? new Vector2I(((anchor.HeadX + middle) / 2) + shift.X - 5, crown.Y + 17)
                : new Vector2I(middle + shift.X + 3, crown.Y + 21);
            Vector2I stow = cell.Position + stowed - (Vector2I.One * (PlayerSheet.StowCell / 2));
            Rect2I stowFrame = new(plan.Held is null ? 0 : PlayerSheet.StowCell, 0, PlayerSheet.StowCell, PlayerSheet.StowCell);

            if (layers.Stow is PixelImage slung && onBack)
            {
                Draw(canvas, width, cell, slung, stowFrame, stow, zones);
            }

            if (layers.Weapon is PixelImage back && plan.Behind && plan.Held is int hidden)
            {
                Draw(canvas, width, cell, back, WeaponFrame(hidden), hand, zones);
            }

            if (layers.Seat is PixelImage seat)
            {
                // A rider keeps the body above the waist; the legs are swapped for seated ones.
                Draw(canvas, width, cell, layers.Body, new Rect2I(pose.Position, new Vector2I(pose.Size.X, waist)), cell.Position + shift, zones);
                Vector2I hip = cell.Position + shift + new Vector2I(middle, waist) - PlayerSheet.SeatHip;
                Draw(canvas, width, cell, seat, new Rect2I(0, 0, seat.Width, seat.Height), hip, zones);
            }
            else if (plan.Pose != plan.Legs)
            {
                int cut = Math.Min(anchors[plan.Legs].HeadY + PlayerSheet.TorsoHeight, PlayerSheet.CellHeight);
                Rect2I legs = Cell(plan.Legs);
                Draw(canvas, width, cell, layers.Body, new Rect2I(legs.Position + new Vector2I(0, cut), new Vector2I(legs.Size.X, legs.Size.Y - cut)), cell.Position + new Vector2I(0, cut), zones);
                Draw(canvas, width, cell, layers.Body, new Rect2I(pose.Position, new Vector2I(pose.Size.X, waist)), cell.Position + shift, zones);
            }
            else
            {
                Draw(canvas, width, cell, layers.Body, pose, cell.Position, zones);
            }

            if (layers.Hair is PixelImage hair)
            {
                Draw(canvas, width, cell, hair, new Rect2I(0, hairCut, hair.Width, hair.Height - hairCut), head + new Vector2I(0, hairCut), zones);
            }

            if (layers.Hat is PixelImage hat)
            {
                Draw(canvas, width, cell, hat, new Rect2I(0, 0, hat.Width, hat.Height), head, zones);
            }

            if (layers.Stow is PixelImage hung && !onBack)
            {
                Draw(canvas, width, cell, hung, stowFrame, stow, zones);
                if (plan.Gripping)
                {
                    Draw(canvas, width, cell, layers.Body, pose, cell.Position + shift, zones, handZone);
                }
            }

            if (layers.Weapon is PixelImage front && !plan.Behind && plan.Held is int shown)
            {
                Draw(canvas, width, cell, front, WeaponFrame(shown), hand, zones);

                // The fist goes back on top so that it wraps the grip.
                Draw(canvas, width, cell, layers.Body, pose, cell.Position + shift, zones, handZone);
            }
        }

        return new PixelImage(width, height, canvas);
    }

    private Rect2I Cell(int frame)
        => new((frame % PlayerSheet.Columns) * PlayerSheet.CellWidth, (frame / PlayerSheet.Columns) * PlayerSheet.CellHeight, PlayerSheet.CellWidth, PlayerSheet.CellHeight);

    private Rect2I WeaponFrame(int frame)
        => new((frame % PlayerSheet.Columns) * PlayerSheet.WeaponCell, (frame / PlayerSheet.Columns) * PlayerSheet.WeaponCell, PlayerSheet.WeaponCell, PlayerSheet.WeaponCell);

    // The middle of the clothing just above the waist, which is where the legs join.
    private int Hip(PixelImage body, Rect2I cell, int waist, int otherwise)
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

    // This runs for every pixel of every layer of every frame, so the clipping is worked out once and runs of clear
    // pixels, which most of the art is, are skipped whole.
    private void Draw(Span<byte> canvas, int canvasWidth, Rect2I clip, PixelImage image, Rect2I source, Vector2I at, Color[] zones, int? onlyZone = null)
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
                if (alpha == 0 || (onlyZone is int wanted && zone != wanted))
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
