namespace Markwardt.PixelSidescroller;

/// <summary>Draws the arms and bow of an archer in whole pixels, pointing any way.</summary>
internal interface IBowSketch
{
    /// <summary>Draws one picture's arms and bow, each on its own cell so that each can be layered.</summary>
    /// <param name="appearance">The outfit and figure, which decide the sleeves.</param>
    /// <param name="shot">The aim and draw.</param>
    /// <param name="head">The head anchor of the stance they are drawn onto.</param>
    /// <returns>The layers.</returns>
    BowLayers Draw(Appearance appearance, BowShot shot, Vector2I head);
}

/// <inheritdoc cref="IBowSketch" />
/// <remarks>
/// Pixels are written as the body art writes them: markers, colored later, for cloth and bare skin, and plain colors for
/// steel and the bow. The bow's shape at each stage is that of its weapon sheet held level.
/// </remarks>
internal sealed class BowSketch : IBowSketch
{
    private readonly int width = PlayerSheet.CellWidth;
    private readonly int height = PlayerSheet.CellHeight;

    // From the head anchor to the point the aim turns about, and from there along the aim to the grip.
    private readonly Vector2I pivot = new(1, 10);
    private readonly float arm = 19;

    // How far along the aim the string's middle and the drawing hand are at each stage, from the grip.
    private readonly float[] nocks = [-4, -11, -17, -4];
    private readonly float[] hands = [-4, -11, -17, -21];

    // One limb of the bow at each stage, as points along and across the aim, from its tip to the grip; the other mirrors it.
    private readonly Vector2[][] limbs =
    [
        [new(-3, 16), new(0, 11), new(2, 8), new(2, 0)],
        [new(-5, 16), new(-1, 11), new(2, 7), new(2, 0)],
        [new(-6, 16), new(-2, 12), new(2, 7), new(2, 0)],
        [new(-3, 16), new(0, 11), new(2, 8), new(2, 0)],
    ];

    // Pixels are bytes of red, green, blue and alpha, read from the lowest up.
    private readonly uint line = 0xFF0A0507;
    private readonly uint wood = 0xFF2C5C96;
    private readonly uint grip = 0xFF1E3458;
    private readonly uint bowline = 0xFF0C0E16;
    private readonly uint cord = 0xFFD2E2E8;
    private readonly uint shaft = 0xFF6098C4;
    private readonly uint steel = 0xFFE8DCD6;
    private readonly uint fletching = 0xFF343CC8;
    private readonly uint[] plate = [0xFFD2C8C8, 0xFFACA0A0, 0xFF7A6E6E];

    private readonly string[] fist = [".###.", "#332#", "#322#", "#221#", ".###."];

    /// <inheritdoc />
    public BowLayers Draw(Appearance appearance, BowShot shot, Vector2I head)
    {
        float angle = Mathf.DegToRad(shot.Elevation);
        Vector2 along = new(Mathf.Cos(angle), -Mathf.Sin(angle));
        Vector2 across = new(Mathf.Sin(angle), Mathf.Cos(angle));
        Vector2 hold = head + pivot + (along * arm);

        // The far shoulder shows a little further forward than the near one.
        Vector2 nearShoulder = head + new Vector2I(-3, 13);
        Vector2 farShoulder = head + new Vector2I(2, 12);
        (Vector2 bowShoulder, Vector2 drawShoulder) = shot.Near ? (nearShoulder, farShoulder) : (farShoulder, nearShoulder);

        Vector2 pull = hold + (along * hands[shot.Stage]);
        Vector2 elbow = shot.Stage switch
        {
            0 => ((drawShoulder + pull) / 2) + (across * 6),
            1 => pull - (along * 10) + (across * 4),
            2 => pull - (along * 11),
            _ => pull - (along * 7) + (across * 2),
        };

        // A near arm raised past the face is taken to pass behind it, so that the face stays whole.
        Rect2I face = new(head.X - 1, head.Y, 7, 9);
        uint[] bowArm = new uint[width * height];
        uint[] drawArm = new uint[width * height];
        Vector2 midway = ((bowShoulder + hold) / 2) + new Vector2(0, 1);
        Limb(bowArm, appearance, bowShoulder, midway, hold, !shot.Near, shot.Near ? face : null);
        Limb(drawArm, appearance, drawShoulder, elbow, pull, shot.Near, shot.Near ? null : face);

        uint[] bow = new uint[width * height];
        Bow(bow, hold, along, across, shot.Stage);

        uint[] bowFist = new uint[width * height];
        uint[] drawFist = new uint[width * height];
        Fist(bowFist, hold, !shot.Near);
        Fist(drawFist, pull, shot.Near);
        return new BowLayers
        {
            BowArm = Picture(bowArm),
            BowFist = Picture(bowFist),
            Bow = Picture(bow),
            DrawArm = Picture(drawArm),
            DrawFist = Picture(drawFist),
        };
    }

    private PixelImage Picture(uint[] pixels) => new(width, height, MemoryMarshal.AsBytes(pixels.AsSpan()).ToArray());

    // An upper arm and forearm in the sleeve of the outfit, outlined away from the shoulder, where it joins the body.
    private void Limb(uint[] canvas, Appearance appearance, Vector2 shoulder, Vector2 elbow, Vector2 hand, bool far, Rect2I? spared)
    {
        bool armor = appearance.Outfit == Outfit.Armor;
        (float upper, float lower) = appearance.Outfit switch
        {
            Outfit.Tunic => (2.2f, 1.7f),
            Outfit.Armor => (2.2f, 1.9f),
            Outfit.Robe => (2.3f, 2.4f),
            _ => (1.9f, 1.6f),
        };
        if (appearance.Body == BodyType.Feminine || appearance.Outfit == Outfit.Dress)
        {
            (upper, lower) = (upper - 0.3f, lower - 0.2f);
        }

        // Lit, plain and shaded; the far arm is a step darker.
        uint[] sleeve = Cloth(armor ? 3 : 2, far);
        uint[] forearm = armor ? [.. plate.Select(tone => far ? Dim(tone) : tone)] : sleeve;
        Vector2 wrist = hand - ((hand - elbow) * 0.22f);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (spared?.HasPoint(new Vector2I(x, y)) == true)
                {
                    continue;
                }

                Vector2 at = new(x, y);
                Vector2 onUpper = Geometry2D.GetClosestPointToSegment(at, shoulder, elbow);
                Vector2 onLower = Geometry2D.GetClosestPointToSegment(at, elbow, wrist);
                bool top = at.DistanceTo(onUpper) - upper <= at.DistanceTo(onLower) - lower;
                (Vector2 nearest, float radius, uint[] tones) = top ? (onUpper, upper, sleeve) : (onLower, lower, forearm);

                // A robe's wide sleeve ends in a band of its trim.
                if (!top && appearance.Outfit == Outfit.Robe && at.DistanceTo(wrist) <= lower + 0.4f)
                {
                    tones = Cloth(3, far);
                }

                float away = at.DistanceTo(nearest);
                if (away <= radius)
                {
                    float below = at.Y - nearest.Y;
                    canvas[(y * width) + x] = below > radius * 0.35f ? tones[2] : below > -radius * 0.4f ? tones[1] : tones[0];
                }
                else if (away <= radius + 1 && at.DistanceTo(shoulder) > upper + 1.5f)
                {
                    canvas[(y * width) + x] = line;
                }
            }
        }
    }

    private void Bow(uint[] canvas, Vector2 hold, Vector2 along, Vector2 across, int stage)
    {
        Vector2 Place(float forward, float side) => hold + (along * forward) + (across * side);

        Vector2[] limb = limbs[stage];
        for (int i = 1; i < limb.Length; i++)
        {
            Stroke(canvas, Place(limb[i - 1].X, limb[i - 1].Y), Place(limb[i].X, limb[i].Y), wood);
            Stroke(canvas, Place(limb[i - 1].X, -limb[i - 1].Y), Place(limb[i].X, -limb[i].Y), wood);
        }

        Stroke(canvas, Place(2, -3), Place(2, 3), grip);
        Stroke(canvas, Place(3, -3), Place(3, 3), grip);
        Outline(canvas);

        Vector2 nock = Place(nocks[stage], 0);
        Stroke(canvas, Place(limb[0].X - 1, limb[0].Y + 1), nock, cord);
        Stroke(canvas, nock, Place(limb[0].X - 1, -limb[0].Y - 1), cord);
        if (stage == 3)
        {
            return;
        }

        Stroke(canvas, nock, Place(12, 0), shaft);
        Stroke(canvas, Place(13, 0), Place(16, 0), steel);
        foreach (int side in new[] { -1, 1 })
        {
            Stroke(canvas, Place(12, side), Place(12.4f, side), steel);
            Stroke(canvas, Place(nocks[stage] + 1, side), Place(nocks[stage] + 2, side), fletching);
        }
    }

    // The wood drawn so far is edged wherever it borders on nothing.
    private void Outline(uint[] canvas)
    {
        uint[] drawn = [.. canvas];
        for (int y = 1; y < height - 1; y++)
        {
            for (int x = 1; x < width - 1; x++)
            {
                int at = (y * width) + x;
                if (drawn[at] == 0 && (drawn[at - 1] != 0 || drawn[at + 1] != 0 || drawn[at - width] != 0 || drawn[at + width] != 0))
                {
                    canvas[at] = bowline;
                }
            }
        }
    }

    private void Stroke(uint[] canvas, Vector2 from, Vector2 to, uint color)
    {
        Vector2 start = from.Round();
        Vector2 end = to.Round();
        int steps = (int)Math.Max(Math.Abs(end.X - start.X), Math.Abs(end.Y - start.Y));
        for (int step = 0; step <= steps; step++)
        {
            Vector2I at = (Vector2I)start.Lerp(end, steps == 0 ? 0 : (float)step / steps).Round();
            if (at.X >= 0 && at.X < width && at.Y >= 0 && at.Y < height)
            {
                canvas[(at.Y * width) + at.X] = color;
            }
        }
    }

    private void Fist(uint[] canvas, Vector2 centre, bool far)
    {
        Vector2I corner = (Vector2I)centre.Round() - new Vector2I(2, 2);
        for (int row = 0; row < fist.Length; row++)
        {
            for (int column = 0; column < fist[row].Length; column++)
            {
                (int x, int y) = (corner.X + column, corner.Y + row);
                char pixel = fist[row][column];
                if (pixel != '.' && x >= 0 && x < width && y >= 0 && y < height)
                {
                    canvas[(y * width) + x] = pixel == '#' ? line : Marker(4, pixel - '0' - (far ? 1 : 0));
                }
            }
        }
    }

    private uint[] Cloth(int zone, bool far) => [.. new[] { 3, 2, 1 }.Select(level => Marker(zone, level - (far ? 1 : 0)))];

    private uint Marker(int zone, int level) => 0xFEFF0000u | ((uint)level << 8) | (uint)(zone * 40);

    private uint Dim(uint tone)
    {
        uint Part(int shift) => (uint)(((tone >> shift) & 0xFF) * 0.75f) << shift;
        return 0xFF000000u | Part(16) | Part(8) | Part(0);
    }
}
