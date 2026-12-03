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
/// 4 weapon hand, 5 hair) and green is its shade level. Every other pixel is drawn as it is.
/// </remarks>
internal sealed class HeroComposer(IPalette palette) : IHeroComposer
{
    private readonly byte markerAlpha = 254;
    private readonly int handZone = 4;

    /// <inheritdoc />
    public PixelImage Compose(Appearance appearance, HeroLayers layers)
    {
        int width = PlayerSheet.CellWidth * PlayerSheet.Columns;
        int height = PlayerSheet.CellHeight * PlayerSheet.Rows;
        byte[] canvas = new byte[width * height * 4];
        Color[] zones = Zones(appearance);
        IReadOnlyList<FrameAnchor> anchors = Anchors(appearance.Outfit);
        int hairCut = HairCut(appearance.Hat);

        for (int frame = 0; frame < anchors.Count; frame++)
        {
            int column = frame % PlayerSheet.Columns;
            int row = frame / PlayerSheet.Columns;
            FrameAnchor anchor = anchors[frame];
            Rect2I cell = new(column * PlayerSheet.CellWidth, row * PlayerSheet.CellHeight, PlayerSheet.CellWidth, PlayerSheet.CellHeight);
            Vector2I head = cell.Position + new Vector2I(anchor.HeadX, anchor.HeadY) - PlayerSheet.PartAnchor;
            Vector2I hand = cell.Position + new Vector2I(anchor.HandX, anchor.HandY) - PlayerSheet.WeaponGrip;
            Rect2I weaponFrame = new(column * PlayerSheet.WeaponCell, row * PlayerSheet.WeaponCell, PlayerSheet.WeaponCell, PlayerSheet.WeaponCell);

            bool behind = Behind(row, column);
            if (layers.Weapon is PixelImage back && behind)
            {
                Draw(canvas, width, cell, back, weaponFrame, hand, zones);
            }

            if (layers.Seat is PixelImage seat)
            {
                // A rider keeps the body above the waist; the legs are swapped for seated ones.
                int waist = Math.Min(anchor.HeadY + PlayerSheet.TorsoHeight, PlayerSheet.CellHeight);
                Draw(canvas, width, new Rect2I(cell.Position, new Vector2I(cell.Size.X, waist)), layers.Body, cell, cell.Position, zones);
                Vector2I hip = cell.Position + new Vector2I(Hip(layers.Body, cell, waist, anchor.HeadX), waist) - PlayerSheet.SeatHip;
                Draw(canvas, width, cell, seat, new Rect2I(0, 0, seat.Width, seat.Height), hip, zones);
            }
            else
            {
                Draw(canvas, width, cell, layers.Body, cell, cell.Position, zones);
            }

            if (layers.Hair is PixelImage hair)
            {
                Draw(canvas, width, cell, hair, new Rect2I(0, hairCut, hair.Width, hair.Height - hairCut), head + new Vector2I(0, hairCut), zones);
            }

            if (layers.Hat is PixelImage hat)
            {
                Draw(canvas, width, cell, hat, new Rect2I(0, 0, hat.Width, hat.Height), head, zones);
            }

            if (layers.Weapon is PixelImage front && !behind)
            {
                Draw(canvas, width, cell, front, weaponFrame, hand, zones);

                // The fist goes back on top so that it wraps the grip.
                Draw(canvas, width, cell, layers.Body, cell, cell.Position, zones, handZone);
            }
        }

        return new PixelImage(width, height, canvas);
    }

    // The weapon hand is the far one: its weapon passes behind the body when swung back or carried in a sprint,
    // as does any weapon wound up behind the head.
    private bool Behind(int row, int column)
        => (row == PlayerSheet.AttackRow && column == 2)
            || (row == PlayerSheet.ComboRow && column == 5)
            || (row == PlayerSheet.RunRow && column >= PlayerSheet.Columns / 2)
            || row == PlayerSheet.SprintRow;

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

    private void Draw(Span<byte> canvas, int canvasWidth, Rect2I clip, PixelImage image, Rect2I source, Vector2I at, Color[] zones, int? onlyZone = null)
    {
        ReadOnlySpan<byte> pixels = image.Pixels.Span;
        for (int y = 0; y < source.Size.Y; y++)
        {
            for (int x = 0; x < source.Size.X; x++)
            {
                Vector2I target = at + new Vector2I(x, y);
                if (!clip.HasPoint(target))
                {
                    continue;
                }

                int from = (((source.Position.Y + y) * image.Width) + source.Position.X + x) * 4;
                byte alpha = pixels[from + 3];
                bool marker = alpha == markerAlpha;
                int zone = marker ? pixels[from] / 40 : 0;
                if (alpha == 0 || (onlyZone is int wanted && zone != wanted))
                {
                    continue;
                }

                int to = ((target.Y * canvasWidth) + target.X) * 4;
                if (marker)
                {
                    Color color = palette.Shade(zones[zone], pixels[from + 1]);
                    canvas[to] = (byte)color.R8;
                    canvas[to + 1] = (byte)color.G8;
                    canvas[to + 2] = (byte)color.B8;
                }
                else
                {
                    pixels.Slice(from, 3).CopyTo(canvas.Slice(to, 3));
                }

                canvas[to + 3] = 255;
            }
        }
    }
}
