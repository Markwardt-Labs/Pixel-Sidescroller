#:property TreatWarningsAsErrors=true
using System.Buffers.Binary;
using System.IO.Compression;

// Takes the world map's art from the City-Builder project into Assets/Map/: the isometric ground and road tiles,
// trees, rocks and the figures that mark the places, trimmed to what the map draws. The village is several of that
// game's houses stood together. File-based app - run from the repo root with that project's folder, e.g.
// `dotnet run --file Scripts/ImportMapArt.cs -- ../City-Builder`, then reimport.

if (args.Length != 1 || !Directory.Exists(Path.Combine(args[0], "Assets", "Tiles")))
{
    Console.Error.WriteLine("Give the folder of the City-Builder project.");
    return 1;
}

Directory.CreateDirectory("Assets/Map");

// Deep water, shallow water, sand, grass, forest floor, dirt, rock, snow and mire, twelve looks of each, and then ash,
// which is the rock burnt dark and warm.
Image ground = new(10 * 32, 192);
ground.Paste(Source("Tiles", "Terrain").Crop(0, 0, 9 * 32, 192), 0, 0);
Image ash = ground.Crop(6 * 32, 0, 32, 192);
ash.Repaint(pixel => Shade(pixel, 0.5, 0.4, 0.42));
ground.Paste(ash, 9 * 32, 0);
Save("Terrain", ground);

// Four rows each of the dirt track, the cobbled road and the track worn through snow.
Image roads = Source("Tiles", "Roads");
Image kept = new(roads.Width, 3 * 64);
int[] rows = [0, 4, 12];
for (int kind = 0; kind < rows.Length; kind++)
{
    kept.Paste(roads.Crop(0, rows[kind] * 16, roads.Width, 64), 0, kind * 64);
}

Save("Roads", kept);
Save("Trees", Source("Tiles", "Trees"));

// A column of bare rock and one of snowy peaks, three looks of each.
Image landmarks = Source("Tiles", "Landmarks");
Image rocks = new(2 * 96, 192);
rocks.Paste(landmarks.Crop(3 * 96, 0, 96, 192), 0, 0);
rocks.Paste(landmarks.Crop(13 * 96, 0, 96, 192), 96, 0);
Save("Rocks", rocks);

// A cell of 128 by 136 for each place, in the order village, cave, wilds, barrow, Frostfell, Mirefen, Windspire,
// Ashlands, Icefall, Coast, Glasslands, standing on its bottom edge.
Image places = Source("Buildings", "Places");
Image homes = Source("Buildings", "Homes");
Image sites = new(11 * 128, 136);

// Houses of the plain style (the first four rows), the farthest first: column, row, and where its front corner stands
// from the middle of the cell's bottom edge.
(int Column, int Row, int X, int Y)[] village = [(11, 0, 0, -34), (3, 1, -32, -20), (7, 3, 32, -20), (1, 0, -22, -4), (5, 0, 24, -2)];
foreach ((int column, int row, int x, int y) in village)
{
    sites.Over(homes.Crop(column * 64, row * 96, 64, 96), 64 + x - 32, 136 + y - 96);
}

sites.Over(landmarks.Crop(12 * 96, 0, 96, 64), 128 + 16, 136 - 62);
sites.Over(places.Crop(3 * 128, 56, 128, 136), 2 * 128, 0);
sites.Over(places.Crop(1 * 128, 56, 128, 136), 3 * 128, 0);
sites.Over(places.Crop(4 * 128, 56, 128, 136), 4 * 128, 0);

// The Mirefen is an eel-catcher's hut on stilts, with drowned timber on one side of it and cattails on the other.
Image fen = new(128, 136);
fen.Over(landmarks.Crop(52 * 96, 0, 96, 64), -16, 136 - 74);
fen.Over(Source("Buildings", "Lairs").Crop(9 * 96, 0, 96, 160), 64 - 42, 130 - 153);
fen.Over(landmarks.Crop(10 * 96, 0, 96, 64), 52, 136 - 60);
fen.Over(landmarks.Crop(48 * 96, 0, 96, 64), 4, 136 - 58);
sites.Paste(fen, 5 * 128, 0);

// The Windspire is the tallest of the purple-roofed towers.
sites.Over(Source("Tiles", "Towers").Crop(2 * 48, 2 * 80, 48, 80), (6 * 128) + 40, 136 - 80);

// The Ashlands are a stand of black crags with pools of fire at their feet, which were pools of tar.
Image burnt = new(128, 136);
burnt.Over(landmarks.Crop(41 * 96, 0, 96, 64), 16, 136 - 92);
burnt.Over(landmarks.Crop(41 * 96, 128, 96, 64), -12, 136 - 72);
burnt.Over(landmarks.Crop(41 * 96, 64, 96, 64), 44, 136 - 70);
foreach ((int row, int x, int y) in new[] { (0, 2, -52), (1, 34, -48) })
{
    Image pool = landmarks.Crop(42 * 96, row * 64, 96, 64);

    // The black of the tar takes fire, brightest where it shone.
    pool.Repaint(pixel => Light(pixel) switch { > 90 => pixel, > 48 => 0xFFFFB438, > 24 => 0xFFE8601A, _ => 0xFFA82C0E });
    burnt.Over(pool, x, 136 + y);
}

sites.Paste(burnt, 7 * 128, 0);

// The Icefall is a hunters' tent hung with antlers, under a pair of snowy peaks.
Image lairs = Source("Buildings", "Lairs");
Image ice = new(128, 136);
ice.Over(landmarks.Crop(13 * 96, 128, 96, 64), 4, 0);
ice.Over(landmarks.Crop(13 * 96, 0, 96, 64), 40, 14);
ice.Over(lairs.Crop(10 * 96, 160, 96, 160), 64 - 48, 130 - 153);
sites.Paste(ice, 8 * 128, 0);

// The coast is a longship run aground, with cattails at the water's edge.
Image shore = new(128, 136);
shore.Over(lairs.Crop(6 * 96, 160, 96, 160), 64 - 48, 130 - 153);
shore.Over(landmarks.Crop(48 * 96, 0, 96, 64), 24, 136 - 50);
shore.Over(landmarks.Crop(10 * 96, 0, 96, 64), 54, 136 - 56);
sites.Paste(shore, 9 * 128, 0);

// The Glasslands are the black crags of the Ashlands gone cold and glassy, with the pools of tar turned to green fire.
Image glass = new(128, 136);
Image crag = landmarks.Crop(41 * 96, 0, 96, 64);
crag.Repaint(pixel => Shade(pixel, 0.62, 1.0, 1.1));
glass.Over(crag, 16, 136 - 92);
Image crag2 = landmarks.Crop(41 * 96, 128, 96, 64);
crag2.Repaint(pixel => Shade(pixel, 0.62, 1.0, 1.1));
glass.Over(crag2, -12, 136 - 72);
Image crag3 = landmarks.Crop(41 * 96, 64, 96, 64);
crag3.Repaint(pixel => Shade(pixel, 0.62, 1.0, 1.1));
glass.Over(crag3, 44, 136 - 70);
foreach ((int row, int x, int y) in new[] { (0, 2, -52), (1, 34, -48) })
{
    Image pool = landmarks.Crop(42 * 96, row * 64, 96, 64);
    pool.Repaint(pixel => Light(pixel) switch { > 90 => pixel, > 48 => 0xFF9CF2C8, > 24 => 0xFF3CC090, _ => 0xFF14705A });
    glass.Over(pool, x, 136 + y);
}

sites.Paste(glass, 10 * 128, 0);
Save("Landmarks", sites);
return 0;

uint Shade(uint pixel, double red, double green, double blue)
{
    int light = Light(pixel);
    uint Channel(double share, int lift) => (uint)Math.Clamp((light * share) + lift, 0, 255);
    return 0xFF000000 | (Channel(red, 8) << 16) | (Channel(green, 4) << 8) | Channel(blue, 6);
}

int Light(uint pixel) => (int)(((((pixel >> 16) & 0xFF) * 299) + (((pixel >> 8) & 0xFF) * 587) + ((pixel & 0xFF) * 114)) / 1000);

Image Source(string folder, string name) => Png.Read(Path.Combine(args[0], "Assets", folder, $"{name}.png"));

void Save(string name, Image image)
{
    Png.Write($"Assets/Map/{name}.png", image);
    Console.WriteLine($"Wrote Assets/Map/{name}.png ({image.Width}x{image.Height})");
}

/// <summary>Pixels as 32-bit ARGB.</summary>
internal sealed class Image(int width, int height)
{
    private readonly uint[] pixels = new uint[width * height];

    public int Width => width;

    public int Height => height;

    public uint Get(int x, int y) => pixels[(y * width) + x];

    public void Set(int x, int y, uint pixel) => pixels[(y * width) + x] = pixel;

    public int Alpha(int x, int y) => x < 0 || y < 0 || x >= width || y >= height ? 0 : (int)(Get(x, y) >> 24);

    public Image Crop(int left, int top, int cropWidth, int cropHeight)
    {
        Image result = new(cropWidth, cropHeight);
        for (int y = 0; y < cropHeight; y++)
        {
            for (int x = 0; x < cropWidth; x++)
            {
                result.Set(x, y, Get(left + x, top + y));
            }
        }

        return result;
    }

    // Every pixel that shows is painted anew, keeping how clear it is.
    public void Repaint(Func<uint, uint> paint)
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i] >> 24 != 0)
            {
                pixels[i] = (pixels[i] & 0xFF000000) | (paint(pixels[i]) & 0x00FFFFFF);
            }
        }
    }

    // Laid over what is already there, leaving it wherever the new pixel is clear.
    public void Over(Image image, int left, int top)
    {
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (image.Alpha(x, y) > 0 && left + x >= 0 && top + y >= 0 && left + x < width && top + y < height)
                {
                    Set(left + x, top + y, image.Get(x, y));
                }
            }
        }
    }

    public void Paste(Image image, int left, int top)
    {
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                Set(left + x, top + y, image.Get(x, y));
            }
        }
    }
}

/// <summary>Just enough PNG for eight-bit art: reads RGB, RGBA and palette images and writes RGBA.</summary>
internal static class Png
{
    public static Image Read(string path)
    {
        byte[] file = File.ReadAllBytes(path);
        int width = 0;
        int height = 0;
        int kind = 0;
        byte[] palette = [];
        byte[] alphas = [];
        using MemoryStream packed = new();
        for (int at = 8; at < file.Length;)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at));
            string name = System.Text.Encoding.ASCII.GetString(file, at + 4, 4);
            ReadOnlySpan<byte> data = file.AsSpan(at + 8, length);
            switch (name)
            {
                case "IHDR":
                    width = BinaryPrimitives.ReadInt32BigEndian(data);
                    height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                    kind = data[9];
                    if (data[8] != 8 || data[12] != 0 || kind is not (2 or 3 or 6))
                    {
                        throw new InvalidDataException($"{path} is not an eight-bit, non-interlaced color PNG.");
                    }

                    break;
                case "PLTE":
                    palette = data.ToArray();
                    break;
                case "tRNS":
                    alphas = data.ToArray();
                    break;
                case "IDAT":
                    packed.Write(data);
                    break;
            }

            at += length + 12;
        }

        packed.Position = 0;
        using ZLibStream inflate = new(packed, CompressionMode.Decompress);
        int size = kind == 6 ? 4 : kind == 2 ? 3 : 1;
        byte[] previous = new byte[width * size];
        byte[] line = new byte[width * size];
        Image image = new(width, height);
        for (int y = 0; y < height; y++)
        {
            int filter = inflate.ReadByte();
            inflate.ReadExactly(line);
            for (int i = 0; i < line.Length; i++)
            {
                int left = i >= size ? line[i - size] : 0;
                int up = previous[i];
                int corner = i >= size ? previous[i - size] : 0;
                line[i] += (byte)(filter switch
                {
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => Paeth(left, up, corner),
                    _ => 0,
                });
            }

            for (int x = 0; x < width; x++)
            {
                int i = x * size;
                (byte r, byte g, byte b, byte a) = kind switch
                {
                    3 => (palette[line[i] * 3], palette[(line[i] * 3) + 1], palette[(line[i] * 3) + 2], line[i] < alphas.Length ? alphas[line[i]] : (byte)255),
                    2 => (line[i], line[i + 1], line[i + 2], (byte)255),
                    _ => (line[i], line[i + 1], line[i + 2], line[i + 3]),
                };
                image.Set(x, y, a == 0 ? 0 : ((uint)a << 24) | ((uint)r << 16) | ((uint)g << 8) | b);
            }

            (previous, line) = (line, previous);
        }

        return image;
    }

    public static void Write(string path, Image image)
    {
        using MemoryStream packed = new();
        using (ZLibStream deflate = new(packed, CompressionLevel.SmallestSize, true))
        {
            byte[] line = new byte[1 + (image.Width * 4)];
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    uint pixel = image.Get(x, y);
                    line[1 + (x * 4)] = (byte)(pixel >> 16);
                    line[2 + (x * 4)] = (byte)(pixel >> 8);
                    line[3 + (x * 4)] = (byte)pixel;
                    line[4 + (x * 4)] = (byte)(pixel >> 24);
                }

                deflate.Write(line);
            }
        }

        byte[] header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, image.Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), image.Height);
        header[8] = 8;
        header[9] = 6;
        using FileStream file = File.Create(path);
        file.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        Chunk(file, "IHDR", header);
        Chunk(file, "IDAT", packed.ToArray());
        Chunk(file, "IEND", []);
    }

    private static int Paeth(int left, int up, int corner)
    {
        int guess = left + up - corner;
        int a = Math.Abs(guess - left);
        int b = Math.Abs(guess - up);
        int c = Math.Abs(guess - corner);
        return a <= b && a <= c ? left : b <= c ? up : corner;
    }

    private static void Chunk(Stream stream, string name, byte[] data)
    {
        byte[] body = [.. System.Text.Encoding.ASCII.GetBytes(name), .. data];
        byte[] number = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        stream.Write(number);
        stream.Write(body);
        uint crc = 0xFFFFFFFF;
        foreach (byte value in body)
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
            {
                crc = (crc >> 1) ^ (0xEDB88320 & (uint)-(int)(crc & 1));
            }
        }

        BinaryPrimitives.WriteUInt32BigEndian(number, ~crc);
        stream.Write(number);
    }
}
