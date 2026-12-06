#:property TreatWarningsAsErrors=true
using System.Buffers.Binary;
using System.IO.Compression;

// Makes generated sprite sheets hold still where they should. Running it again changes nothing. File-based app -
// run from the repo root, e.g. `dotnet run --file Scripts/MakeSprites.cs`, then reimport.
//
// Enemies and mounts: the standing and walking loops are rebuilt from each sheet's first frame, so that only what
// moves changes between frames (the upper body is one rigid picture that dips a pixel, and the legs are cut from
// the same frame and swung from the hip), and floating feet are put back on the ground, the Barrow King's front
// boot among them. A mount's saddle points
// for the two loops are printed.
//
// Walking villagers and animals: the first frame's head is carried by all the others, and the dog's coat keeps its
// shading. The sitting cat is its first frame with only the tail taken from the others.
//
// Slime, the Slime Queen and her font, briar, shellback, wisp, spider, stone golem, ember slime (the slime heated),
// the hound (from the village dog), buried caches, the flames and ice laid over
// enemies, cobweb, breakable urns, floor spikes, loose dripstone, springcap, bounty board, garden bed, the
// stars and moon of the night sky and the newer item and charm icons: drawn from scratch here (a ripe garden bed from
// the art of the wild plants, the mimic from that of the treasure chest and the powder keg from that of the barrel).
// The clouds are also cut out of the sky, to be laid in front of the stars; the moon sits above the highest of them.
//
// Repairs: the straight sides of the cave exit are broken up and outlined; loose rein ends are taken off the horse,
// slivers off the bookshelf and the cottage bat's wing tip rounded;
// the Brute and the Barrow King are set down on the ground; the posts at the corners of grass ledges are cut level
// with the grass, the wall left round the interior door is cleared away, and the patched bay of the tavern wall is
// laid afresh. The flat blue strips and dark slot at the foot of the cave exit are closed, and the purple fringe is
// taken off the birch.
//
// Cleanup: tints left over from keying out a magenta background are turned back to the color around them, and dark
// single pixels jutting out of an outline are taken off. The guard's spear and the wizard's staff are held still
// while their holder breathes, and the firebolt's flat leading face and the flat top of the staff's smear are rounded.
// Scraps floating clear of the near forest, clouds, crystals and dead tree are taken away, and the breaks in the
// bandit's drawn bowstring are closed.
//
// Hero: in the dress's lunge the weapon fist is taken off the face to the arm that is thrown back, the slumped pose
// gets shut eyes, and the dress a pinhole by the neck closed. The flinching pose's eye is lowered from under the hair,
// and the ankles a sprint in a robe showed are covered.
//
// Champions: their crest's item icon.
//
// Frostfell: the mountains, forests, ground and growing things under snow, the frost wolf (the dire wolf unsaddled and
// silvered), the Rime Troll (the brute recolored) and the guide (the miner in furs), and the snow imp, the strip of ice and
// the rotten ledge drawn from scratch.
//
// The Mirefen: the mountains, forests, ground and growing things gone to marsh, the drowned (the skeleton gone green and
// hung with weed) and Sedge (Gran under a reed hat), and the mire toad, Old Gulper, reeds, bog water, gas vent and cloud
// and their item icons drawn from scratch.
//
// The Ashlands: the mountains, forests, ground and growing things burnt over, lava, the cinder hound, the pyre imp, the
// Slag Colossus and Orla made from art already here, and the flame vent and its fire, the wayside shrine and their item
// icons drawn from scratch.
//
// The Old Workings: the winch, boon stone, timbering, lamp and rail drawn from scratch, Wenna made from art already
// here, and their item icons.
//
// The pit: the shieldbearer (the skeleton given a cap and a shield), the keeper (the blacksmith gone grey) and the
// backdrop, gong and cellar door drawn from scratch, with the Victor's Laurel's icon.
//
// Skeleton: being hurt and sinking are posed from the standing frame, so that the sword stays in the same hand.
//
// Weapons put away: the sword's and dagger's scabbards are drawn from scratch, and the large weapons slung on the
// back are cut from their own sheets, upright and then slanted as the back bends walking and sprinting.
//
// The arms of each hero body are marked as near or far, so that the game can layer gear, hair and weapons between them
// and the rest of the body. Then every pose is made again under the drawn ones with the weapon in the near hand, the
// right one of a figure facing right.
//
// Hero: the same head is put on every pose of every body, and the head anchors are rewritten to match it, so that
// the face does not change from frame to frame and hair and hats sit on it exactly. A row for walking with a weapon
// in hand is made from the run, one for walking behind a raised guard from the guard, and one for striking in mid-air
// from the upper bodies of swings and the legs of the jump and sprint, their anchors written too.
// Each feminine body sheet is then reshaped from the masculine one, pose by pose, leaving the head and hands where
// they are.
//
// The Windspire: its brickwork and the wall behind it, portcullis, lever, pressure plate, block, lift, bell and heap of
// gears, its face from the village, the door out and the bell rope, the goblin sapper (the snow imp recolored), the Brass Warden (the golem), the watchwarden (the miner) and two
// more item icons.

int columns = 6;
int[] idleDip = [0, 0, 0, 1, 1, 1];
int[] walkDip = [1, 0, 0, 1, 0, 0];

// Everything below that reads the hero's bodies expects them unmarked.
Arms.Clear();

// Two legs: both strides are cut from the front leg, and the far one is shaded so that they can be told apart.
Creature Biped(string name, int width, int height, int cut, int ankle, Span back, Span front, int farHip, int nearHip, int stride, int lift)
    => new(
        $"Assets/Enemies/{name}.png",
        width,
        height,
        cut,
        ankle,
        stride,
        lift,
        [back, front],
        [new Gait(1, 0.5, farHip, 0.62), new Gait(1, 0, nearHip, 1)],
        null);

// Four legs, each swinging about where it stands: near hind, near fore, far hind, far fore a quarter apart.
Creature Mount(string name, int cut, int ankle, Span[] legs, int stride, int lift, (int X, int Y) saddle)
    => new(
        $"Assets/Mounts/{name}.png",
        128,
        96,
        cut,
        ankle,
        stride,
        lift,
        legs,
        [new Gait(1, 0.5, null, 1), new Gait(3, 0.75, null, 1), new Gait(0, 0, null, 1), new Gait(2, 0.25, null, 1)],
        saddle);

Creature[] creatures =
[
    Biped("Skeleton", 96, 80, 66, 74, new(34, 45), new(50, 63), 45, 51, 8, 4),
    Biped("Bandit", 96, 80, 70, 76, new(37, 47), new(47, 60), 44, 50, 7, 3),
    Biped("Brute", 128, 96, 80, 90, new(43, 59), new(71, 85), 52, 78, 5, 3) with { Cloth = (x, y) => x is >= 60 and <= 71 && y < 91 },
    Biped("BarrowKing", 144, 96, 80, 90, new(54, 68), new(76, 90), 63, 81, 6, 4) with { Cloth = (x, y) => (x is >= 68 and <= 75 && y < 91) || (x < 57 && y < 87) },
    Mount("Horse", 78, 91, [new(38, 45), new(45, 53), new(68, 75), new(75, 83)], 5, 4, (61, 55)),
    Mount("Wolf", 84, 91, [new(40, 49), new(49, 62), new(68, 78), new(78, 88)], 4, 3, (62, 59)),
    Mount("Boar", 87, 92, [new(33, 43), new(43, 54), new(60, 70), new(70, 80)], 4, 3, (54, 59)),
];

foreach (Creature creature in creatures)
{
    Image sheet = Png.Read(creature.Path);
    string name = Path.GetFileNameWithoutExtension(creature.Path);
    if (name is "Horse" or "Boar" or "Brute")
    {
        Tidy.Warm(sheet);
    }

    // Ivory pixels from the bridle that strayed to the tail, the mane and a hind leg.
    if (name is "Horse")
    {
        foreach ((int Row, int Column, int X, int Y) stray in new[] { (2, 0, 26, 69), (2, 4, 23, 68), (3, 0, 41, 79), (3, 1, 25, 80), (3, 5, 88, 39) })
        {
            Tidy.Cover(sheet, (stray.Column * creature.Width) + stray.X, (stray.Row * creature.Height) + stray.Y);
        }
    }

    // Ends of rein left hanging in open air as the horse gallops and rears.
    if (name is "Horse")
    {
        foreach ((int Row, int Left, int Right, int Line) rein in new[] { (2, 83, 85, 63), (2, 83, 85, 64), (2, 83, 85, 65), (3, 72, 74, 41), (3, 71, 74, 42), (3, 71, 73, 43) })
        {
            for (int at = rein.Left; at <= rein.Right; at++)
            {
                sheet.Set((3 * creature.Width) + at, (rein.Row * creature.Height) + rein.Line, 0);
            }
        }
    }

    // Hairs of the mane left floating above it as the horse rears.
    if (name is "Horse")
    {
        foreach (int hair in new[] { 80, 82, 85 })
        {
            sheet.Set((5 * creature.Width) + hair, (3 * creature.Height) + 40, 0);
        }
    }

    // A single cream bead on the king's cloak, which flickered as it was carried into the loops.
    if (name is "BarrowKing")
    {
        sheet.Set(49, 76, 0xFF891F3D);
    }

    // Steel and ivory rather than cyan.
    if (name is "Boar")
    {
        Tidy.Grey(sheet);
    }

    Tidy.Bumps(sheet, creature.Width, creature.Height);

    // The king's front boot was drawn a pixel clear of the ground. Planted in the first frame before the loops are
    // cut from it, and in the frames of him on his feet.
    if (name is "BarrowKing")
    {
        (int from, int to) = (74, 94);
        Plant(sheet, creature, 0, 0, from, to);
        foreach ((int column, int row) in new[] { (0, 2), (1, 2), (2, 2), (3, 2), (5, 2), (0, 3) })
        {
            Plant(sheet, creature, column, row, from, to);
        }
    }

    // Struck, the brute stood a pixel clear of the ground on its rear boot, with one pixel left beneath it.
    if (name is "Brute")
    {
        (int left, int top) = (51, (4 * creature.Height) - 1);
        if (sheet.Alpha(left - 1, top) == 0 && sheet.Alpha(left + 1, top) == 0)
        {
            sheet.Set(left, top, 0);
        }

        Plant(sheet, creature, 0, 3, 47, 60);
    }

    // The king's fall opened a pixel clear of the ground.
    if (name is "BarrowKing")
    {
        Ground(sheet, creature, 2, 3);
    }

    Image master = sheet.Crop(0, 0, creature.Width, creature.Height);
    for (int column = 0; column < columns; column++)
    {
        sheet.Paste(Stand(creature, master, idleDip[column]), column * creature.Width, 0);
        sheet.Paste(Walk(creature, master, column), column * creature.Width, creature.Height);
    }

    if (creature.Saddle is null)
    {
        // Only the frames of a creature on its feet: the attack row and the two of being hurt.
        for (int column = 0; column < columns; column++)
        {
            Ground(sheet, creature, column, 2);
        }

        Ground(sheet, creature, 0, 3);
        Ground(sheet, creature, 1, 3);

        // The skeleton's wind-up, flinches and fall opened with the sword jumping to its other hand. It now sinks into
        // the blow, is knocked back and drops to its knees with the sword where it was.
        if (name is "Skeleton")
        {
            sheet.Paste(Stand(creature, master, 1), 0, 2 * creature.Height);
            bool Skull(int x, int y) => (y < 38 && x >= 48) || (y <= 42 && x >= 50);
            (int X, int Y)[][] poses = [[(-3, 0), (-2, 0)], [(-4, 3), (-2, 0)], [(0, 8), (3, 3)]];
            for (int column = 0; column < poses.Length; column++)
            {
                sheet.Paste(Recoil(creature, master, Skull, poses[column][0], poses[column][1]), column * creature.Width, 3 * creature.Height);
            }
        }
    }

    Tidy.Bumps(sheet, creature.Width, creature.Height);
    Png.Write(creature.Path, sheet);
    if (creature.Saddle is (int x, int y))
    {
        Console.WriteLine($"{Path.GetFileNameWithoutExtension(creature.Path)} idle: {Points(x, y, idleDip)}");
        Console.WriteLine($"{Path.GetFileNameWithoutExtension(creature.Path)} walk: {Points(x, y, walkDip)}");
    }
}

// The flying bat hangs from its eye, which the flapping rows let drift and jump.
HoldEye("Assets/Enemies/Bat.png", 48, 2, new(32, 31));


// The lunge in a dress was drawn with its weapon fist on its face and nothing at the end of the arm thrown back. The
// fist goes there, as the other outfits have it, before the heads are put on.
Image dress = Png.Read("Assets/Hero/BodyDress.png");
(int lungeLeft, int lungeTop) = ((46 % columns) * 128, (46 / columns) * 96);
uint knuckle = 0xFEA002FF;
if (dress.Get(lungeLeft + 79, lungeTop + 68) == knuckle)
{
    for (int y = 66; y <= 70; y++)
    {
        for (int x = 77; x <= 81; x++)
        {
            if (x >= 80 || dress.Get(lungeLeft + x, lungeTop + y) == knuckle)
            {
                dress.Set(lungeLeft + x, lungeTop + y, 0);
            }
        }
    }

    string[] fist = ["#oooo#", "#oooo#", "#soo#.", ".###.."];
    for (int row = 0; row < fist.Length; row++)
    {
        for (int column = 0; column < fist[row].Length; column++)
        {
            if (fist[row][column] != '.')
            {
                dress.Set(lungeLeft + 57 + column, lungeTop + 74 + row, fist[row][column] switch { 'o' => knuckle, 's' => 0xFEA001FF, _ => 0xFF0A0A06 });
            }
        }
    }

    Png.Write("Assets/Hero/BodyDress.png", dress);
}

Heads.Make(columns);
Repairs.Wince();
Repairs.Ankles();

// Slumped, the head is tipped too far for the upright face to be put on it, which left it without eyes: it has them shut.
foreach ((string outfit, int x, int y) in new[] { ("Tunic", 72, 67), ("Armor", 70, 71), ("Robe", 73, 67), ("Dress", 71, 70) })
{
    string path = $"Assets/Hero/Body{outfit}.png";
    Image body = Png.Read(path);
    (int left, int top) = ((35 % columns) * 128, (35 / columns) * 96);
    body.Set(left + x, top + y, 0xFF0A0A06);
    body.Set(left + x + 1, top + y, 0xFF0A0A06);

    // In a dress, short hair also left a pinhole between itself and the neck.
    if (outfit == "Dress")
    {
        body.Set(left + 66, top + 71, 0xFF0A0A06);
    }

    Png.Write(path, body);
}

Carrying.Make(columns);
Guarding.Make(columns);
Leaping.Make(columns);
Figures.Make(columns);
Drawn.Slime("Assets/Enemies/Slime.png");
Drawn.Embers("Assets/Enemies/EmberSlime.png", "Assets/Enemies/Slime.png");
Drawn.Queen("Assets/Enemies/SlimeQueen.png");
Drawn.Font("Assets/Props/QueensFont.png");
Drawn.Briar("Assets/Enemies/Briar.png");
Drawn.Shellback("Assets/Enemies/Shellback.png");
Drawn.Board("Assets/Props/BountyBoard.png");
Drawn.Garden("Assets/Props/GardenBed.png", "Assets/Props/Redleaf.png", "Assets/Props/Moonflower.png", "Assets/Props/Glowcap.png");
Drawn.Mimic("Assets/Enemies/Mimic.png", "Assets/Props/TreasureChest.png");
Drawn.Wisp("Assets/Enemies/Wisp.png");
Drawn.Spider("Assets/Enemies/Spider.png");
Drawn.Golem("Assets/Enemies/Golem.png");
Drawn.Flames("Assets/Effects/Flames.png");
Drawn.Ice("Assets/Effects/Ice.png");
Drawn.Cobweb("Assets/Props/Cobweb.png");
Drawn.Urns("Assets/Props/Urn.png");
Drawn.Keg("Assets/Props/Keg.png", "Assets/Props/Barrel.png");
Drawn.Spikes("Assets/Props/Spikes.png");
Drawn.Dripstone("Assets/Props/Dripstone.png");
Drawn.Springcap("Assets/Props/Springcap.png");
Drawn.Stars("Assets/Backgrounds/Stars.png");
Drawn.Clouds("Assets/Backgrounds/Clouds.png", "Assets/Backgrounds/Sky.png");
Drawn.Icons("Assets/Items/Icons.png");

// The outline down each side of a ledge rose a few pixels above the grass beside it, standing up as a little post at
// every corner. It is cut off level with the grass, and the very corner rounded.
Image turf = Png.Read("Assets/Terrain/Terrain.png");
foreach ((int left, int outer) in new[] { (0, 0), (94, 95), (96, 96), (190, 191) })
{
    for (int y = 0; y < 3; y++)
    {
        turf.Set(left, y, 0);
        turf.Set(left + 1, y, 0);
    }

    turf.Set(outer, 3, 0);
}

Png.Write("Assets/Terrain/Terrain.png", turf);

Repairs.Doorway("Assets/Props/Door.png");
Repairs.TavernBay("Assets/Backgrounds/TavernRoom.png");
Repairs.Bookshelf("Assets/Props/Bookshelf.png");
Repairs.WingTip("Assets/Characters/Bat.png");
Repairs.CaveExit("Assets/Props/CaveExit.png");
Repairs.Fringe("Assets/Props/Birch.png");

// Scraps of a few pixels floating clear of the thing they belong to. This comes after the clouds are cut from the sky.
foreach (string path in new[] { "Assets/Backgrounds/ForestNear.png", "Assets/Backgrounds/Clouds.png", "Assets/Props/Crystals.png", "Assets/Props/DeadTree.png" })
{
    Image picture = Png.Read(path);
    Tidy.Specks(picture, 4);
    Png.Write(path, picture);
}

// The bandit's bowstring broke where it slants, a row of it missing in some frames of the draw and loose.
Image bandit = Png.Read("Assets/Enemies/Bandit.png");
foreach ((int frame, int y) in new[] { (1, 42), (2, 33), (3, 36) })
{
    (int x, int row) = ((frame * 96) + 57, (2 * 80) + y);
    bandit.Set(x, row, bandit.Get(x, row - 1));
}

// As the draw begins, the string also stops short of the bow's upper tip.
foreach ((int x, int y) in new[] { (60, 48), (61, 47) })
{
    bandit.Set(x, (2 * 80) + y, bandit.Get(59, (2 * 80) + 49));
}

Png.Write("Assets/Enemies/Bandit.png", bandit);

// Villagers and animals: only outlines to tidy, a frame being 64 wide for people and narrower for the rest.
foreach ((string name, int width) in new[] { ("Baker", 64), ("Bard", 64), ("Blacksmith", 64), ("Grandmother", 64), ("Guard", 64), ("Miner", 64), ("TavernKeeper", 64), ("Wizard", 64), ("Farmer", 48), ("Dog", 40), ("Cat", 40) })
{
    string path = $"Assets/Characters/{name}.png";
    Image sheet = Png.Read(path);
    Tidy.Bumps(sheet, width, sheet.Height);

    // The guard's spear and the wizard's staff stand on the ground, so they stay put while their holder breathes.
    (int Left, int Top, int Right, int Bottom)[] planted = name switch
    {
        "Guard" => [(38, 8, 44, 30), (40, 36, 44, 45)],
        "Wizard" => [(40, 14, 52, 30), (42, 37, 45, 45)],
        _ => [],
    };
    foreach ((int left, int top, int right, int bottom) in planted)
    {
        for (int frame = 1; frame * width < sheet.Width; frame++)
        {
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    sheet.Set((frame * width) + x, y, sheet.Get(x, y));
                }
            }
        }
    }

    Png.Write(path, sheet);
}

// The staff's widest smear reaches past the top of its cell and was sliced flat there.
Image staff = Png.Read("Assets/Hero/WeaponStaff.png");
foreach (int along in Enumerable.Range(22, 6).Concat(Enumerable.Range(42, 6)))
{
    staff.Set((2 * 96) + along, 9 * 96, 0);
}

Png.Write("Assets/Hero/WeaponStaff.png", staff);

// Weapons put away. This comes after the weapon sheets are tidied, since the large ones are cut from them.
Stowage.Scabbard("Assets/Hero/StowSword.png", 19, 4, 3);
Stowage.Scabbard("Assets/Hero/StowDagger.png", 9, 3, 2);
// A guard's slanting picture turned to face the other way: head over the far shoulder, butt past the near hip. Under
// it are the same tipped forward with the back, as walking and then as sprinting.
foreach (string name in new[] { "Axe", "Hammer" })
{
    Stowage.Slung($"Assets/Hero/Stow{name}.png", $"Assets/Hero/Weapon{name}.png", 5, 3, true, 0, 2, (upright, degrees) => Stowage.Turned(upright, degrees, true));
}

foreach (string name in new[] { "Spear", "Staff" })
{
    // A thin shaft breaks up when turned, and the sheet has it drawn at both slants, the further one pointing down.
    Image held = Png.Read($"Assets/Hero/Weapon{name}.png");
    Stowage.Slung(
        $"Assets/Hero/Stow{name}.png",
        $"Assets/Hero/Weapon{name}.png",
        5,
        3,
        true,
        0,
        0,
        (_, degrees) => degrees < 30 ? Stowage.Hung(held, (1, 0), true, 0, 0) : Stowage.HalfTurned(Stowage.Hung(held, (5, 5), true, 0, 0)));
}

// The bow slants the same way, with its back to the world and its string against the shoulders, and rides a little
// further out so that its thin limbs show past the body.
Stowage.Slung("Assets/Hero/StowBow.png", "Assets/Hero/WeaponBow.png", 4, 0, true, -2, 1, (upright, degrees) => Stowage.Turned(upright, degrees, false));

// This comes after the bodies are final, since the marks go on their pixels.
Frost.Make();
Pit.Make();
Fen.Make();
Spire.Make();
Valor.Make();
Armory.Make();
Greatweapons.Make();
Shields.Make();
Ash.Make();
Workings.Make();
Factions.Make();
Arms.Mark(columns);
RightHand.Make(columns);

// This comes after both hands' poses are made, since it poses the other arm of each.
RightHand.Brace(columns);
RightHand.Unarm(columns);

// The firebolt's leading face was flat where two pixels should round it off.
Image bolt = Png.Read("Assets/Effects/Firebolt.png");
for (int frame = 0; frame < 4; frame++)
{
    bolt.Set((frame * 16) + 15, 3, 0);
    bolt.Set((frame * 16) + 15, 8, 0);
}

Png.Write("Assets/Effects/Firebolt.png", bolt);

// Villagers and animals that walk: the head of the first frame rides on every other one.
HoldHead("Assets/Characters/Farmer.png", 6, 10, 40, 16, 31);
HoldHead("Assets/Characters/Dog.png", 6, 23, 38, 9, 19, (9, 18, 23, 24));

// The cat sits: the first frame is the whole of it but for the tail, which is all that moves.
Sit("Assets/Characters/Cat.png", 6, 15);

// This comes after the dog's head is settled, since the hound is the dog.
Drawn.Hound("Assets/Characters/Hound.png", "Assets/Characters/Dog.png");
Drawn.Cache("Assets/Props/Cache.png");
Drawn.Tome("Assets/Props/Tome.png");

void HoldHead(string path, int frames, int left, int right, int top, int bottom, (int Left, int Top, int Right, int Bottom)? coat = null)
{
    Image sheet = Png.Read(path);
    int width = sheet.Width / frames;
    Image first = sheet.Crop(0, 0, width, sheet.Height);
    for (int frame = 1; frame < frames; frame++)
    {
        Image cell = sheet.Crop(frame * width, 0, width, sheet.Height);

        // Where the first frame's head agrees with this one the most.
        (int X, int Y) at = (0, 0);
        double most = double.MinValue;
        for (int dy = -3; dy <= 3; dy++)
        {
            for (int dx = -8; dx <= 8; dx++)
            {
                double score = -0.01 * (Math.Abs(dx) + Math.Abs(dy));
                for (int y = top; y < bottom; y++)
                {
                    for (int x = left; x < right; x++)
                    {
                        bool inside = x + dx >= 0 && x + dx < width && y + dy >= 0 && y + dy < sheet.Height;
                        uint mine = first.Get(x, y);
                        uint theirs = inside ? cell.Get(x + dx, y + dy) : 0;
                        if (mine != 0 || theirs != 0)
                        {
                            score += mine == 0 || theirs == 0 ? -1 : Near(mine, theirs) ? 1 : -0.25;
                        }
                    }
                }

                if (score > most)
                {
                    most = score;
                    at = (dx, dy);
                }
            }
        }

        for (int y = Math.Max(top + at.Y - 2, 0); y < bottom + at.Y; y++)
        {
            for (int x = Math.Max(left + at.X, 0); x < Math.Min(right + at.X, width); x++)
            {
                cell.Set(x, y, 0);
            }
        }

        for (int y = top; y < bottom; y++)
        {
            for (int x = left; x < right; x++)
            {
                if (first.Get(x, y) != 0 && x + at.X >= 0 && x + at.X < width && y + at.Y >= 0)
                {
                    cell.Set(x + at.X, y + at.Y, first.Get(x, y));
                }
            }
        }

        // The head stays put across the loop, so that nothing jumps when it starts over.
        Image centered = new(width, sheet.Height);
        for (int y = 0; y < sheet.Height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (cell.Alpha(x + at.X, y) != 0)
                {
                    centered.Set(x, y, cell.Get(x + at.X, y));
                }
            }
        }

        // The shading of a coat does not crawl about as its wearer walks: it keeps the first frame's, riding with the head.
        if (coat is (int fromX, int fromY, int toX, int toY))
        {
            for (int y = fromY; y < toY; y++)
            {
                for (int x = fromX; x < toX; x++)
                {
                    if (Within(centered, x, y) && Within(first, x, y - at.Y))
                    {
                        centered.Set(x, y, first.Get(x, y - at.Y));
                    }
                }
            }
        }

        Console.WriteLine($"{Path.GetFileNameWithoutExtension(path)} frame {frame}: head moved by {at.X}, {at.Y}");
        sheet.Paste(centered, frame * width, 0);
    }

    Tidy.Bumps(sheet, width, sheet.Height);

    Png.Write(path, sheet);
}

// Whether a pixel is colored and away from the outline.
bool Within(Image cell, int x, int y)
    => cell.Alpha(x, y) != 0 && !Black(cell.Get(x, y))
        && cell.Alpha(x - 1, y) != 0 && cell.Alpha(x + 1, y) != 0 && cell.Alpha(x, y - 1) != 0 && cell.Alpha(x, y + 1) != 0;

bool Black(uint pixel) => ((pixel >> 16) & 0xFF) + ((pixel >> 8) & 0xFF) + (pixel & 0xFF) < 110;

// Puts every frame's tail, which is whatever lies left of the rump, on the first frame's body. The frames drift
// sideways, so each tail is first moved by as far as the ears are off.
void Sit(string path, int frames, int rump)
{
    Image sheet = Png.Read(path);
    int width = sheet.Width / frames;
    Image first = sheet.Crop(0, 0, width, sheet.Height);
    int Ear(Image cell) => Enumerable.Range(0, width).First(x => Enumerable.Range(10, 4).Any(y => cell.Alpha(x, y) != 0));
    for (int frame = 1; frame < frames; frame++)
    {
        Image cell = sheet.Crop(frame * width, 0, width, sheet.Height);
        int drift = Ear(first) - Ear(cell);
        Image seated = new(width, sheet.Height);
        for (int y = 0; y < sheet.Height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                seated.Set(x, y, x >= rump ? first.Get(x, y) : cell.Alpha(x - drift, y) == 0 ? 0 : cell.Get(x - drift, y));
            }
        }

        // Where the tail has left the body's side bare, it is given its line back.
        for (int y = 0; y < sheet.Height; y++)
        {
            if (seated.Alpha(rump, y) != 0 && !Black(seated.Get(rump, y)) && seated.Alpha(rump - 1, y) == 0)
            {
                seated.Set(rump - 1, y, 0xFF0F050A);
            }
        }

        sheet.Paste(seated, frame * width, 0);
    }

    Png.Write(path, sheet);
}

bool Near(uint a, uint b)
    => Math.Abs((int)((a >> 16) & 0xFF) - (int)((b >> 16) & 0xFF))
        + Math.Abs((int)((a >> 8) & 0xFF) - (int)((b >> 8) & 0xFF))
        + Math.Abs((int)(a & 0xFF) - (int)(b & 0xFF)) < 60;

string Points(int x, int y, int[] dips) => string.Join(", ", dips.Select(dip => $"new({x}, {y + dip})"));

bool InLeg(Creature creature, int x, int y) => y >= creature.Cut && creature.Legs.Any(leg => x >= leg.From && x < leg.To) && creature.Cloth?.Invoke(x, y) != true;

// Everything that is not a leg, drawn a little lower while it breathes or lands.
void Body(Image frame, Creature creature, Image master, int dip)
{
    for (int y = 0; y < creature.Height - dip; y++)
    {
        for (int x = 0; x < creature.Width; x++)
        {
            if (!InLeg(creature, x, y) && master.Alpha(x, y) != 0)
            {
                frame.Set(x, y + dip, master.Get(x, y));
            }
        }
    }
}

Image Stand(Creature creature, Image master, int dip)
{
    Image frame = new(creature.Width, creature.Height);
    for (int y = creature.Cut; y < creature.Height; y++)
    {
        for (int x = 0; x < creature.Width; x++)
        {
            if (InLeg(creature, x, y) && master.Alpha(x, y) != 0)
            {
                frame.Set(x, y, master.Get(x, y));
            }
        }
    }

    Body(frame, creature, master, dip);
    return frame;
}

// A creature knocked back or sinking, made from its standing frame: the upper body moves as one piece, the head a
// little further, and the legs lean or fold under them with the feet where they were.
Image Recoil(Creature creature, Image master, Func<int, int, bool> head, (int X, int Y) body, (int X, int Y) skull)
{
    Image frame = new(creature.Width, creature.Height);
    for (int y = creature.Cut + body.Y; y < creature.Height; y++)
    {
        bool shin = y < creature.Ankle;
        double down = shin ? (double)(y - creature.Cut - body.Y) / (creature.Ankle - creature.Cut - body.Y) : 1;
        int from = shin ? creature.Cut + (int)Math.Round(down * (creature.Ankle - creature.Cut)) : y;
        int shift = (int)Math.Round(body.X * (1 - down), MidpointRounding.AwayFromZero);
        for (int x = 0; x < creature.Width; x++)
        {
            if (InLeg(creature, x, from) && master.Alpha(x, from) != 0 && x + shift >= 0 && x + shift < creature.Width)
            {
                frame.Set(x + shift, y, master.Get(x, from));
            }
        }
    }

    foreach (bool skulls in new[] { false, true })
    {
        (int dx, int dy) = skulls ? (body.X + skull.X, body.Y + skull.Y) : body;
        for (int y = 0; y < creature.Height; y++)
        {
            for (int x = 0; x < creature.Width; x++)
            {
                if (head(x, y) == skulls && !InLeg(creature, x, y) && master.Alpha(x, y) != 0 && x + dx >= 0 && x + dx < creature.Width && y + dy >= 0 && y + dy < creature.Height)
                {
                    frame.Set(x + dx, y + dy, master.Get(x, y));
                }
            }
        }
    }

    Sweep(frame);
    return frame;
}

// Moves every frame of the first rows so that the leftmost red pixel, which is the eye, stays in one place.
void HoldEye(string path, int size, int rows, (int X, int Y) eye)
{
    Image sheet = Png.Read(path);
    for (int row = 0; row < rows; row++)
    {
        for (int column = 0; column < sheet.Width / size; column++)
        {
            Image cell = sheet.Crop(column * size, row * size, size, size);
            (int X, int Y) at = (from x in Enumerable.Range(0, size) from y in Enumerable.Range(0, size)
                where cell.Alpha(x, y) != 0 && ((cell.Get(x, y) >> 16) & 0xFF) > 180 && ((cell.Get(x, y) >> 8) & 0xFF) < 110 && (cell.Get(x, y) & 0xFF) < 110
                select (x, y)).First();
            Image moved = new(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    (int fromX, int fromY) = (x - eye.X + at.X, y - eye.Y + at.Y);
                    moved.Set(x, y, cell.Alpha(fromX, fromY) == 0 ? 0 : cell.Get(fromX, fromY));
                }
            }

            sheet.Paste(moved, column * size, row * size);
        }
    }

    Png.Write(path, sheet);
}

Image Walk(Creature creature, Image master, int column)
{
    Image frame = new(creature.Width, creature.Height);
    foreach (Gait gait in creature.Gaits)
    {
        Stride(frame, creature, master, gait, ((double)column / columns) + gait.Phase);
    }

    int dip = walkDip[column];
    Body(frame, creature, master, dip);
    Outline(frame, creature, creature.Cut - 1 + dip);
    Sweep(frame);
    return frame;
}

// Where a leg has swung out from under the body, the body's lower edge needs an outline of its own.
void Outline(Image frame, Creature creature, int y)
{
    for (int x = 0; x < creature.Width; x++)
    {
        if (frame.Alpha(x, y) != 0 && frame.Alpha(x, y + 1) == 0)
        {
            frame.Set(x, y, Shade(frame.Get(x, y), 0.4));
        }
    }
}

// Moving a leg can strand a pixel or two of its edge, which would flicker.
void Sweep(Image frame)
{
    HashSet<(int X, int Y)> seen = [];
    for (int y = 0; y < frame.Height; y++)
    {
        for (int x = 0; x < frame.Width; x++)
        {
            if (frame.Alpha(x, y) == 0 || !seen.Add((x, y)))
            {
                continue;
            }

            List<(int X, int Y)> island = [(x, y)];
            for (int i = 0; i < island.Count; i++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        (int X, int Y) next = (island[i].X + dx, island[i].Y + dy);
                        if (frame.Alpha(next.X, next.Y) != 0 && seen.Add(next))
                        {
                            island.Add(next);
                        }
                    }
                }
            }

            if (island.Count <= 8)
            {
                island.ForEach(point => frame.Set(point.X, point.Y, 0));
            }
        }
    }
}

// One leg at a point in its cycle: planted and travelling back for the first half, lifted forward for the second.
void Stride(Image frame, Creature creature, Image master, Gait gait, double phase)
{
    double turn = phase - Math.Floor(phase);
    double reach = turn < 0.5 ? creature.Stride * (1 - (4 * turn)) : creature.Stride * ((4 * (turn - 0.5)) - 1);
    int lift = turn > 0.5 ? (int)Math.Round(creature.Lift * Math.Sin(Math.PI * (turn - 0.5) / 0.5)) : 0;
    Span leg = creature.Legs[gait.Leg];
    double topShift = 0;
    double footShift = reach;
    if (gait.Hip is int hip)
    {
        topShift = hip - Middle(master, leg, creature.Cut, creature.Cut + 2);
        footShift = hip + 1 - Middle(master, leg, creature.Ankle, creature.Height) + reach;
    }

    // A leg drawn short of the bottom edge is lowered by what it lacks, so that its planted foot touches ground.
    int bottom = creature.Height - 1;
    while (!Enumerable.Range(leg.From, leg.To - leg.From).Any(x => master.Alpha(x, bottom) != 0))
    {
        bottom--;
    }

    lift -= creature.Height - 1 - bottom;
    int ankle = creature.Ankle - lift;
    for (int y = creature.Cut; y < Math.Min(creature.Height, creature.Height - lift); y++)
    {
        // The foot keeps its shape; the shin above it shortens to make room for the lift.
        int from = y >= ankle ? y + lift : creature.Cut + (int)Math.Round((y - creature.Cut) * (double)(creature.Ankle - creature.Cut) / (ankle - creature.Cut));
        double down = Math.Clamp((double)(y - creature.Cut) / (ankle - creature.Cut), 0, 1);
        int shift = (int)Math.Round(topShift + ((footShift - topShift) * down), MidpointRounding.AwayFromZero);
        for (int x = leg.From; x < leg.To; x++)
        {
            int to = x + shift;
            if (master.Alpha(x, from) == 0 || to < 0 || to >= creature.Width || creature.Cloth?.Invoke(x, from) == true)
            {
                continue;
            }

            // Where two legs touched there is no outline of their own, so the cut edge gets one.
            bool severed = (x == leg.From && x > 0 && InLeg(creature, x - 1, from) && master.Alpha(x - 1, from) != 0)
                || (x == leg.To - 1 && InLeg(creature, x + 1, from) && master.Alpha(x + 1, from) != 0);
            frame.Set(to, y, Shade(master.Get(x, from), severed ? gait.Light * 0.45 : gait.Light));
        }
    }
}

double Middle(Image master, Span leg, int top, int bottom)
{
    int least = int.MaxValue;
    int most = int.MinValue;
    for (int y = top; y < bottom; y++)
    {
        for (int x = leg.From; x < leg.To; x++)
        {
            if (master.Alpha(x, y) != 0)
            {
                least = Math.Min(least, x);
                most = Math.Max(most, x);
            }
        }
    }

    return (least + most) / 2.0;
}

uint Shade(uint pixel, double light)
    => (pixel & 0xFF000000)
        | ((uint)(((pixel >> 16) & 0xFF) * light) << 16)
        | ((uint)(((pixel >> 8) & 0xFF) * light) << 8)
        | (uint)((pixel & 0xFF) * light);

// Lowers a frame whose feet hang above the bottom edge. Feet are looked for left of centre, so that a weapon
// resting on the ground in front does not count as standing on it.
void Ground(Image sheet, Creature creature, int column, int row)
{
    Image frame = sheet.Crop(column * creature.Width, row * creature.Height, creature.Width, creature.Height);
    int gap = 0;
    while (gap < creature.Height && !Enumerable.Range(0, creature.Width / 2).Any(x => frame.Alpha(x, creature.Height - 1 - gap) != 0))
    {
        gap++;
    }

    if (gap is 0 or > 3)
    {
        return;
    }

    Image lowered = new(creature.Width, creature.Height);
    lowered.Paste(frame.Crop(0, 0, creature.Width, creature.Height - gap), 0, gap);
    sheet.Paste(lowered, column * creature.Width, row * creature.Height);
}

// Lowers the front boot by the one pixel it floats, stretching the shin to meet it. Only what touches the boot's own
// span is moved, and a boot already down is left as it is.
void Plant(Image sheet, Creature creature, int column, int row, int from, int to)
{
    (int left, int bottom) = (column * creature.Width, ((row + 1) * creature.Height) - 1);
    int[] sole = [.. Enumerable.Range(from, to - from + 1).Where(x => sheet.Alpha(left + x, bottom - 1) != 0)];
    if (sole.Length == 0 || Enumerable.Range(sole[0], sole[^1] - sole[0] + 1).Any(x => sheet.Alpha(left + x, bottom) != 0))
    {
        return;
    }

    for (int y = bottom; y > bottom - 8; y--)
    {
        for (int x = sole[0] - 2; x <= sole[^1] + 2; x++)
        {
            sheet.Set(left + x, y, sheet.Get(left + x, y - 1));
        }
    }
}

/// <summary>The columns of a frame that one leg occupies below the cut.</summary>
internal readonly record struct Span(int From, int To);

/// <summary>One leg of a walk: which cut leg, where in the cycle, the hip it hangs from and how lit it is.</summary>
internal sealed record Gait(int Leg, double Phase, int? Hip, double Light);

/// <summary>A sheet to rebuild and how its creature is put together.</summary>
internal sealed record Creature(string Path, int Width, int Height, int Cut, int Ankle, int Stride, int Lift, Span[] Legs, Gait[] Gaits, (int X, int Y)? Saddle)
{
    // What hangs in among the legs without being one, and so stays with the body.
    public Func<int, int, bool>? Cloth { get; init; }
}

/// <summary>
/// Puts one head on every frame of the body sheets. Their marker pixels have alpha 254, red naming the zone (40 is
/// skin) and green the shade; everything else is drawn as it is.
/// </summary>
internal static class Heads
{
    // Rows from one above the crown; columns from four left of the anchor. c skin, b shaded skin, # outline.
    private static readonly string[] Head =
    [
        "...#####..",
        ".#cccccc#.",
        "#cccccccc#",
        "#cccccccc#",
        "#ccccc##c#",
        "##ccccW#c#",
        ".#ccccccc#",
        "..#cccccc#",
        "..#cccccc#",
        ".#bccccc#.",
        "..bcc###..",
    ];

    // The rows of poses as drawn; the one after them is made from the finished run.
    private static readonly int Drawn = 10;

    // The rows from here down are neck, which gives way to a collar.
    private static readonly int Neck = 9;

    public static readonly uint Outline = 0xFF0A0705;
    private static readonly uint White = 0xFFF0F0F0;
    private static readonly uint Skin = 0xFE2802FF;
    private static readonly uint Shaded = 0xFE2801FF;

    // Poses whose heads are tipped too far over for an upright one: flinching back and slumped.
    private static readonly HashSet<(int Row, int Column)> Tipped = [(5, 3), (5, 5)];

    public static bool IsTipped(int row, int column) => Tipped.Contains((row, column));

    public static void Make(int columns)
    {
        string anchorsPath = Path.Combine("Source", "Customization", "BodyAnchors.cs");
        string anchors = File.ReadAllText(anchorsPath);
        foreach (string outfit in new[] { "Tunic", "Armor", "Robe", "Dress" })
        {
            string path = $"Assets/Hero/Body{outfit}.png";
            Image sheet = Png.Read(path);
            int start = anchors.IndexOf($"> {outfit} {{ get; }}", StringComparison.Ordinal);
            int end = anchors.IndexOf("];", start, StringComparison.Ordinal);
            string block = anchors[start..end];
            System.Text.RegularExpressions.Match[] found = System.Text.RegularExpressions.Regex.Matches(block, @"new\((\d+), (\d+), (\d+), (\d+)\)").ToArray();
            (int X, int Y)[] heads = new (int, int)[found.Length];
            for (int frame = 0; frame < found.Length; frame++)
            {
                int x = int.Parse(found[frame].Groups[1].Value);
                int y = int.Parse(found[frame].Groups[2].Value);
                heads[frame] = (x, y);
                if (frame < Drawn * columns && !Tipped.Contains((frame / columns, frame % columns)))
                {
                    Image cell = sheet.Crop(frame % columns * 128, frame / columns * 96, 128, 96);
                    heads[frame] = Find(cell, x, y);

                    // Taking away what bordered an outline frees it too, so a second pass settles the head.
                    Replace(cell, heads[frame].X, heads[frame].Y);
                    Replace(cell, heads[frame].X, heads[frame].Y);
                    sheet.Paste(cell, frame % columns * 128, frame / columns * 96);
                }
            }

            Ink(sheet);
            Png.Write(path, sheet);
            int next = 0;
            string moved = System.Text.RegularExpressions.Regex.Replace(block, @"new\((\d+), (\d+), (\d+), (\d+)\)", match =>
            {
                (int x, int y) = heads[next++];
                return $"new({x}, {y}, {match.Groups[3].Value}, {match.Groups[4].Value})";
            });
            anchors = anchors[..start] + moved + anchors[end..];
        }

        File.WriteAllText(anchorsPath, anchors);
    }

    // Closes gaps in the outline: colored pixels that met open air get a line around them.
    private static void Ink(Image sheet)
    {
        List<(int X, int Y)> bare = [];
        for (int y = 0; y < sheet.Height; y++)
        {
            for (int x = 0; x < sheet.Width; x++)
            {
                // Not across the edge of a frame, which belongs to the next pose.
                if (sheet.Alpha(x, y) == 0
                    && new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) }.Any(next =>
                        next.Item1 / 128 == x / 128 && next.Item2 / 96 == y / 96 && sheet.Alpha(next.Item1, next.Item2) == 254))
                {
                    bare.Add((x, y));
                }
            }
        }

        bare.ForEach(point => sheet.Set(point.X, point.Y, Outline));
    }

    private static bool IsSkin(uint pixel) => pixel >> 24 == 254 && ((pixel >> 16) & 0xFF) / 40 == 1;

    private static bool IsDark(uint pixel)
        => pixel >> 24 == 255 && ((pixel >> 16) & 0xFF) + ((pixel >> 8) & 0xFF) + (pixel & 0xFF) < 80;

    // An outline that also borders clothing or armor belongs to that, and is left alone.
    private static bool Borders(Image cell, int x, int y)
        => IsDark(cell.Get(x, y))
            && new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) }.Any(next =>
                cell.Alpha(next.Item1, next.Item2) != 0
                && cell.Get(next.Item1, next.Item2) != White
                && !IsSkin(cell.Get(next.Item1, next.Item2))
                && !IsDark(cell.Get(next.Item1, next.Item2)));

    // Where the drawn head best agrees with the one to be put there.
    private static (int X, int Y) Find(Image cell, int x, int y)
    {
        (int X, int Y) best = (x, y);
        double most = double.MinValue;
        for (int dy = -4; dy <= 4; dy++)
        {
            for (int dx = -4; dx <= 4; dx++)
            {
                double score = -0.01 * (Math.Abs(dx) + Math.Abs(dy));
                for (int row = 0; row < Neck; row++)
                {
                    for (int column = 0; column < Head[row].Length; column++)
                    {
                        uint pixel = cell.Get(x + dx - 4 + column, y + dy - 1 + row);
                        score += Head[row][column] switch
                        {
                            '.' => IsSkin(pixel) ? -1 : 0,
                            '#' => IsDark(pixel) ? 1 : 0,
                            _ => IsSkin(pixel) ? 1 : -0.5,
                        };
                    }
                }

                if (score > most)
                {
                    most = score;
                    best = (x + dx, y + dy);
                }
            }
        }

        return best;
    }

    private static char At(int column, int row)
        => row >= 0 && row < Head.Length && column >= 0 && column < Head[row].Length ? Head[row][column] : '.';

    private static void Replace(Image cell, int x, int y)
    {
        HashSet<(int X, int Y)> kept = [];
        for (int py = y - 3; py <= y + 10; py++)
        {
            for (int px = x - 6; px <= x + 7; px++)
            {
                if (Borders(cell, px, py))
                {
                    kept.Add((px, py));
                }
            }
        }

        for (int py = y - 2; py < y - 1 + Neck; py++)
        {
            for (int px = x - 5; px <= x + 6; px++)
            {
                uint pixel = cell.Get(px, py);
                if (IsSkin(pixel) || pixel == White || (IsDark(pixel) && !kept.Contains((px, py)) && At(px - x + 4, py - y + 1) != '#'))
                {
                    cell.Set(px, py, 0);
                }
            }
        }

        for (int row = 0; row < Head.Length; row++)
        {
            for (int column = 0; column < Head[row].Length; column++)
            {
                (int px, int py) = (x - 4 + column, y - 1 + row);
                uint pixel = cell.Get(px, py);
                bool free = pixel >> 24 == 0 || IsSkin(pixel) || pixel == White || (row < Neck && IsDark(pixel) && !kept.Contains((px, py)));

                // Nothing else belongs on a face, so the eye and what is around it are always the same.
                free |= row is >= 2 and < 8 && column is >= 3 and <= 8 && pixel >> 24 != 254;
                // An outline already there stays as it is.
                if (Head[row][column] != '.' && free && !(Head[row][column] == '#' && IsDark(pixel)))
                {
                    cell.Set(px, py, Head[row][column] switch
                    {
                        '#' => Outline,
                        'W' => White,
                        'b' => Shaded,
                        _ => Skin,
                    });
                }
            }
        }
    }
}

/// <summary>
/// Draws the row of each body sheet for walking with a weapon in hand. It is the run, whose free arm still swings, but
/// with the weapon arm taken from where the run throws it and carried low in front, swaying a little with the stride.
/// </summary>
internal static class Carrying
{
    private static readonly int Poses = 6;
    private static readonly int Run = 1;
    private static readonly int Row = 10;

    // Where the carrying hand is in each frame, from the head anchor: low in front as when standing, furthest forward
    // as the other hand is furthest back.
    private static readonly (int X, int Y)[] Hand = [(8, 22), (9, 21), (8, 22), (6, 23), (5, 23), (6, 23)];

    // The frame of the run whose forward forearm is the one carried.
    private static readonly int Source = 1;

    // Shaded cloth, for what a hand resting over the hip leaves behind.
    private static readonly uint Cloth = 0xFE5001FF;

    // All positions are from the head anchor. Front: the first row and, for it and those below, the column the body ends
    // at in each of the first three frames, past which is only the weapon arm. Back: the same behind, for the last three.
    // Near: the lowest row of the free arm in each frame where it is in front, hiding what is carried beyond it. Piece: the
    // forearm and hand to carry, as columns, rows and where its hand is. Sleeve: the rows of its first column.
    private static readonly Dictionary<string, Figure> Figures = new()
    {
        ["Tunic"] = new(
            [(13, [1, 1, 1, 1, 0, -1, -2]), (13, [1, 1, 1, 1, 0, -1, -1, -2]), (14, [2, 2, 1, 1, 0, 0, -1, -2])],
            [(9, [-9, -9, -10, -10, -10, -10, -10, -10, -10, -9, -9, -9, -9, -10]), (9, [-8, -9, -10, -10, -10, -10, -9, -9, -9, -8, -8, -8, -9, -9]), (10, [-10, -10, -10, -10, -10, -10, -10, -10, -10, -10, -10, -10, -10, -10, -10])],
            [null, null, null, 20, 18, 21],
            (2, 8, 13, 19),
            (6, 16),
            (15, 19),
            0),
        ["Armor"] = new(
            [(13, [3, 3, 2, 1, 1, 0, 0]), (13, [3, 3, 2, 2, 1, 1, 0]), (13, [3, 3, 2, 1, 1, 0, 0])],
            [(11, [-9, -9, -9, -9, -9, -8, -8, -9, -9, -10]), (11, [-10, -9, -9, -9, -9, -9, -9, -9, -10, -10]), (11, [-10, -9, -9, -9, -9, -9, -9, -9, -10])],
            [null, null, null, 20, 19, 19],
            (3, 10, 13, 18),
            (7, 15),
            (14, 18),
            0),
        ["Robe"] = new(
            [(15, [2, 1, 1, 1, 1, 1, 1, 1]), (15, [2, 1, 1, 1, 1, 1, 1, 1]), (15, [1, 1, 1, 1, 1, 1, 1, 1])],
            [(11, [-9, -9, -9, -8, -8, -8, -8, -9, -9, -8, -8, -8, -8, -9]), (11, [-9, -8, -8, -8, -8, -8, -8, -8, -8, -9, -9, -10]), (11, [-8, -8, -8, -8, -8, -9, -9, -10, -9, -9, -9, -9, -10])],
            [null, null, null, 20, 19, 23],
            (2, 9, 16, 22),
            (6, 18),
            (16, 22),
            1),
        ["Dress"] = new(
            [(14, [2, 0, 1, 0, 0, -1]), (14, [1, 1, 0, 0, 0, -1]), (14, [3, 1, 1, 0, 1, 1, 0])],
            [(11, [-6, -6, -6, -6, -6, -6, -6, -6]), (11, [-5, -5, -5, -5, -5, -5, -5, -6, -6, -7]), (17, [-6, -5, -5, -6])],
            [null, null, 20, 17, 17, 19],
            (2, 9, 14, 20),
            (6, 17),
            (16, 20),
            0),
    };

    private sealed record Figure(
        (int Row, int[] Columns)[] Front,
        (int Row, int[] Columns)[] Back,
        int?[] Near,
        (int Left, int Right, int Top, int Bottom) Piece,
        (int X, int Y) Grip,
        (int Top, int Bottom) Sleeve,
        int Lower);

    public static void Make(int columns)
    {
        string anchorsPath = Path.Combine("Source", "Customization", "BodyAnchors.cs");
        string anchors = File.ReadAllText(anchorsPath);
        foreach ((string outfit, Figure figure) in Figures)
        {
            string path = $"Assets/Hero/Body{outfit}.png";
            Image read = Png.Read(path);
            Image sheet = new(read.Width, (Row + 1) * 96);
            sheet.Paste(read.Crop(0, 0, read.Width, Row * 96), 0, 0);

            int start = anchors.IndexOf($"> {outfit} {{ get; }}", StringComparison.Ordinal);
            int end = anchors.IndexOf("];", start, StringComparison.Ordinal);
            string block = anchors[start..end];
            (int X, int Y)[] heads = System.Text.RegularExpressions.Regex.Matches(block, @"new\((\d+), (\d+), (\d+), (\d+)\)")
                .Select(match => (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value)))
                .ToArray();
            Image source = sheet.Crop(Source * 128, Run * 96, 128, 96);
            for (int column = 0; column < Poses; column++)
            {
                Image cell = Draw(figure, sheet.Crop(column * 128, Run * 96, 128, 96), heads[(Run * columns) + column], column, source, heads[(Run * columns) + Source]);
                sheet.Paste(cell, column * 128, Row * 96);
            }

            Png.Write(path, sheet);
            int next = 0;
            string moved = System.Text.RegularExpressions.Regex.Replace(block, @"new\((\d+), (\d+), (\d+), (\d+)\)", match =>
            {
                int pose = next++;
                if (pose < Row * columns || pose >= (Row + 1) * columns)
                {
                    return match.Value;
                }

                int column = pose - (Row * columns);
                (int x, int y) = heads[(Run * columns) + column];
                return $"new({x}, {y}, {x + Hand[column].X}, {y + Hand[column].Y + figure.Lower})";
            });
            anchors = anchors[..start] + moved + anchors[end..];
        }

        File.WriteAllText(anchorsPath, anchors);
    }

    private static Image Draw(Figure figure, Image cell, (int X, int Y) head, int column, Image source, (int X, int Y) from)
    {
        bool ahead = column < Poses / 2;
        (int first, int[] edges) = ahead ? figure.Front[column] : figure.Back[column - (Poses / 2)];
        for (int row = 0; row < edges.Length; row++)
        {
            int y = head.Y + first + row;
            for (int x = ahead ? edges[row] + 1 : -24; x < (ahead ? 20 : edges[row]); x++)
            {
                cell.Set(head.X + x, y, 0);
            }

            cell.Set(head.X + edges[row], y, Heads.Outline);
        }

        if (!ahead)
        {
            for (int y = head.Y + 15; y < head.Y + 27; y++)
            {
                for (int x = head.X - 14; x < head.X - 3; x++)
                {
                    if (Zone(cell.Get(x, y)) is 1 or 4)
                    {
                        cell.Set(x, y, Cloth);
                    }
                }
            }
        }

        (int left, int right, int top, int bottom) = figure.Piece;
        int shift = Hand[column].X - figure.Grip.X;
        int fall = Hand[column].Y + figure.Lower - figure.Grip.Y;
        int palm = figure.Grip.X - 2;
        int? near = figure.Near[column];
        for (int along = left + Math.Min(-3 - (left + shift), 0); along <= right; along++)
        {
            // The sleeve slopes down from the elbow to the hand, which keeps its shape.
            int drop = along >= palm ? fall : fall - Math.Min(4, (int)Math.Round((palm - along) * 0.8));
            (int upper, int lower) = along >= palm ? (top, bottom) : figure.Sleeve;
            for (int row = upper; row <= lower; row++)
            {
                uint pixel = source.Get(from.X + Math.Max(along, left), from.Y + row);
                (int x, int y) = (along + shift, row + drop);

                // It is the far arm, so it stays behind the body and the free arm, showing only past them or below.
                bool covered = cell.Get(head.X + x, head.Y + y) >> 24 != 0;
                if (pixel >> 24 != 0 && !(covered && (x < 0 || y <= near)))
                {
                    cell.Set(head.X + x, head.Y + y, pixel);
                }
            }
        }

        return cell;
    }

    private static int Zone(uint pixel) => pixel >> 24 == 254 ? (int)((pixel >> 16) & 0xFF) / 40 : 0;
}

/// <summary>
/// Draws the row of each body sheet for walking behind a raised guard: the guard as it is held above the legs, and
/// under it a short step in six frames. Boots are those of the guard, moved whole; what shows of the legs above them
/// is drawn afresh, and a skirt hides all but the boots.
/// </summary>
internal static class Guarding
{
    private static readonly int Poses = 6;
    private static readonly int Held = 31;
    private static readonly int Row = 11;

    // Where the near foot is in each frame, ahead of the middle of the figure, and whether it is off the ground. The
    // far foot is half a stride on. A foot on the ground goes back four pixels a frame, as far as the body walks then.
    private static readonly (int Along, bool Raised)[] Step = [(6, false), (2, false), (-2, false), (-6, false), (-2, true), (2, true)];

    // Middle: the column the feet pass each other at. Boot: the part of the held pose that is the front boot, and the
    // column of its ankle in the cell. Hip: the row the legs hang from, or null where a skirt covers them. Lift: how
    // high a foot is raised. Keep: which pixels of the held pose are not legs.
    private static readonly Dictionary<string, Figure> Figures = new()
    {
        ["Tunic"] = new(63, (67, 76, 87, 95), 71, 77, 2, (x, y) => y <= 76 || (y == 77 && x < 68)),
        ["Armor"] = new(63, (67, 76, 86, 95), 70, 80, 2, (x, y) => y <= 77 || (y <= 80 && x is >= 59 and <= 70) || (y <= 85 && x is >= 62 and <= 69)),
        ["Robe"] = new(62, (68, 75, 93, 95), 71, null, 1, (x, y) => y <= 92),
        ["Dress"] = new(63, (68, 75, 90, 95), 70, null, 2, (x, y) => y <= 88 || (y == 89 && x is >= 55 and <= 71) || (y == 90 && x is >= 59 and <= 65)),
    };

    private sealed record Figure(int Middle, (int Left, int Right, int Top, int Bottom) Boot, int Ankle, int? Hip, int Lift, Func<int, int, bool> Keep);

    public static void Make(int columns)
    {
        string anchorsPath = Path.Combine("Source", "Customization", "BodyAnchors.cs");
        string anchors = File.ReadAllText(anchorsPath);
        foreach ((string outfit, Figure figure) in Figures)
        {
            string path = $"Assets/Hero/Body{outfit}.png";
            Image read = Png.Read(path);
            Image sheet = new(read.Width, (Row + 1) * 96);
            sheet.Paste(read.Crop(0, 0, read.Width, Row * 96), 0, 0);

            Image held = sheet.Crop(Held % columns * 128, Held / columns * 96, 128, 96);
            for (int column = 0; column < Poses; column++)
            {
                sheet.Paste(Draw(figure, held, column), column * 128, Row * 96);
            }

            Png.Write(path, sheet);

            int start = anchors.IndexOf($"> {outfit} {{ get; }}", StringComparison.Ordinal);
            int end = anchors.IndexOf("];", start, StringComparison.Ordinal);
            string block = anchors[start..end];
            System.Text.RegularExpressions.Match guard = System.Text.RegularExpressions.Regex.Matches(block, @"new\((\d+), (\d+), (\d+), (\d+)\)")[Held];
            int next = 0;
            string moved = System.Text.RegularExpressions.Regex.Replace(block, @"new\((\d+), (\d+), (\d+), (\d+)\)", match =>
            {
                int pose = next++;
                if (pose < Row * columns || pose >= (Row + 1) * columns)
                {
                    return match.Value;
                }

                int dip = Dip(pose - (Row * columns));
                return $"new({guard.Groups[1].Value}, {int.Parse(guard.Groups[2].Value) + dip}, {guard.Groups[3].Value}, {int.Parse(guard.Groups[4].Value) + dip})";
            });
            anchors = anchors[..start] + moved + anchors[end..];
        }

        File.WriteAllText(anchorsPath, anchors);
    }

    // The body sinks a pixel as a foot comes down at the end of its stride.
    private static int Dip(int column) => column % 3 == 0 ? 1 : 0;

    private static Image Draw(Figure figure, Image held, int column)
    {
        Image cell = new(128, 96);
        int dip = Dip(column);

        // The far leg goes down first, shaded, and the near one over it.
        Leg(cell, figure, held, Step[(column + (Poses / 2)) % Poses], dip, true);
        Leg(cell, figure, held, Step[column], dip, false);
        for (int y = 0; y < 96 - dip; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (held.Alpha(x, y) != 0 && figure.Keep(x, y))
                {
                    cell.Set(x, y + dip, held.Get(x, y));
                }
            }
        }

        Close(cell);
        return cell;
    }

    private static void Leg(Image cell, Figure figure, Image held, (int Along, bool Raised) step, int dip, bool far)
    {
        int ankle = figure.Middle + step.Along + (far ? 1 : 0);
        int lift = step.Raised ? figure.Lift : 0;
        (int left, int right, int top, int bottom) = figure.Boot;
        if (figure.Hip is int hip)
        {
            Image limb = new(128, 96);
            (int fromX, int fromY) = (figure.Middle + (far ? 3 : -1), hip + dip - 1);
            (int toX, int toY) = (ankle, top - lift);

            // The knee leads, further so in the leg that is swinging through.
            (double kneeX, double kneeY) = (((fromX + toX) / 2.0) + (step.Raised ? 2.5 : 0.5), (fromY + toY) / 2.0);
            for (int y = fromY; y <= toY; y++)
            {
                double x = y < kneeY
                    ? fromX + ((kneeX - fromX) * (y - fromY) / Math.Max(kneeY - fromY, 1))
                    : kneeX + ((toX - kneeX) * (y - kneeY) / Math.Max(toY - kneeY, 1));
                int middle = (int)Math.Floor(x + 0.5);
                for (int across = -2; across <= 2; across++)
                {
                    limb.Set(middle + across, y, far ? 0xFE7801FF : 0xFE7802FF);
                }
            }

            Outline(limb);
            Over(cell, limb);
        }

        Image boot = new(128, 96);
        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
            {
                uint pixel = held.Get(x, y);
                if (pixel >> 24 != 0)
                {
                    boot.Set(x - figure.Ankle + ankle, y - lift, far ? Darker(pixel) : pixel);
                }
            }
        }

        Over(cell, boot);
    }

    // Raw colors only: a boot holds no markers, and the outline stays as dark as it was.
    private static uint Darker(uint pixel)
        => pixel >> 24 != 255
            ? pixel
            : 0xFF000000 | ((((pixel >> 16) & 0xFF) * 3 / 4) << 16) | ((((pixel >> 8) & 0xFF) * 3 / 4) << 8) | ((pixel & 0xFF) * 3 / 4);

    private static void Over(Image cell, Image layer)
    {
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (layer.Alpha(x, y) != 0)
                {
                    cell.Set(x, y, layer.Get(x, y));
                }
            }
        }
    }

    // A limb's sides get a line; its ends run into the body above and the boot below.
    private static void Outline(Image cell)
    {
        List<(int X, int Y)> around = [];
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (cell.Alpha(x, y) == 0 && (cell.Alpha(x - 1, y) == 254 || cell.Alpha(x + 1, y) == 254))
                {
                    around.Add((x, y));
                }
            }
        }

        around.ForEach(point => cell.Set(point.X, point.Y, Heads.Outline));
    }

    // Whatever dyed cloth or skin now meets open air, above or beside it, gets a line there.
    private static void Close(Image cell)
    {
        List<(int X, int Y)> bare = [];
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (cell.Alpha(x, y) == 0
                    && (cell.Alpha(x - 1, y) == 254 || cell.Alpha(x + 1, y) == 254 || cell.Alpha(x, y - 1) == 254 || cell.Alpha(x, y + 1) == 254))
                {
                    bare.Add((x, y));
                }
            }
        }

        bare.ForEach(point => cell.Set(point.X, point.Y, Heads.Outline));
    }
}

/// <summary>
/// Draws the row of each body sheet for striking in mid-air, which with the standing swing's planted legs looks like
/// nothing of the kind: the upper body of a swing set on the legs of the jump, or of the sprint.
/// </summary>
internal static class Leaping
{
    private static readonly int Row = 12;

    // Each frame is the upper body of one pose set on the legs of another, belt on belt: three of an overhead chop with
    // the legs of a jump, then three of a flying lunge with the legs of the sprint.
    private static readonly (int Upper, int Legs)[] Frames = [(43, 14), (21, 15), (22, 16), (46, 49), (56, 50), (44, 48)];

    // Where a forward hand that is not the marked arm hangs below the belt of a legs pose, as the first column and last
    // row of what is left behind.
    private static readonly Dictionary<(string Outfit, int Frame), (int Column, int Row)> Dangling = new() { [("Armor", 5)] = (70, 76) };

    public static int Upper(int column) => Frames[column].Upper;

    public static int First(int columns) => Row * columns;

    // The new poses whose upper body comes from any of these.
    public static IEnumerable<int> Built(int[] poses, int columns)
        => Enumerable.Range(0, Frames.Length).Where(column => poses.Contains(Frames[column].Upper)).Select(column => (Row * columns) + column);

    public static void Make(int columns)
    {
        string anchorsPath = Path.Combine("Source", "Customization", "BodyAnchors.cs");
        string hipsPath = Path.Combine("Source", "Customization", "HipAnchors.cs");
        string anchors = File.ReadAllText(anchorsPath);
        string hips = File.ReadAllText(hipsPath);
        foreach (string outfit in new[] { "Tunic", "Armor", "Robe", "Dress" })
        {
            string path = $"Assets/Hero/Body{outfit}.png";
            Image read = Png.Read(path);
            Image sheet = new(read.Width, (Row + 1) * 96);
            sheet.Paste(read.Crop(0, 0, read.Width, Row * 96), 0, 0);

            int start = anchors.IndexOf($"> {outfit} {{ get; }}", StringComparison.Ordinal);
            int end = anchors.IndexOf("];", start, StringComparison.Ordinal);
            string block = anchors[start..end];
            int[][] heads = System.Text.RegularExpressions.Regex.Matches(block, @"new\((\d+), (\d+), (\d+), (\d+)\)")
                .Select(match => match.Groups.Values.Skip(1).Select(group => int.Parse(group.Value)).ToArray())
                .ToArray();
            int hipStart = hips.IndexOf($"> {outfit} {{ get; }}", StringComparison.Ordinal);
            int hipEnd = hips.IndexOf("];", hipStart, StringComparison.Ordinal);
            string hipBlock = hips[hipStart..hipEnd];
            (int X, int Y, bool Trailing)[] belts = System.Text.RegularExpressions.Regex.Matches(hipBlock, @"new\((-?\d+), (-?\d+)(, true)?\)")
                .Select(match => (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value), match.Groups[3].Success))
                .ToArray();

            (int X, int Y) Belt(int pose) => (heads[pose][0] + belts[pose].X, heads[pose][1] + belts[pose].Y);
            (int X, int Y) Shift(int column)
                => (Belt(Frames[column].Legs).X - Belt(Frames[column].Upper).X, Belt(Frames[column].Legs).Y - Belt(Frames[column].Upper).Y);

            for (int column = 0; column < Frames.Length; column++)
            {
                (int upper, int legs) = Frames[column];
                Image cell = new(128, 96);
                (int Column, int Row)? dangling = Dangling.TryGetValue((outfit, column), out (int Column, int Row) found) ? found : null;
                Lower(cell, sheet.Crop(legs % columns * 128, legs / columns * 96, 128, 96), outfit, legs, heads[legs], Belt(legs).Y, dangling);
                Torso(cell, sheet.Crop(upper % columns * 128, upper / columns * 96, 128, 96), outfit, upper, heads[upper], Belt(upper).Y, Shift(column));
                Strays(cell);
                Close(cell);
                sheet.Paste(cell, column * 128, Row * 96);
            }

            Png.Write(path, sheet);

            int next = 0;
            string moved = System.Text.RegularExpressions.Regex.Replace(block, @"new\((\d+), (\d+), (\d+), (\d+)\)", match =>
            {
                int column = next++ - (Row * columns);
                if (column < 0)
                {
                    return match.Value;
                }

                int[] upper = heads[Frames[column].Upper];
                (int x, int y) = Shift(column);
                return $"new({upper[0] + x}, {upper[1] + y}, {upper[2] + x}, {upper[3] + y})";
            });
            anchors = anchors[..start] + moved + anchors[end..];

            // The belt is that of the upper body, and whether it trails is up to the legs.
            int hip = 0;
            string worn = System.Text.RegularExpressions.Regex.Replace(hipBlock, @"new\((-?\d+), (-?\d+)(, true)?\)", match =>
            {
                int column = hip++ - (Row * columns);
                if (column < 0)
                {
                    return match.Value;
                }

                (int upper, int legs) = Frames[column];
                return $"new({belts[upper].X}, {belts[upper].Y}{(belts[legs].Trailing ? ", true" : "")})";
            });
            hips = hips[..hipStart] + worn + hips[hipEnd..];
        }

        File.WriteAllText(anchorsPath, anchors);
        File.WriteAllText(hipsPath, hips);
    }

    // What is below the belt, less the hands and arms that swing there.
    private static void Lower(Image cell, Image pose, string outfit, int index, int[] head, int belt, (int Column, int Row)? dangling)
    {
        Image kept = new(128, 96);
        HashSet<(int X, int Y)> taken = [];

        // What is cut off just above may leave its line below, so what is taken is noted from a little higher.
        for (int y = belt - 2; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                uint pixel = pose.Get(x, y);
                bool hand = Zone(pixel) == 4 || (Zone(pixel) == 1 && outfit is "Tunic" or "Armor");
                bool left = dangling is (int column, int row) && x >= column && y <= row;
                if (pixel >> 24 == 0)
                {
                    continue;
                }

                if (y <= belt + 1 || hand || left || Arms.Covers(outfit, index, x - head[0], y - head[1]))
                {
                    taken.Add((x, y));
                }
                else
                {
                    kept.Set(x, y, pixel);
                }
            }
        }

        // A line round what was taken goes too, where it has nothing left to go round.
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                bool orphaned = Dark(kept.Get(x, y)) && Enumerable.Range(0, 25).Any(near => taken.Contains((x + (near % 5) - 2, y + (near / 5) - 2)))
                    && !Enumerable.Range(0, 9).Any(near => Body(kept, x + (near % 3) - 1, y + (near / 3) - 1));
                if (kept.Alpha(x, y) != 0 && !orphaned)
                {
                    cell.Set(x, y, kept.Get(x, y));
                }
            }
        }
    }

    // What is above the belt, with whatever of its arms hangs lower and the line round that.
    private static void Torso(Image cell, Image pose, string outfit, int index, int[] head, int belt, (int X, int Y) shift)
    {
        bool Hanging(int x, int y)
            => pose.Alpha(x, y) != 0 && !Dark(pose.Get(x, y)) && (Zone(pose.Get(x, y)) == 4 || Arms.Covers(outfit, index, x - head[0], y - head[1]));

        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (pose.Alpha(x, y) == 0)
                {
                    continue;
                }

                bool belongs = y <= belt + 1 || Zone(pose.Get(x, y)) == 4 || Arms.Covers(outfit, index, x - head[0], y - head[1])
                    || (Dark(pose.Get(x, y)) && Enumerable.Range(0, 9).Any(near => Hanging(x + (near % 3) - 1, y + (near / 3) - 1)));
                (int toX, int toY) = (x + shift.X, y + shift.Y);
                if (belongs && toX is >= 0 and < 128 && toY is >= 0 and < 96)
                {
                    cell.Set(toX, toY, pose.Get(x, y));
                }
            }
        }
    }

    // Scraps the cut left floating are taken away.
    private static void Strays(Image cell)
    {
        HashSet<(int X, int Y)> seen = [];
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (cell.Alpha(x, y) == 0 || !seen.Add((x, y)))
                {
                    continue;
                }

                List<(int X, int Y)> piece = [(x, y)];
                for (int at = 0; at < piece.Count; at++)
                {
                    for (int near = 0; near < 9; near++)
                    {
                        (int, int) next = (piece[at].X + (near % 3) - 1, piece[at].Y + (near / 3) - 1);
                        if (cell.Alpha(next.Item1, next.Item2) != 0 && seen.Add(next))
                        {
                            piece.Add(next);
                        }
                    }
                }

                if (piece.Count < 20)
                {
                    piece.ForEach(point => cell.Set(point.X, point.Y, 0));
                }
            }
        }
    }

    // Whatever dyed cloth or skin now meets open air gets a line there.
    private static void Close(Image cell)
    {
        List<(int X, int Y)> bare = [];
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (cell.Alpha(x, y) == 0
                    && (cell.Alpha(x - 1, y) == 254 || cell.Alpha(x + 1, y) == 254 || cell.Alpha(x, y - 1) == 254 || cell.Alpha(x, y + 1) == 254))
                {
                    bare.Add((x, y));
                }
            }
        }

        bare.ForEach(point => cell.Set(point.X, point.Y, Heads.Outline));
    }

    private static int Zone(uint pixel) => pixel >> 24 == 254 ? (int)((pixel >> 16) & 0xFF) / 40 : 0;

    private static bool Dark(uint pixel) => pixel >> 24 == 255 && ((pixel >> 16) & 0xFF) < 30 && ((pixel >> 8) & 0xFF) < 30 && (pixel & 0xFF) < 30;

    private static bool Body(Image cell, int x, int y) => cell.Alpha(x, y) != 0 && !Dark(cell.Get(x, y));
}

/// <summary>Takes out what keying and resampling generated art left behind.</summary>
internal static class Figures
{
    // Zone 6 is skin with color rising in it, so that both follow the skin chosen: level 0 a blush, level 1 the lips.
    private static readonly uint Blush = 0xFEF000FF;
    private static readonly uint Lips = 0xFEF001FF;

    // The darkest shade of the skin, which makes a softer line than the outline.
    private static readonly uint Brow = 0xFE2800FF;

    public static void Make(int columns)
    {
        string anchors = File.ReadAllText(Path.Combine("Source", "Customization", "BodyAnchors.cs"));
        foreach (string outfit in new[] { "Tunic", "Armor", "Robe", "Dress" })
        {
            Image sheet = Png.Read($"Assets/Hero/Body{outfit}.png");
            int start = anchors.IndexOf($"> {outfit} {{ get; }}", StringComparison.Ordinal);
            string block = anchors[start..anchors.IndexOf("];", start, StringComparison.Ordinal)];
            System.Text.RegularExpressions.Match[] heads = System.Text.RegularExpressions.Regex.Matches(block, @"new\((\d+), (\d+), (\d+), (\d+)\)").ToArray();
            for (int pose = 0; pose < heads.Length; pose++)
            {
                (int left, int top) = (pose % columns * 128, pose / columns * 96);
                Image cell = sheet.Crop(left, top, 128, 96);

                // Skirts and plate flare enough already, and widened they only grow notches.
                // The last row is the run again with a weapon carried, and is shaped as the run is.
                // The row after that walks under the guard, and above the waist is shaped as the guard is.
                // The row after that strikes in mid-air, with the upper body of another pose over legs that keep their hips.
                int upper = pose >= 72 ? Leaping.Upper(pose - 72) : pose;
                (int? bust, int? waist, bool hips, bool arm) = Of(upper >= 66 ? 31 : upper >= 60 ? upper - 54 : upper);
                Shape(cell, int.Parse(heads[pose].Groups[1].Value), int.Parse(heads[pose].Groups[2].Value), (bust, waist, hips && pose < 72, arm), outfit == "Tunic");
                if (!Heads.IsTipped(upper / columns, upper % columns))
                {
                    Face(cell, int.Parse(heads[pose].Groups[1].Value), int.Parse(heads[pose].Groups[2].Value));
                }

                Line(cell);
                sheet.Paste(cell, left, top);
            }

            Png.Write($"Assets/Hero/Body{outfit}Feminine.png", sheet);
        }
    }

    // Where the chest and waist show in each pose, in rows below the head anchor; null where an arm or the lean hides it.
    private static (int? Bust, int? Waist, bool Hips, bool Arm) Of(int pose)
        => pose switch
        {
            <= 5 or 18 or 23 => (15, 20, true, true),
            6 or 8 => (13, 20, true, false),
            7 => (14, 20, true, false),
            19 or 55 => (null, 20, true, true),
            20 or 43 or 59 => (15, 20, true, false),
            21 or 44 or 45 or 54 or 56 => (17, 20, true, false),
            >= 37 and <= 41 => (16, 20, true, false),
            9 or 10 or 11 or 22 or 30 or 31 or 32 or 36 or 42 or 46 or 58 => (null, 20, true, false),
            12 or 17 => (13, null, false, false),
            >= 13 and <= 16 => (13, 19, false, false),
            _ => (null, null, false, false),
        };

    private static void Shape(Image cell, int x, int y, (int? Bust, int? Waist, bool Hips, bool Arm) plan, bool widens)
    {
        if (plan.Arm)
        {
            for (int row = y + 11; row <= y + 18; row++)
            {
                if (Edge(cell, x, row, -1, 11) is int back)
                {
                    Pinch(cell, back, row, -1);
                }
            }
        }

        if (plan.Waist is int waist)
        {
            for (int row = y + waist - 1; row <= y + waist + 2; row++)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    if (Edge(cell, x, row, side, 9) is int edge)
                    {
                        Pinch(cell, edge, row, side);
                    }
                }
            }

            if (plan.Hips && widens)
            {
                // No lower than the body dips when standing, or a pixel of the legs would come and go with each breath.
                for (int row = y + waist + 3; row <= y + waist + 6; row++)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        if (Outermost(cell, x, row, side, 10) is int edge)
                        {
                            Swell(cell, edge, row, side, 1, 0);
                        }
                    }
                }
            }
        }

        if (plan.Bust is int bust)
        {
            bool grown = false;
            foreach ((int row, int reach, int light) in new[] { (bust - 1, 1, 0), (bust, 2, 0), (bust + 1, 2, 0), (bust + 2, 1, -1) })
            {
                if (Edge(cell, x, y + row, 1, 9) is int edge)
                {
                    grown |= Swell(cell, edge, y + row, 1, reach, light);
                }
            }

            // A shadow under it, so that it reads as round rather than as a wider body.
            if (grown && Edge(cell, x, y + bust + 3, 1, 9) is int under)
            {
                for (int column = under - 3; column < under; column++)
                {
                    uint pixel = At(cell, column, y + bust + 3);
                    if (Zone(pixel) is 2 or 3)
                    {
                        Put(cell, column, y + bust + 3, Shade(pixel, -1));
                    }
                }
            }
        }
    }

    // Whatever now meets open air gets a line around it.
    private static void Line(Image cell)
    {
        List<(int X, int Y)> bare = [];
        for (int row = 0; row < cell.Height; row++)
        {
            for (int column = 0; column < cell.Width; column++)
            {
                if (At(cell, column, row) >> 24 == 0
                    && new[] { (column - 1, row), (column + 1, row), (column, row - 1), (column, row + 1) }.Any(next => At(cell, next.Item1, next.Item2) >> 24 == 254))
                {
                    bare.Add((column, row));
                }
            }
        }

        bare.ForEach(point => cell.Set(point.X, point.Y, Heads.Outline));
    }

    // A softer brow, a blush, small lips and a tapered jaw. The eye stays the masculine one, so that both figures have
    // the same face. Only the face's own skin is painted, as a hand may be raised in front of it.
    private static void Face(Image cell, int x, int y)
    {
        bool Skin(int right, int down) => Zone(At(cell, x + right, y + down)) == 1;
        bool Dark(int right, int down) => IsDark(At(cell, x + right, y + down));
        bool Open(int right, int down) => At(cell, x + right, y + down) >> 24 == 0;
        void Paint(int right, int down, uint pixel) => Put(cell, x + right, y + down, pixel);

        // The brow and blush go on only where the eye they belong to shows.
        if (Dark(2, 3) && Skin(1, 5) && Skin(2, 5))
        {
            Paint(2, 3, Brow);
            Paint(1, 5, Blush);
            Paint(2, 5, Blush);
        }

        if (!Skin(3, 7))
        {
            return;
        }

        Paint(3, 7, Lips);
        if (Skin(4, 7) && Dark(5, 7) && Open(6, 7))
        {
            Paint(4, 7, Heads.Outline);
            Paint(5, 7, 0);
        }

        foreach (int right in new[] { 2, 3 })
        {
            if (Skin(right, 8))
            {
                Paint(right, 8, Heads.Outline);
            }
        }

        if (Dark(4, 8) && Open(5, 8))
        {
            Paint(4, 8, 0);
        }
    }

    // The last pixel of the unbroken run from a point inside the body, or null if it goes on too far to be the body.
    private static int? Edge(Image cell, int x, int y, int side, int limit)
    {
        if (At(cell, x, y) >> 24 == 0)
        {
            return null;
        }

        for (int step = 1; step <= limit; step++)
        {
            if (At(cell, x + (side * step), y) >> 24 == 0)
            {
                return x + (side * (step - 1));
            }
        }

        return null;
    }

    // As Edge, but past any gap, such as the one between the legs.
    private static int? Outermost(Image cell, int x, int y, int side, int limit)
    {
        for (int step = limit + 2; step >= 0; step--)
        {
            if (At(cell, x + (side * step), y) >> 24 != 0)
            {
                return step <= limit ? x + (side * step) : null;
            }
        }

        return null;
    }

    // Takes a pixel off an edge, moving the outline in. Hands are never cut into, since weapons are held to them.
    private static void Pinch(Image cell, int edge, int y, int side)
    {
        uint line = At(cell, edge, y);
        if (IsDark(line) && !NearSkin(cell, edge, y, side, 4) && At(cell, edge - (side * 2), y) >> 24 != 0)
        {
            Put(cell, edge - side, y, line);
            Put(cell, edge, y, 0);
        }
    }

    private static bool Swell(Image cell, int edge, int y, int side, int by, int light)
    {
        // Dyed cloth or skin before anything painted on it, so that lacing and buckles are not smeared outward.
        uint[] inward = [.. Enumerable.Range(1, 5).Select(step => At(cell, edge - (side * step), y))];
        uint fill = inward.FirstOrDefault(pixel => pixel >> 24 == 254);
        if (fill == 0)
        {
            fill = inward.Take(3).FirstOrDefault(pixel => pixel >> 24 != 0 && !IsDark(pixel));
        }

        if (fill == 0 || NearSkin(cell, edge, y, side, 3) || Enumerable.Range(1, by).Any(step => At(cell, edge + (side * step), y) >> 24 != 0))
        {
            return false;
        }

        uint line = At(cell, edge, y);
        for (int step = 0; step < by; step++)
        {
            Put(cell, edge + (side * step), y, Shade(fill, light));
        }

        Put(cell, edge + (side * by), y, IsDark(line) ? line : Shade(fill, -1));
        return true;
    }

    private static uint At(Image cell, int x, int y)
        => x < 0 || y < 0 || x >= cell.Width || y >= cell.Height ? 0 : cell.Get(x, y);

    private static void Put(Image cell, int x, int y, uint pixel)
    {
        if (x >= 0 && y >= 0 && x < cell.Width && y < cell.Height)
        {
            cell.Set(x, y, pixel);
        }
    }

    // A marker pixel names what it is in its red and how light it is in its green.
    private static int Zone(uint pixel) => pixel >> 24 == 254 ? (int)((pixel >> 16) & 0xFF) / 40 : 0;

    private static uint Shade(uint pixel, int by)
    {
        if (pixel >> 24 != 254)
        {
            return pixel;
        }

        int level = (int)((pixel >> 8) & 0xFF);
        int shaded = Math.Clamp(level + by, Math.Min(level, 1), Math.Max(level, 3));
        return (pixel & 0xFFFF00FF) | ((uint)shaded << 8);
    }

    private static bool IsSkin(uint pixel) => Zone(pixel) is 1 or 4;

    private static bool IsDark(uint pixel)
        => pixel >> 24 == 255 && ((pixel >> 16) & 0xFF) + ((pixel >> 8) & 0xFF) + (pixel & 0xFF) < 80;

    private static bool NearSkin(Image cell, int edge, int y, int side, int reach)
        => Enumerable.Range(0, reach).Any(step => IsSkin(At(cell, edge - (side * step), y)));
}

internal static class Tidy
{
    // Magenta spilt from the keyed background becomes the warm brown it was spilt on.
    public static void Warm(Image sheet)
        => Recolor(sheet, (hue, saturation, _, green, blue) => hue is >= 0.75 and <= 0.97 && saturation > 0.3 && blue > green * 1.25 ? (0.03, saturation * 0.85) : null);

    public static void Grey(Image sheet)
        => Recolor(sheet, (hue, saturation, value, _, _) => hue is >= 0.45 and <= 0.62 && value > 0.55 && saturation > 0.08 ? (0.1, saturation * 0.2) : null);

    // Paints a pixel over with the darkest of the opaque pixels beside it.
    public static void Cover(Image sheet, int x, int y)
        => sheet.Set(x, y, new[] { sheet.Get(x - 1, y), sheet.Get(x + 1, y), sheet.Get(x, y - 1), sheet.Get(x, y + 1) }
            .Where(pixel => pixel >> 24 != 0)
            .MinBy(pixel => ((pixel >> 16) & 0xFF) + ((pixel >> 8) & 0xFF) + (pixel & 0xFF)));

    // Takes away every group of touching pixels, corners included, that is no bigger than the given size.
    public static void Specks(Image sheet, int size)
    {
        HashSet<(int X, int Y)> seen = [];
        for (int y = 0; y < sheet.Height; y++)
        {
            for (int x = 0; x < sheet.Width; x++)
            {
                if (sheet.Alpha(x, y) == 0 || !seen.Add((x, y)))
                {
                    continue;
                }

                List<(int X, int Y)> group = [(x, y)];
                for (int next = 0; next < group.Count; next++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            (int X, int Y) at = (group[next].X + dx, group[next].Y + dy);
                            if (at.X >= 0 && at.Y >= 0 && at.X < sheet.Width && at.Y < sheet.Height && sheet.Alpha(at.X, at.Y) != 0 && seen.Add(at))
                            {
                                group.Add(at);
                            }
                        }
                    }
                }

                if (group.Count <= size)
                {
                    group.ForEach(point => sheet.Set(point.X, point.Y, 0));
                }
            }
        }
    }

    // A dark pixel standing alone on the outside of a straight dark edge. Within each frame, until there are none.
    public static void Bumps(Image sheet, int width, int height)
    {
        bool Solid(int x, int y, int left, int top) => x >= left && y >= top && x < left + width && y < top + height && sheet.Alpha(x, y) != 0;
        bool Dark(int x, int y) => ((sheet.Get(x, y) >> 16) & 0xFF) + ((sheet.Get(x, y) >> 8) & 0xFF) + (sheet.Get(x, y) & 0xFF) < 110;
        List<(int X, int Y)> found;
        do
        {
            found = [];
            for (int y = 0; y < sheet.Height; y++)
            {
                for (int x = 0; x < sheet.Width; x++)
                {
                    (int left, int top) = (x / width * width, y / height * height);
                    if (!Solid(x, y, left, top) || !Dark(x, y))
                    {
                        continue;
                    }

                    (int X, int Y)[] beside = new (int X, int Y)[] { (-1, 0), (1, 0), (0, -1), (0, 1) }.Where(way => Solid(x + way.X, y + way.Y, left, top)).ToArray();
                    if (beside.Length != 1)
                    {
                        continue;
                    }

                    // Not the bottom of a foot, which is what stands on the ground.
                    (int nx, int ny) = (x + beside[0].X, y + beside[0].Y);
                    if (y != top + height - 1 && Dark(nx, ny) && Solid(nx + beside[0].Y, ny + beside[0].X, left, top) && Solid(nx - beside[0].Y, ny - beside[0].X, left, top))
                    {
                        found.Add((x, y));
                    }
                }
            }

            found.ForEach(point => sheet.Set(point.X, point.Y, 0));
        }
        while (found.Count > 0);
    }

    private static void Recolor(Image sheet, Func<double, double, double, double, double, (double Hue, double Saturation)?> choose)
    {
        for (int y = 0; y < sheet.Height; y++)
        {
            for (int x = 0; x < sheet.Width; x++)
            {
                uint pixel = sheet.Get(x, y);
                if (pixel >> 24 == 0)
                {
                    continue;
                }

                double red = ((pixel >> 16) & 0xFF) / 255.0;
                double green = ((pixel >> 8) & 0xFF) / 255.0;
                double blue = (pixel & 0xFF) / 255.0;
                double most = Math.Max(red, Math.Max(green, blue));
                double spread = most - Math.Min(red, Math.Min(green, blue));
                if (spread <= 0)
                {
                    continue;
                }

                double hue = most == red ? (green - blue) / spread : most == green ? 2 + ((blue - red) / spread) : 4 + ((red - green) / spread);
                hue = ((hue / 6) + 1) % 1;
                if (choose(hue, spread / most, most, green, blue) is (double turned, double saturation))
                {
                    sheet.Set(x, y, (pixel & 0xFF000000) | FromHue(turned, saturation, most));
                }
            }
        }
    }

    private static uint FromHue(double hue, double saturation, double value)
    {
        uint Channel(double offset)
        {
            double at = (offset + (hue * 6)) % 6;
            return (uint)Math.Round(255 * value * (1 - (saturation * Math.Clamp(Math.Min(at, 4 - at), 0, 1))));
        }

        return (Channel(5) << 16) | (Channel(3) << 8) | Channel(1);
    }
}

/// <summary>Art that is simple enough to be drawn here, which keeps every frame of it exactly consistent.</summary>
internal static class Drawn
{
    private static readonly uint Line = 0xFF0C1F14;
    private static readonly uint Deep = 0xFF1F6B3A;
    private static readonly uint Body = 0xFF37A04A;
    private static readonly uint Light = 0xFF6FD05A;
    private static readonly uint Shine = 0xFFD8F7B0;
    private static readonly uint Eye = 0xFF10180F;
    private static readonly uint Glint = 0xFFF4FFE8;
    private static readonly uint ShellLine = 0xFF1A0C0C;
    private static readonly uint ShellDeep = 0xFF4A1C18;
    private static readonly uint ShellShade = 0xFF76301F;
    private static readonly uint ShellMid = 0xFFA84C24;
    private static readonly uint ShellLight = 0xFFDA7C30;
    private static readonly uint ShellShine = 0xFFFFD27A;
    private static readonly uint ShellBelly = 0xFFC09060;
    private static readonly uint ShellHead = 0xFF4E3440;
    private static readonly uint ShellHorn = 0xFFE8D2A4;
    private static readonly uint SpiderLine = 0xFF120A1A;
    private static readonly uint SpiderFar = 0xFF65487E;
    private static readonly uint SpiderNear = 0xFF8E6AAC;
    private static readonly uint SpiderBody = 0xFF553472;
    private static readonly uint SpiderBack = 0xFF76509A;
    private static readonly uint SpiderMark = 0xFFE0503C;
    private static readonly uint SpiderEye = 0xFFFF7058;
    private static readonly uint SpiderEyeDeep = 0xFFC02830;
    private static readonly uint SpiderFang = 0xFFE8DCC4;
    private static readonly uint SpiderSpent = 0xFF3C2852;
    private static readonly uint ShellEye = 0xFFFFE04A;
    private static readonly uint ShellLeg = 0xFF6A4250;
    private static readonly uint ShellFarLeg = 0xFF3E2834;

    // Rows are standing, hopping, attacking, and being hurt then dying, as for every enemy. Each frame is a width,
    // a height, how far forward it has moved, how far off the ground it is and what its face is doing.
    public static void Slime(string path)
    {
        (int Wide, int High, int Forward, int Lift, Face Face)[][] frames =
        [
            [(30, 24, 0, 0, Face.Open), (30, 24, 0, 0, Face.Open), (31, 23, 0, 0, Face.Open), (32, 22, 0, 0, Face.Open), (32, 22, 0, 0, Face.Open), (31, 23, 0, 0, Face.Open)],
            [(34, 19, 0, 0, Face.Open), (26, 29, 0, 4, Face.Open), (30, 24, 0, 10, Face.Open), (28, 27, 0, 6, Face.Open), (38, 17, 0, 0, Face.Open), (32, 22, 0, 0, Face.Open)],
            [(32, 22, -1, 0, Face.Open), (36, 19, -2, 0, Face.Shut), (39, 17, -3, 0, Face.Shut), (40, 22, 8, 0, Face.Bite), (35, 20, 5, 0, Face.Bite), (31, 23, 1, 0, Face.Open)],
            [(37, 18, -2, 0, Face.Shut), (27, 28, -1, 0, Face.Shut), (37, 18, 0, 0, Face.Shut), (42, 13, 0, 0, Face.Shut), (45, 8, 0, 0, Face.None), (48, 4, 0, 0, Face.None)],
        ];
        Image sheet = new(64 * 6, 48 * 4);
        for (int row = 0; row < frames.Length; row++)
        {
            for (int column = 0; column < frames[row].Length; column++)
            {
                (int wide, int high, int forward, int lift, Face face) = frames[row][column];
                sheet.Paste(Blob(wide, high, 32 + forward, 47 - lift, face), column * 64, row * 48);
            }
        }

        Png.Write(path, sheet);
    }

    // The Slime Queen, 112 by 96: a slime grown huge, with a crown that rides on her dome and what she has swallowed
    // showing through it. Rows are as for every enemy, and each frame is as for the slime.
    public static void Queen(string path)
    {
        (int Wide, int High, int Forward, int Lift, Face Face)[][] frames =
        [
            [(66, 46, 0, 0, Face.Open), (66, 46, 0, 0, Face.Open), (68, 45, 0, 0, Face.Open), (70, 44, 0, 0, Face.Open), (70, 44, 0, 0, Face.Open), (68, 45, 0, 0, Face.Open)],
            [(74, 39, 0, 0, Face.Open), (58, 56, 0, 6, Face.Open), (64, 49, 0, 16, Face.Open), (60, 53, 0, 9, Face.Open), (82, 35, 0, 0, Face.Open), (70, 43, 0, 0, Face.Open)],
            [(72, 42, -2, 0, Face.Open), (78, 38, -4, 0, Face.Shut), (84, 34, -5, 0, Face.Shut), (88, 34, 8, 0, Face.Bite), (78, 40, 5, 0, Face.Bite), (70, 44, 1, 0, Face.Open)],
            [(76, 40, -3, 0, Face.Shut), (60, 55, -2, 0, Face.Shut), (78, 38, 0, 0, Face.Shut), (88, 26, 0, 0, Face.Shut), (96, 15, 0, 0, Face.None), (104, 7, 0, 0, Face.None)],
        ];
        Image sheet = new(112 * 6, 96 * 4);
        for (int row = 0; row < frames.Length; row++)
        {
            for (int column = 0; column < frames[row].Length; column++)
            {
                (int wide, int high, int forward, int lift, Face face) = frames[row][column];
                sheet.Paste(Sovereign(wide, high, 56 + forward, 95 - lift, face), column * 112, row * 96);
            }
        }

        Png.Write(path, sheet);
    }

    // The queen's font, two frames of 32 by 32: a stone bowl under a carved crown, dry, and then brimming with gel.
    public static void Font(string path)
    {
        Image sheet = new(32 * 2, 32);
        Dictionary<char, uint> colors = new()
        {
            ['#'] = 0xFF181A24, ['d'] = 0xFF3C4254, ['s'] = 0xFF5C6478, ['l'] = 0xFF8C95AA,
            ['y'] = 0xFFD9A23C, ['Y'] = 0xFFFFDD7A, ['h'] = 0xFF232736,
            ['g'] = 0xFF1F9B82, ['G'] = 0xFF4FD0A8, ['w'] = 0xFFD0FFEA, ['e'] = 0xFF136458,
        };
        string[] dry =
        [
            "................................",
            "................................",
            "................................",
            "................................",
            "..........#....##....#..........",
            "..........##..#yy#..##..........",
            "..........#y##yYyy##y#..........",
            "..........#yYyyyyyyyy#..........",
            "..........############..........",
            "...........#lssssssd#...........",
            "...........#lsyYysdd#...........",
            "...........#lssyysdd#...........",
            "...........#lssssssd#...........",
            "...........#lssssssd#...........",
            "..############################..",
            ".#llllllllllllllllllllllllllld#.",
            ".#lshhhhhhhhhhhhhhhhhhhhhhhhsd#.",
            ".##############################.",
            "..#lssssssssssssssssssssssssd#..",
            "...#lsssssssssssssssssssssdd#...",
            ".....#lsssssssssssssssssdd#.....",
            ".......###ssssssssssdd###.......",
            "..........##############........",
            "...........#lssssssd#...........",
            "...........#lssssssd#...........",
            "...........#lssssddd#...........",
            "..........#lssssssddd#..........",
            "........################........",
            ".......#llllllllllllllld#.......",
            ".......#lssssssssssssssd#.......",
            ".......#lssssssssssssddd#.......",
            ".......##################.......",
        ];
        Stamp(sheet, 0, colors, dry);
        Stamp(sheet, 32, colors, dry);

        // Brimming, the gel heaps up over the rim and one run of it spills down the bowl.
        Stamp(
            sheet,
            32,
            colors,
            [
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "...........########.............",
                ".......####GGwwGGGG####.........",
                ".....##GGwwGGGGggggggg####......",
                "....#GGGGGGGGgggggggggggge#.....",
                "...#eGGGGggggggggggggggeeee#....",
                "...#eggggggggggggggeeeeeeee#....",
                ".......................#Ge#.....",
                ".......................#Ge#.....",
                ".......................#ge#.....",
                "........................##......",
            ]);
        Png.Write(path, sheet);
    }

    // Rows are as for every enemy, though a briar never walks. Each frame is where its head is from rest, how wide its
    // mouth gapes, how far its head swells, whether its eye is shut and how withered it is.
    public static void Briar(string path)
    {
        (int X, int Y, int Gape, int Swell, bool Shut, double Wither)[] sway = [(0, 0, 2, 0, false, 0), (0, 1, 2, 0, false, 0), (1, 1, 2, 0, false, 0), (1, 1, 1, 0, false, 0), (1, 0, 1, 0, false, 0), (0, 0, 1, 0, false, 0)];
        (int X, int Y, int Gape, int Swell, bool Shut, double Wither)[][] frames =
        [
            sway,
            sway,
            [(-2, 0, 1, 0, false, 0), (-4, -1, 0, 1, false, 0), (-5, -1, 0, 2, true, 0), (7, 3, 7, 0, false, 0), (4, 2, 5, 0, false, 0), (1, 1, 3, 0, false, 0)],
            [(-5, 1, 4, 0, true, 0), (-3, 7, 3, 0, true, 0), (3, 10, 4, 0, true, 0.25), (8, 20, 3, 0, true, 0.5), (10, 28, 2, -1, true, 0.75), (10, 30, 1, -2, true, 1)],
        ];
        Image sheet = new(48 * 6, 56 * 4);
        for (int row = 0; row < frames.Length; row++)
        {
            for (int column = 0; column < frames[row].Length; column++)
            {
                (int x, int y, int gape, int swell, bool shut, double wither) = frames[row][column];
                sheet.Paste(Plant(x, y, gape, swell, shut, wither), column * 48, row * 56);
            }
        }

        Png.Write(path, sheet);
    }

    // Rows are as for every enemy, except that being struck hard throws it on its back, where its legs flail until it
    // rights itself. Each standing frame is how far its body and head are from rest and how high its feelers are.
    public static void Shellback(string path)
    {
        (int Body, int Dip, int HeadDip, int Feeler, bool Shut)[][] upright =
        [
            [(0, 0, 0, 0, false), (0, 0, 0, 0, false), (0, 1, 0, 1, false), (0, 1, 0, 2, false), (0, 1, 0, 1, false), (0, 0, 0, 0, false)],
            [(0, 0, 0, 0, false), (0, 1, 0, 1, false), (0, 0, 0, 1, false), (0, 0, 0, 0, false), (0, 1, 0, 1, false), (0, 0, 0, 1, false)],
            [(-1, 0, 1, 1, false), (-2, 1, 3, 2, false), (-3, 1, 4, 2, true), (5, 0, -3, 0, false), (3, 0, -1, 0, false), (1, 0, 0, 0, false)],
        ];
        Image sheet = new(56 * 6, 40 * 4);
        for (int row = 0; row < upright.Length; row++)
        {
            for (int column = 0; column < 6; column++)
            {
                (int body, int dip, int headDip, int feeler, bool shut) = upright[row][column];
                sheet.Paste(Beetle(body, dip, headDip, feeler, shut, row == 1 ? column : null), column * 56, row * 40);
            }
        }

        sheet.Paste(Beetle(-3, 1, 2, 2, true, null), 0, 3 * 40);

        // Flailing in turn for two frames, then the legs draw in as it dies.
        (int Reach, int Swing, bool Shut)[] helpless = [(7, 3, false), (7, -3, false), (5, 1, true), (3, 3, true), (2, 4, true)];
        for (int column = 0; column < helpless.Length; column++)
        {
            (int reach, int swing, bool shut) = helpless[column];
            sheet.Paste(Upturned(reach, swing, shut), (column + 1) * 56, 3 * 40);
        }

        Png.Write(path, sheet);
    }

    // Rows are as for every enemy. A mimic is the treasure chest itself, whose lid lifts off its base to show a maw. The
    // first standing frame is the chest exactly and the second its giveaway; the rest are it breathing once awake. Each
    // frame is how far its lid is raised, how far forward it has moved, how far off the ground it is and its face.
    public static void Mimic(string path, string chest)
    {
        Image art = Png.Read(chest);
        Image closed = art.Crop(0, 0, 41, 44);
        Image open = art.Crop(41, 0, 41, 44);
        (int Gape, int Forward, int Lift, Face Face, bool Tongue)[][] frames =
        [
            [(0, 0, 0, Face.None, false), (1, 0, 0, Face.Shut, false), (4, 0, 0, Face.Open, false), (5, 0, 0, Face.Open, false), (5, 0, 0, Face.Open, false), (4, 0, 0, Face.Open, false)],
            [(4, 0, 0, Face.Open, false), (6, 0, 3, Face.Open, false), (8, 0, 6, Face.Open, false), (8, 0, 6, Face.Open, false), (6, 0, 3, Face.Open, false), (3, 0, 0, Face.Open, false)],
            [(4, 0, 0, Face.Open, false), (8, -3, 0, Face.Open, false), (12, -4, 0, Face.Open, false), (2, 6, 4, Face.Bite, false), (4, 3, 0, Face.Bite, false), (4, 1, 0, Face.Open, true)],
            [(6, -3, 0, Face.Shut, false), (10, 0, 0, Face.Shut, true), (12, 0, 0, Face.Open, true), (12, 0, 0, Face.Shut, true)],
        ];
        Image sheet = new(64 * 6, 56 * 4);
        for (int row = 0; row < frames.Length; row++)
        {
            for (int column = 0; column < frames[row].Length; column++)
            {
                (int gape, int forward, int lift, Face face, bool tongue) = frames[row][column];
                sheet.Paste(Chest(closed, gape, 12 + forward, 12 - lift, face, tongue), column * 64, row * 56);
            }
        }

        // Dying, it is only a chest after all: it shows what it had swallowed, which spills as coins, and lies empty.
        Image empty = open.Crop(0, 0, 41, 44);
        uint hollow = open.Get(20, 16);
        for (int y = 16; y <= 23; y++)
        {
            for (int x = 7; x <= 34; x++)
            {
                empty.Set(x, y, hollow);
            }
        }

        sheet.Paste(open, (4 * 64) + 12, (3 * 56) + 12);
        sheet.Paste(empty, (5 * 64) + 12, (3 * 56) + 12);
        Png.Write(path, sheet);
    }

    // Rows are as for every enemy, though a wisp is always aloft. Each frame is how far it bobs, how big its heart is,
    // how long its tail of flame is, which way the tip of that tail has curled and its face.
    // A cave spider, 48 by 32: standing, scuttling, rearing to strike, being hurt and curling up, then hanging head
    // down. The near legs stay low, clear of the body's markings, and the far ones arch up behind it.
    public static void Spider(string path)
    {
        Image sheet = new(48 * 6, 32 * 5);
        (int X, int Y)[] near = [(41, 30), (34, 30), (17, 30), (8, 30)];
        (int X, int Y)[] far = [(44, 28), (38, 28), (11, 28), (3, 28)];
        int[] breath = [0, 0, 0, 1, 1, 1];
        int[] stride = [3, 1, -1, -3, -1, 1];
        int[] lift = [0, 0, 0, 1, 2, 1];

        // Where each foot is when its set of legs is so far through a step: neighbours take turns.
        (int X, int Y)[] Step((int X, int Y)[] feet, int frame, int offset)
            => [.. feet.Select((foot, leg) => (foot.X + stride[(frame + offset + (leg % 2 * 3)) % 6], foot.Y - lift[(frame + offset + (leg % 2 * 3)) % 6]))];

        void Put(int column, int row, Image cell) => sheet.Paste(cell, column * 48, row * 32);

        for (int frame = 0; frame < 6; frame++)
        {
            Put(frame, 0, Crawler(0, breath[frame], near, far));
            Put(frame, 1, Crawler(0, frame % 3 == 0 ? 1 : 0, Step(near, frame, 0), Step(far, frame, 3)));
        }

        // Rearing, with the front pair raised higher each time, then slamming down and settling back.
        (int Dx, int Dy, (int X, int Y) Near, (int X, int Y) Far)[] attack =
        [
            (-1, -1, (42, 25), (44, 22)),
            (-2, -2, (43, 19), (44, 15)),
            (-2, -3, (41, 13), (42, 9)),
            (2, 1, (45, 29), (45, 27)),
            (2, 1, (44, 30), (45, 28)),
            (1, 0, (42, 30), (44, 28)),
        ];
        for (int frame = 0; frame < 6; frame++)
        {
            (int dx, int dy, (int X, int Y) first, (int X, int Y) behind) = attack[frame];
            Put(frame, 2, Crawler(dx, dy, [first, near[1], near[2], near[3]], [behind, far[1], far[2], far[3]], gape: frame is 2 or 3));
        }

        Put(0, 3, Crawler(-2, -1, [(40, 25), near[1], near[2], near[3]], [(43, 21), far[1], far[2], far[3]], shut: true));
        Put(1, 3, Crawler(0, 3, [(43, 30), (36, 30), (16, 30), (6, 30)], [(45, 28), (40, 28), (9, 28), (2, 28)], shut: true));
        Put(2, 3, Crawler(0, 6, [(44, 30), (37, 30), (15, 30), (5, 30)], [(46, 29), (40, 29), (8, 29), (1, 29)], shut: true));
        Put(3, 3, Upturned([(37, 15), (30, 13), (18, 13), (11, 16)], 0));
        Put(4, 3, Upturned([(31, 18), (27, 16), (21, 16), (17, 19)], 0));
        Put(5, 3, Upturned([(29, 21), (26, 19), (22, 19), (20, 21)], 1));

        int[] twitch = [0, 0, 1, 1, 0, 0];
        for (int frame = 0; frame < 6; frame++)
        {
            Put(frame, 4, Dangling(twitch[frame], twitch[(frame + 3) % 6]));
        }

        Png.Write(path, sheet);
    }

    private static Image Crawler(int dx, int dy, (int X, int Y)[] near, (int X, int Y)[] far, bool gape = false, bool shut = false)
    {
        Image cell = new(48, 32);

        // The far legs arch high, which is what makes it a spider and not a beetle.
        (int X, int Y)[] arches = [(39, 7), (34, 6), (13, 4), (6, 7)];
        for (int leg = 0; leg < far.Length; leg++)
        {
            (int X, int Y) hip = (leg < 2 ? 28 + dx : 22 + dx, 16 + dy);
            (int X, int Y) knee = (arches[leg].X + ((far[leg].X - arches[leg].X) / 4), Math.Min(arches[leg].Y + dy, far[leg].Y - 3));
            Thread(cell, hip, knee, SpiderFar);
            Thread(cell, (hip.X, hip.Y + 1), (knee.X, knee.Y + 1), SpiderFar);
            Thread(cell, knee, far[leg], SpiderFar);
        }

        Image body = new(48, 32);
        Oval(body, 17 + dx, 15 + dy, 8.5, 6.5, SpiderBody);
        Oval(body, 16 + dx, 13 + dy, 5.5, 3.5, SpiderBack);
        Oval(body, 28 + dx, 17 + dy, 5.5, 4.5, SpiderBody);
        Oval(body, 29 + dx, 15.5 + dy, 3.5, 2, SpiderBack);
        foreach ((int x, int y) in new[] { (14, 11), (15, 12), (16, 13), (17, 13), (18, 12), (19, 11), (14, 15), (15, 14), (18, 14), (19, 15) })
        {
            body.Set(x + dx, y + dy, SpiderMark);
        }

        Lay(cell, body, SpiderLine);
        int[] hips = [30, 28, 24, 21];
        (int X, int Y)[] elbows = [(38, 19), (33, 25), (21, 25), (7, 19)];
        for (int leg = 0; leg < near.Length; leg++)
        {
            (int X, int Y) hip = (hips[leg] + dx, 21 + Math.Min(dy, 4));
            (int X, int Y) knee = (elbows[leg].X + ((near[leg].X - elbows[leg].X) / 3), Math.Min(elbows[leg].Y + dy, near[leg].Y - 2));
            Image limb = new(48, 32);
            foreach (int across in new[] { 0, 1 })
            {
                Thread(limb, (hip.X + across, hip.Y), (knee.X + across, knee.Y), SpiderNear);
                Thread(limb, (knee.X + across, knee.Y), (near[leg].X + across, near[leg].Y), SpiderNear);
            }

            Lay(cell, limb, SpiderLine);
        }

        foreach (int x in new[] { 29, 32 })
        {
            cell.Set(x + dx, 16 + dy, shut ? SpiderLine : SpiderEye);
            cell.Set(x + dx, 17 + dy, shut ? SpiderLine : SpiderEyeDeep);
        }

        int open = gape ? 1 : 0;
        Image fangs = new(48, 32);
        for (int y = 20; y <= 21 + open; y++)
        {
            if (y + dy < 31)
            {
                fangs.Set(34 + dx - open, y + dy, SpiderFang);
                fangs.Set(36 + dx + open, y + dy, SpiderFang);
            }
        }

        Lay(cell, fangs, SpiderLine);
        return cell;
    }

    // On its back, legs in the air and drawing in.
    private static Image Upturned((int X, int Y)[] tips, int faded)
    {
        Image cell = new(48, 32);
        Image legs = new(48, 32);
        for (int leg = 0; leg < tips.Length; leg++)
        {
            (int X, int Y) hip = (19 + (leg * 4), 24);
            (int X, int Y) knee = ((hip.X + tips[leg].X) / 2 + (leg < 2 ? -3 : 3) * -1, tips[leg].Y - 3);
            foreach (int across in new[] { 0, 1 })
            {
                Thread(legs, (hip.X + across, hip.Y), (knee.X + across, knee.Y), faded > 0 ? SpiderBack : SpiderNear);
                Thread(legs, (knee.X + across, knee.Y), (tips[leg].X + across, tips[leg].Y), faded > 0 ? SpiderBack : SpiderNear);
            }
        }

        Lay(cell, legs, SpiderLine);
        Image body = new(48, 32);
        Oval(body, 18, 26, 8.5, 4.5, faded > 0 ? SpiderSpent : SpiderBody);
        Oval(body, 29, 27, 5, 3.5, faded > 0 ? SpiderSpent : SpiderBody);
        Oval(body, 18, 28, 5, 2, faded > 0 ? SpiderBody : SpiderBack);
        Lay(cell, body, SpiderLine);
        cell.Set(30, 27, SpiderEyeDeep);
        cell.Set(32, 27, SpiderEyeDeep);
        return cell;
    }

    // Head down from the end of its thread, legs gathered round it.
    private static Image Dangling(int first, int second)
    {
        Image cell = new(48, 32);
        Image legs = new(48, 32);
        ((int X, int Y) Hip, (int X, int Y) Knee, (int X, int Y) Tip)[] side =
        [
            ((4, 22), (11, 25), (8, 30)),
            ((4, 21), (13, 20), (12, 25)),
            ((4, 20), (13, 14), (14, 19)),
            ((3, 19), (10, 8), (12, 12)),
        ];
        for (int leg = 0; leg < side.Length; leg++)
        {
            int move = leg % 2 == 0 ? first : second;
            ((int X, int Y) hip, (int X, int Y) knee, (int X, int Y) tip) = side[leg];
            foreach (int turn in new[] { -1, 1 })
            {
                // Mirrored about the line between the two middle columns, where the thread comes down.
                (int X, int Y) Place((int X, int Y) point) => (turn > 0 ? 23 + point.X : 24 - point.X, point.Y);
                Thread(legs, Place(hip), Place(knee), SpiderNear);
                Thread(legs, Place(knee), Place((tip.X - move, tip.Y)), SpiderNear);
            }
        }

        Lay(cell, legs, SpiderLine);
        Image body = new(48, 32);
        Oval(body, 24, 14, 6, 8, SpiderBody);
        Oval(body, 24, 11, 4, 4, SpiderBack);
        Oval(body, 24, 25, 5, 4, SpiderBody);
        for (int y = 12; y <= 15; y++)
        {
            int half = y is 12 or 15 ? 2 : 1;
            body.Set(24 - half, y, SpiderMark);
            body.Set(23 + half, y, SpiderMark);
        }

        Lay(cell, body, SpiderLine);
        foreach (int x in new[] { 21, 26 })
        {
            cell.Set(x, 26, SpiderEye);
            cell.Set(x, 27, SpiderEyeDeep);
        }

        foreach (int x in new[] { 22, 25 })
        {
            cell.Set(x, 29, SpiderFang);
            cell.Set(x, 30, SpiderFang);
        }

        return cell;
    }

    // A filled oval, taking each pixel whose middle lies inside it.
    private static void Oval(Image layer, double x, double y, double wide, double high, uint color)
    {
        for (int row = (int)(y - high) - 1; row <= y + high + 1; row++)
        {
            for (int column = (int)(x - wide) - 1; column <= x + wide + 1; column++)
            {
                double across = (column + 0.5 - x) / wide;
                double down = (row + 0.5 - y) / high;
                if ((across * across) + (down * down) <= 1 && column >= 0 && row >= 0 && column < layer.Width && row < layer.Height)
                {
                    layer.Set(column, row, color);
                }
            }
        }
    }

    // The cairn golem, 96 by 96: boulders standing on end, which a rune holds together. Rows are as for every enemy.
    // Every stone is its own picture, carried whole from frame to frame, so that its grain never crawls; dying, they
    // let go of one another and fall into a heap.
    public static void Golem(string path)
    {
        Image sheet = new(96 * 6, 96 * 4);
        int[] breath = [0, 0, 0, 1, 1, 1];
        int[] stride = [5, 2, -1, -4, -1, 3];
        int[] lift = [0, 0, 0, 0, 3, 3];
        int[] bob = [1, 0, 0, 1, 0, 0];

        void Put(int column, int row, Image cell) => sheet.Paste(cell, column * 96, row * 96);

        Stance rest = new();
        for (int frame = 0; frame < 6; frame++)
        {
            Put(frame, 0, Cairn(rest with { Dip = breath[frame], Bright = frame is 2 or 3 or 4 }));

            // A planted foot goes back three pixels a frame, which is how far the golem comes forward in that time.
            int other = (frame + 3) % 6;
            Put(frame, 1, Cairn(rest with
            {
                Dip = bob[frame],
                NearStep = (stride[frame], lift[frame]),
                FarStep = (stride[other], lift[other]),
                NearFist = (-stride[frame] / 2, 0),
                FarFist = (-stride[other] / 2, 0),
            }));
        }

        // Both fists heaved up over its head and brought down on the ground before it.
        Stance[] blow =
        [
            rest with { Lean = -1, Dip = 1, NearFist = (8, -10), FarFist = (8, -10) },
            rest with { Lean = -3, NearFist = (6, -34), FarFist = (6, -33), Bright = true },
            rest with { Lean = -4, Dip = -1, NearFist = (-4, -46), FarFist = (-2, -45), Bright = true },
            rest with { Lean = 4, Dip = 5, NearFist = (18, 6), FarFist = (14, 6), Bright = true },
            rest with { Lean = 3, Dip = 4, NearFist = (17, 6), FarFist = (13, 6) },
            rest with { Lean = 1, Dip = 2, NearFist = (9, -2), FarFist = (8, -2) },
        ];
        for (int frame = 0; frame < 6; frame++)
        {
            Put(frame, 2, Cairn(blow[frame]));
        }

        Put(0, 3, Cairn(rest with { Lean = -4, Dip = -1, NearFist = (-4, -6), FarFist = (-3, -6), Shut = true }));
        Put(1, 3, Cairn(rest with { Lean = 3, Dip = 5, HeadDip = 3, NearFist = (3, 6), FarFist = (2, 6), Dim = true }));
        double[] fallen = [0.3, 0.62, 0.86, 1];
        for (int frame = 0; frame < 4; frame++)
        {
            Put(frame + 2, 3, Cairn(rest with { Dip = 3, HeadDip = 2, Fall = fallen[frame], Dim = true, Shut = frame > 0 }));
        }

        Png.Write(path, sheet);
    }

    private static Image Cairn(Stance pose)
    {
        uint line = 0xFF17131B;
        uint[] near = [0xFF3B3945, 0xFF565562, 0xFF73737E, 0xFF97969C, 0xFFBDBAB6];
        uint[] far = [0xFF2C2A34, 0xFF3E3D49, 0xFF53535F, 0xFF6C6C77, 0xFF86858C];
        Image cell = new(96, 96);

        // Where a stone has got to on its way from where it was to where it comes to rest.
        (int X, int Y) Settle((int X, int Y) from, (int X, int Y) to)
            => (from.X + (int)Math.Round((to.X - from.X) * pose.Fall), from.Y + (int)Math.Round((to.Y - from.Y) * pose.Fall * pose.Fall));

        void Stone((int X, int Y) at, (int X, int Y)[] shape, uint[] tones, Action<Image, int, int>? details = null)
        {
            Image layer = new(96, 96);
            Boulder(layer, [.. shape.Select(point => (point.X + at.X, point.Y + at.Y))], tones);
            details?.Invoke(layer, at.X, at.Y);
            Lay(cell, layer, line);
        }

        void Mark(Image layer, int x, int y, uint color)
        {
            if (layer.Alpha(x, y) != 0)
            {
                layer.Set(x, y, color);
            }
        }

        int lean = pose.Lean;
        int dip = pose.Dip;

        (int X, int Y)[] thigh = [(-6, -7), (4, -8), (7, 0), (5, 7), (-5, 7), (-7, 0)];
        (int X, int Y)[] foot = [(-7, -8), (3, -9), (6, -4), (11, -3), (12, 2), (-8, 2), (-9, -3)];
        (int X, int Y)[] hips = [(-13, -5), (11, -6), (14, 1), (7, 7), (-9, 7), (-14, 1)];
        (int X, int Y)[] chest = [(-18, -9), (-8, -17), (8, -17), (18, -8), (17, 5), (9, 13), (-9, 14), (-18, 6)];
        (int X, int Y)[] head = [(-8, -4), (-4, -9), (5, -9), (9, -3), (9, 4), (3, 7), (-6, 6), (-9, 1)];
        (int X, int Y)[] shoulder = [(-8, -3), (-3, -9), (5, -8), (9, -1), (6, 6), (-4, 7), (-9, 3)];
        (int X, int Y)[] upper = [(-5, -6), (4, -6), (5, 4), (1, 7), (-5, 4)];
        (int X, int Y)[] fist = [(-8, -6), (-1, -9), (7, -7), (10, 0), (8, 6), (-5, 7), (-9, 1)];

        void Leg(int hipX, (int X, int Y) step, uint[] tones, (int X, int Y) thighRest, (int X, int Y) footRest)
        {
            (int x, int lifted) = step;
            Stone(Settle((hipX + (x / 2), 79 - (lifted / 2) + Math.Max(dip - 3, 0)), thighRest), thigh, tones);
            Stone(Settle((hipX + x, 93 - lifted), footRest), foot, tones);
        }

        // Two lesser stones hang between a shoulder and its fist, wherever the fist has got to.
        void Arm((int X, int Y) top, (int X, int Y) hand, uint[] tones, (int X, int Y) elbowRest, (int X, int Y) handRest, (int X, int Y) topRest)
        {
            (int X, int Y) Between(double along)
                => (top.X + (int)Math.Round((hand.X - top.X) * along), top.Y + (int)Math.Round((hand.Y - top.Y) * along));

            Stone(Settle(Between(0.34), elbowRest), upper, tones);
            Stone(Settle(Between(0.66), (elbowRest.X + 6, elbowRest.Y + 3)), upper, tones);
            Stone(Settle(top, topRest), shoulder, tones, (layer, x, y) =>
            {
                // Moss has settled along the tops.
                foreach ((int dx, int dy) in new[] { (-4, -6), (-3, -7), (-2, -7), (-1, -8), (0, -8), (1, -8), (2, -7), (-3, -6), (0, -7), (3, -7), (-2, -5) })
                {
                    Mark(layer, x + dx, y + dy, dy < -6 ? 0xFF6E9A45 : 0xFF46702F);
                }
            });
            Stone(Settle(hand, handRest), fist, tones, (layer, x, y) =>
            {
                foreach ((int dx, int dy) in new[] { (3, -3), (4, -2), (4, -1), (4, 3), (5, 3), (-2, 3), (-2, 4) })
                {
                    Mark(layer, x + dx, y + dy, tones[0]);
                }
            });
        }

        // The far side, in its own shadow.
        (int X, int Y) farTop = (57 + lean, 53 + dip);
        Arm(farTop, (66 + lean + pose.FarFist.X, 77 + dip + pose.FarFist.Y), far, (66, 87), (75, 87), (62, 80));
        Leg(53, pose.FarStep, far, (60, 86), (66, 93));

        Stone(Settle((47 + (lean / 2), 71 + Math.Min(dip, 3)), (48, 86)), hips, near);
        Leg(39, pose.NearStep, near, (32, 87), (24, 93));

        uint glow = pose.Dim ? 0xFF2C5A56 : pose.Bright ? 0xFFB8FFEA : 0xFF5FE0C4;
        uint halo = pose.Dim ? 0xFF26403F : pose.Bright ? 0xFF48BCA6 : 0xFF2E8A7C;
        Stone(Settle((47 + lean, 55 + dip), (45, 81)), chest, near, (layer, x, y) =>
        {
            // The rune that holds it together, and the cracks it has not managed to.
            string[] rune = ["...o...", "..o#o..", ".o#.#o.", "o#.#.#o", ".o#.#o.", "..o#o..", "...o..."];
            for (int row = 0; row < rune.Length; row++)
            {
                for (int column = 0; column < rune[row].Length; column++)
                {
                    if (rune[row][column] != '.')
                    {
                        Mark(layer, x + 1 + column, y - 5 + row, rune[row][column] == '#' ? glow : halo);
                    }
                }
            }

            foreach ((int dx, int dy) in new[] { (-12, -2), (-11, -1), (-11, 0), (-10, 1), (-10, 2), (-9, 3), (-8, 3), (12, 6), (11, 7), (11, 8), (-3, 10), (-2, 9), (-1, 9), (-1, 8) })
            {
                Mark(layer, x + dx, y + dy, near[0]);
            }

            foreach ((int dx, int dy) in new[] { (-14, -9), (-13, -10), (-12, -11), (-11, -12), (-10, -13), (-9, -14), (-8, -15), (-7, -15), (-6, -16), (-5, -16), (-4, -16), (-13, -9), (-11, -11), (-9, -13), (-6, -15), (-12, -8), (-8, -13), (-5, -14) })
            {
                Mark(layer, x + dx, y + dy, (dx + dy) % 3 == 0 ? 0xFF8DBA55 : 0xFF5C8A39);
            }
        });

        uint eye = pose.Dim ? 0xFF6A4A22 : 0xFFFFD45A;
        Stone(Settle((60 + lean + (lean / 2), 40 + dip + pose.HeadDip), (74, 87)), head, near, (layer, x, y) =>
        {
            // A heavy brow over two lamps.
            for (int dx = -1; dx <= 8; dx++)
            {
                Mark(layer, x + dx, y - 2, near[0]);
            }

            foreach (int dx in new[] { 1, 2, 6, 7 })
            {
                Mark(layer, x + dx, y - 1, pose.Shut ? near[0] : eye);
                Mark(layer, x + dx, y, pose.Shut ? near[1] : dx is 1 or 6 ? eye : 0xFFE08A2C);
            }

            foreach (int dx in new[] { 0, 1, 2, 3, 4, 5, 6 })
            {
                Mark(layer, x + dx, y + 4, near[0]);
            }
        });

        (int X, int Y) nearTop = (37 + lean, 51 + dip);
        Arm(nearTop, (37 + lean + pose.NearFist.X, 77 + dip + pose.NearFist.Y), near, (20, 87), (13, 87), (30, 84));
        return cell;
    }

    // A faceted stone: lit from above and ahead, shaded beneath, with its edges picked out.
    private static void Boulder(Image layer, (int X, int Y)[] corners, uint[] tones)
    {
        int left = corners.Min(point => point.X);
        int right = corners.Max(point => point.X);
        int top = corners.Min(point => point.Y);
        int bottom = corners.Max(point => point.Y);

        bool Inside(double x, double y)
        {
            bool inside = false;
            for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
            {
                if ((corners[i].Y > y) != (corners[j].Y > y) && x < ((corners[j].X - corners[i].X) * (y - corners[i].Y) / (double)(corners[j].Y - corners[i].Y)) + corners[i].X)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        bool Filled(int x, int y) => Inside(x + 0.5, y + 0.5);
        for (int y = Math.Max(top, 0); y <= Math.Min(bottom, layer.Height - 2); y++)
        {
            for (int x = Math.Max(left, 0); x <= Math.Min(right, layer.Width - 1); x++)
            {
                if (!Filled(x, y))
                {
                    continue;
                }

                double across = (x - left + 0.5) / Math.Max(right - left, 1);
                double down = (y - top + 0.5) / Math.Max(bottom - top, 1);
                int tone = down - (across * 0.35) > 0.52 ? 1 : down - (across * 0.2) < 0.18 ? 3 : 2;
                if (!Filled(x, y - 1) || !Filled(x, y - 2))
                {
                    tone = across > 0.3 ? 4 : 3;
                }
                else if (!Filled(x, y + 1) || !Filled(x, y + 2))
                {
                    tone = 0;
                }
                else if (!Filled(x - 1, y) || !Filled(x - 2, y))
                {
                    tone = Math.Max(tone - 1, 0);
                }
                else if (!Filled(x + 1, y))
                {
                    tone = Math.Min(tone + 1, 4);
                }

                layer.Set(x, y, tones[tone]);
            }
        }
    }

    // How the golem holds itself: how far its upper body leans and sinks, where its feet and fists are from rest, how
    // far it has come apart and how its rune and eyes burn.
    private sealed record Stance
    {
        public int Lean { get; init; }

        public int Dip { get; init; }

        public int HeadDip { get; init; }

        public (int X, int Y) NearStep { get; init; }

        public (int X, int Y) FarStep { get; init; }

        public (int X, int Y) NearFist { get; init; }

        public (int X, int Y) FarFist { get; init; }

        public double Fall { get; init; }

        public bool Bright { get; init; }

        public bool Dim { get; init; }

        public bool Shut { get; init; }
    }

    // What clings to whoever is alight: six frames of one tongue of flame, 12 by 18.
    public static void Flames(string path)
    {
        Image sheet = new(12 * 6, 18);
        (int Lean, int High, int Wide)[] frames = [(0, 15, 4), (1, 16, 4), (2, 13, 5), (0, 12, 5), (-1, 14, 4), (-2, 16, 3)];
        for (int frame = 0; frame < frames.Length; frame++)
        {
            (int lean, int high, int wide) = frames[frame];
            for (int up = 0; up < high; up++)
            {
                double along = (double)up / high;
                double half = wide * (along < 0.25 ? 0.5 + (along * 2) : 1 - ((along - 0.25) / 0.75));
                int middle = 6 + (int)Math.Round(lean * along * along * 2);
                int from = middle - (int)Math.Round(half);
                int to = middle + (int)Math.Round(half) - 1;
                for (int x = from; x <= to; x++)
                {
                    double core = half <= 0 ? 1 : Math.Abs(x + 0.5 - middle) / half;
                    uint color = along < 0.45 && core < 0.45 ? 0xFFFFF2B0 : along < 0.65 && core < 0.7 ? 0xFFFFB42C : along < 0.85 ? 0xFFF26A18 : 0xFFC8361A;
                    sheet.Set((frame * 12) + x, 17 - up, color);
                }
            }
        }

        Png.Write(path, sheet);
    }

    // Ice grown about whoever is frozen: a cluster for the feet and a smaller one for the shoulders, side by side,
    // 18 by 16 each.
    public static void Ice(string path)
    {
        Image sheet = new(36, 16);
        Dictionary<char, uint> colors = new() { ['#'] = 0xFF2A4E86, ['d'] = 0xFF4E86C0, ['m'] = 0xFF86C4EA, ['l'] = 0xFFC4ECFF, ['w'] = 0xFFFFFFFF };
        Stamp(
            sheet,
            0,
            colors,
            [
                "..................",
                "........#.........",
                ".......#w#........",
                ".......#lm#.......",
                "...#...#lm#.......",
                "..#w#..#lmd#......",
                "..#lm#.#lmd#..#...",
                "..#lmd##lmd#.#w#..",
                "...#lm##lmd##lm#..",
                "...#lmd#llmd#lm#..",
                ".##.#lm#llmd#md#..",
                ".#w##lmdllmdlmd#..",
                ".#lm#lmdlmmdlmd##.",
                "#llmmlmdlmmdlmdmd#",
                "#lmmddmdmmddmddddd",
                "##################",
            ]);
        Stamp(
            sheet,
            18,
            colors,
            [
                "..................",
                "..................",
                "..................",
                "..................",
                "..................",
                ".........#........",
                "........#w#.......",
                ".....#..#lm#......",
                "....#w#.#lm#......",
                "....#lm##lmd#.....",
                ".....#lmllmd#.#...",
                ".....#lmllmd##w#..",
                "......#mllmdlm#...",
                "....##llmmmdmd#...",
                "...#llmmmddddd#...",
                "....##########....",
            ]);
        Png.Write(path, sheet);
    }

    // One unbroken stroke a pixel wide.
    private static void Thread(Image layer, (int X, int Y) from, (int X, int Y) to, uint color)
    {
        int steps = Math.Max(Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y)), 1);
        for (int step = 0; step <= steps; step++)
        {
            int x = (int)Math.Floor(from.X + ((to.X - from.X) * (double)step / steps) + 0.5);
            int y = (int)Math.Floor(from.Y + ((to.Y - from.Y) * (double)step / steps) + 0.5);
            if (x >= 0 && y >= 0 && x < layer.Width && y < layer.Height)
            {
                layer.Set(x, y, color);
            }
        }
    }

    // The web strung across a corner of rock, for a left-hand corner; mirrored for a right-hand one.
    public static void Cobweb(string path)
    {
        Image web = new(28, 28);
        uint strand = 0x90E6EAF0;
        uint faint = 0x58E6EAF0;
        (int X, int Y)[] ends = [(27, 0), (24, 11), (18, 18), (11, 24), (0, 27)];
        double[][] rings = [[0.3, 0.55, 0.82]];
        foreach (double along in rings[0])
        {
            for (int spoke = 0; spoke + 1 < ends.Length; spoke++)
            {
                (int X, int Y) from = ((int)Math.Round(ends[spoke].X * along), (int)Math.Round(ends[spoke].Y * along));
                (int X, int Y) to = ((int)Math.Round(ends[spoke + 1].X * along), (int)Math.Round(ends[spoke + 1].Y * along));

                // Each span sags back toward the corner it hangs from.
                (int X, int Y) middle = ((int)Math.Round((from.X + to.X) * 0.44), (int)Math.Round((from.Y + to.Y) * 0.44));
                Thread(web, from, middle, faint);
                Thread(web, middle, to, faint);
            }
        }

        // The outermost strands lie along the rock itself, and so show less.
        foreach ((int X, int Y) end in ends)
        {
            Thread(web, (0, 0), end, end.X == 0 || end.Y == 0 ? faint : strand);
        }

        Png.Write(path, web);
    }

    public static void Wisp(string path)
    {
        (int Bob, int Size, int Tail, int Curl, Face Face)[][] frames =
        [
            [(0, 7, 10, 0, Face.Open), (0, 7, 11, 1, Face.Open), (1, 7, 11, 1, Face.Open), (1, 7, 10, 1, Face.Open), (1, 7, 9, 0, Face.Open), (0, 7, 9, -1, Face.Open)],
            [(0, 7, 11, 0, Face.Open), (1, 7, 12, 1, Face.Open), (1, 7, 13, 2, Face.Open), (0, 7, 12, 1, Face.Open), (0, 7, 11, 0, Face.Open), (0, 7, 11, -1, Face.Open)],
            [(0, 7, 9, 0, Face.Open), (-1, 8, 11, 1, Face.Shut), (-2, 9, 12, 2, Face.Shut), (0, 8, 13, 0, Face.Bite), (0, 7, 11, -1, Face.Bite), (0, 7, 10, 0, Face.Open)],
            [(1, 6, 6, -2, Face.Shut), (2, 7, 8, 2, Face.Shut)],
        ];
        Image sheet = new(32 * 6, 40 * 4);
        for (int row = 0; row < frames.Length; row++)
        {
            for (int column = 0; column < frames[row].Length; column++)
            {
                (int bob, int size, int tail, int curl, Face face) = frames[row][column];
                int lean = row == 1 || (row == 2 && column == 3) ? -1 : 0;
                sheet.Paste(Spirit(24 + bob, size, tail, curl, lean, face), column * 32, row * 40);
            }
        }

        // Dying, it gutters: smaller each time, then only sparks drifting apart.
        sheet.Paste(Spirit(27, 5, 5, 1, 0, Face.Shut), 2 * 32, 3 * 40);
        sheet.Paste(Spirit(28, 3, 3, -1, 0, Face.None), 3 * 32, 3 * 40);
        foreach ((int column, (int X, int Y)[] sparks) in new[]
        {
            (4, new[] { (15, 26), (10, 30), (20, 29), (13, 33), (19, 22) }),
            (5, new[] { (13, 31), (6, 35), (24, 34), (16, 36) }),
        })
        {
            foreach ((int x, int y) in sparks)
            {
                Image spark = new(32, 40);
                for (int dx = 0; dx < 2; dx++)
                {
                    for (int dy = 0; dy < 2; dy++)
                    {
                        spark.Set(x + dx, y + dy, dx + dy == 0 ? 0xFFE8FFF8 : 0xFF56D8D0);
                    }
                }

                Image cell = sheet.Crop(column * 32, 3 * 40, 32, 40);
                Lay(cell, spark, 0xFF0E3A48);
                sheet.Paste(cell, column * 32, 3 * 40);
            }
        }

        Png.Write(path, sheet);
    }

    // A drop of cold flame, point upward, in three bands of light round a face.
    private static Image Spirit(int middle, int size, int tail, int curl, int lean, Face face)
    {
        Image cell = new(32, 40);
        Image Drop(int radius, int length, int low, uint color, double bend)
        {
            // A row at a time, so that however the tip curls its edge has no nicks in it.
            Image layer = new(32, 40);
            (int From, int To)? under = null;
            for (int y = 39; y >= 0; y--)
            {
                double above = middle + low - (y + 0.5);
                double round = Math.Sqrt(Math.Max((radius * radius) - (above * above), 0));
                double along = above > 0 && length > 0 ? above / length : 0;
                if (along >= 1 || (above <= 0 && round == 0))
                {
                    continue;
                }

                // The tail narrows from the heart to its tip, which curls to one side and trails when it moves.
                double half = above > 0 ? Math.Max(radius * (1 - along), round) : round;
                double centre = 16 + (bend * (curl + (lean * 5)) * along);
                int from = (int)Math.Floor(centre - half + 0.5);
                int to = Math.Max((int)Math.Floor(centre + half + 0.5), from + 1);

                // Joined to the row below by a side, never only by a corner.
                if (under is (int left, int right))
                {
                    from = Math.Min(from, right - 1);
                    to = Math.Max(to, left + 1);
                }

                under = (from, to);
                for (int x = from; x < to; x++)
                {
                    layer.Set(x, y, color);
                }
            }

            return layer;
        }

        Lay(cell, Drop(size, size + tail, 0, 0xFF2496AE, 1), 0xFF0E3A48);
        // Only the outer layers bend: a heart this small would grow notches.
        foreach (Image layer in new[] { Drop(size - 2, size + (tail / 2), 1, 0xFF56D8D0, 0.5), Drop(Math.Max(size - 4, 1), tail / 3, 1, 0xFFC8FFF0, 0) })
        {
            for (int y = 0; y < 40; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    if (layer.Alpha(x, y) != 0 && cell.Alpha(x, y) != 0)
                    {
                        cell.Set(x, y, layer.Get(x, y));
                    }
                }
            }
        }

        uint hole = 0xFF0E2A38;
        if (face != Face.None)
        {
            foreach (int x in new[] { 15, 19 })
            {
                cell.Set(x, middle, hole);
                cell.Set(x - 1, middle, hole);
                if (face != Face.Shut)
                {
                    cell.Set(x, middle - 1, hole);
                    cell.Set(x - 1, middle - 1, hole);
                }
            }
        }

        if (face == Face.Bite)
        {
            for (int x = 15; x <= 18; x++)
            {
                cell.Set(x, middle + 3, hole);
                cell.Set(x, middle + 4, x is 15 or 18 ? 0xFFC8FFF0 : hole);
            }
        }

        return cell;
    }

    // The night sky: stars of a few sizes scattered the same way every time, and a moon.
    public static void Clouds(string path, string skyPath)
    {
        // The clouds alone, to be laid back over the sky in front of what shines behind them. The sky is a gradient
        // dithered row by row, so a cloud is whatever is lighter than its row's color by more than the dither is.
        Image sky = Png.Read(skyPath);
        Image clouds = new(sky.Width, sky.Height);
        HashSet<(int X, int Y)> open = [];
        Queue<(int X, int Y)> next = new();
        void Reach(int x, int y)
        {
            if (x >= 0 && y >= 0 && x < sky.Width && y < sky.Height && clouds.Alpha(x, y) == 0 && open.Add((x, y)))
            {
                next.Enqueue((x, y));
            }
        }

        int Light(uint pixel) => (int)((pixel & 255) + ((pixel >> 8) & 255) + ((pixel >> 16) & 255));
        for (int y = 0; y < sky.Height; y++)
        {
            uint clear = Enumerable.Range(0, sky.Width).GroupBy(x => sky.Get(x, y)).MaxBy(shade => shade.Count())!.Key;
            for (int x = 0; x < sky.Width; x++)
            {
                if (Light(sky.Get(x, y)) - Light(clear) > 15)
                {
                    clouds.Set(x, y, sky.Get(x, y));
                }
            }
        }

        // A gap shut inside a cloud is part of it, so that nothing shines through the middle of one.
        for (int x = 0; x < sky.Width; x++)
        {
            Reach(x, 0);
            Reach(x, sky.Height - 1);
        }

        while (next.TryDequeue(out (int X, int Y) at))
        {
            Reach(at.X - 1, at.Y);
            Reach(at.X + 1, at.Y);
            Reach(at.X, at.Y - 1);
            Reach(at.X, at.Y + 1);
        }

        for (int y = 0; y < sky.Height; y++)
        {
            for (int x = 0; x < sky.Width; x++)
            {
                if (clouds.Alpha(x, y) == 0 && !open.Contains((x, y)))
                {
                    clouds.Set(x, y, sky.Get(x, y));
                }
            }
        }

        Png.Write(path, clouds);
    }

    public static void Stars(string path)
    {
        Image sky = new(640, 360);
        uint bright = 0xFFFFFFFF;
        uint dim = 0xFFB8C4E8;
        uint seed = 2463534242;
        int Next(int below)
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return (int)(seed % (uint)below);
        }

        // One star to each patch, so that none run together.
        for (int row = 0; row < 8; row++)
        {
            for (int column = 0; column < 20; column++)
            {
                int x = (column * 32) + 4 + Next(24);
                int y = (row * 24) + 4 + Next(16);
                int kind = Next(10);
                if (kind >= 6 || (Math.Abs(x - 330) < 30 && Math.Abs(y - 22) < 30))
                {
                    continue;
                }

                sky.Set(x, y, kind < 4 ? dim : bright);
                if (kind == 5)
                {
                    sky.Set(x - 1, y, dim);
                    sky.Set(x + 1, y, dim);
                    sky.Set(x, y - 1, dim);
                    sky.Set(x, y + 1, dim);
                }
            }
        }

        // The moon rides above the highest cloud, in the clear middle of the display, so that no drifting cloud cuts it
        // to scraps.
        for (int y = -14; y <= 14; y++)
        {
            for (int x = -14; x <= 14; x++)
            {
                if ((x * x) + (y * y) > 182)
                {
                    continue;
                }

                // Lit from the upper right, with a few seas.
                bool shade = ((x + 3) * (x + 3)) + ((y - 3) * (y - 3)) > 196;
                bool sea = ((x + 4) * (x + 4)) + ((y + 3) * (y + 3)) <= 12 || ((x - 5) * (x - 5)) + ((y - 4) * (y - 4)) <= 7 || ((x - 2) * (x - 2)) + ((y + 7) * (y + 7)) <= 3;
                sky.Set(330 + x, 22 + y, sea ? 0xFFC8CCE0 : shade ? dim : bright);
            }
        }

        Png.Write(path, sky);
    }

    private static Image Chest(Image closed, int gape, int left, int top, Face face, bool tongue)
    {
        Image cell = new(64, 56);
        cell.Paste(closed.Crop(0, 24, 41, 20), left, top + 24);
        cell.Paste(closed.Crop(0, 14, 41, 10), left, top + 14 - gape);
        if (gape == 0)
        {
            return cell;
        }

        uint line = 0xFF0C0608;
        uint hollow = 0xFF1E0C10;
        uint wall = 0xFF5C3018;
        uint tooth = 0xFFF4EAD0;
        uint toothShade = 0xFFC0A880;
        uint eye = 0xFFFFD83A;
        uint pupil = 0xFFB01818;
        int roof = top + 24 - gape;
        int floor = top + 23;
        void Dot(int x, int y, uint color) => cell.Set(left + x, y, color);
        for (int y = roof; y <= floor; y++)
        {
            for (int x = 2; x <= 38; x++)
            {
                Dot(x, y, x is 2 or 38 ? line : x is <= 4 or >= 36 ? wall : hollow);
            }
        }

        if (gape == 1)
        {
            // Only a crack, with something looking out of it.
            Dot(12, roof, eye);
            Dot(28, roof, eye);
            return cell;
        }

        // Teeth hang from the lid and stand up from the base, between where the eyes look out.
        int length = Math.Min(gape / 2, 3);
        foreach ((int[] at, int from, int step) in new[] { (new[] { 7, 18, 23, 33 }, roof, 1), (new[] { 9, 15, 21, 27, 32 }, floor, -1) })
        {
            foreach (int x in at)
            {
                for (int depth = 0; depth < length; depth++)
                {
                    int half = depth == 0 ? 1 : 0;
                    for (int dx = -half; dx <= half; dx++)
                    {
                        Dot(x + dx, from + (depth * step), dx > 0 || (step < 0 && depth == 0) ? toothShade : tooth);
                    }
                }
            }
        }

        if (gape >= 4)
        {
            foreach (int x in new[] { 11, 27 })
            {
                for (int dx = 0; dx < 3; dx++)
                {
                    Dot(x + dx, roof + 2, eye);
                    if (face != Face.Shut)
                    {
                        Dot(x + dx, roof + 1, eye);
                    }
                }

                if (face != Face.Shut)
                {
                    Dot(x + (face == Face.Bite ? 1 : 2), roof + 2, pupil);
                    Dot(x + (face == Face.Bite ? 1 : 2), roof + 1, pupil);
                }
            }
        }

        if (tongue)
        {
            // It lolls over the front of the base, to one side of the lock.
            Dictionary<char, uint> colors = new() { ['k'] = line, ['f'] = 0xFFB8323C, ['w'] = 0xFFE8707A, ['d'] = 0xFF8A1C28 };
            string[] shape = [".ffffff.", "kwffdffk", "kwffdffk", ".kwfdffk", ".kwfdfk.", "..kwffk.", "...kkk.."];
            for (int y = 0; y < shape.Length; y++)
            {
                for (int x = 0; x < shape[y].Length; x++)
                {
                    if (shape[y][x] != '.')
                    {
                        // A mouth only part open has its eyes just above the base, which the tongue must not cover.
                        Dot(22 + x, floor - (gape > 4 ? 1 : 0) + y, colors[shape[y][x]]);
                    }
                }
            }
        }

        return cell;
    }

    private static Image Beetle(int body, int dip, int headDip, int feeler, bool shut, int? step)
    {
        Image cell = new(56, 40);
        void Layer(Action<Image> draw)
        {
            Image layer = new(56, 40);
            draw(layer);
            Lay(cell, layer, ShellLine);
        }

        // Two tripods: a foot on the ground slides back for four frames, then is carried forward for two.
        (int X, int Lift) Foot(int phase)
        {
            if (step is not int at)
            {
                return (0, 0);
            }

            int turn = (at + phase) % 6;
            return turn < 4 ? (3 - (turn * 2), 0) : (turn == 4 ? -1 : 1, 2);
        }

        void Leg(Image on, int hip, int lean, int phase, uint color)
        {
            (int x, int lift) = Foot(phase);
            (int hipX, int hipY) = (hip + body, 30 + dip);
            (int kneeX, int kneeY) = (hip + (lean * 3) + ((body + x) / 2), 33 - lift);
            (int footX, int footY) = (hip + (lean * 5) + x, 38 - lift);
            Stroke(on, hipX, hipY, kneeX, kneeY, color);
            Stroke(on, hipX + 1, hipY, kneeX + 1, kneeY, color);
            Stroke(on, kneeX, kneeY, footX, footY, color);
            Stroke(on, footX, footY, footX + 1, footY, color);
        }

        // Each far leg is on the other tripod from the near leg in front of it.
        Layer(on =>
        {
            Leg(on, 18, -1, 3, ShellFarLeg);
            Leg(on, 27, 0, 0, ShellFarLeg);
            Leg(on, 36, 1, 3, ShellFarLeg);
        });
        Layer(on =>
        {
            for (int y = 29; y <= 32; y++)
            {
                for (int x = y == 32 ? 15 : 13; x <= (y == 32 ? 36 : 39); x++)
                {
                    on.Set(x + body, y + dip, x % 5 == 0 ? ShellFarLeg : ShellBelly);
                }
            }
        });
        Layer(on => BeetleHead(on, 41 + body, 22 + dip + headDip, shut));
        Layer(on =>
        {
            for (int y = 14; y <= 30; y++)
            {
                for (int x = 9; x <= 41; x++)
                {
                    double across = (x - 25) / 15.4;
                    double up = (30 - y) / 15.4;
                    double out2 = (across * across) + (up * up);
                    if (out2 > 1)
                    {
                        continue;
                    }

                    // Lit from above and ahead, with a ridge along the shell and a darker rim below.
                    double lit = (across * 0.35) + up;
                    uint color = y >= 28 ? ShellDeep : lit > 0.78 ? ShellLight : lit > 0.32 ? ShellMid : ShellShade;
                    if (y == 27)
                    {
                        color = ShellLight;
                    }
                    else if (y < 27 && Math.Abs(Math.Sqrt((across * across) + (up * up * 1.9)) - 0.72) < 0.045 && up > 0.2)
                    {
                        color = ShellDeep;
                    }

                    on.Set(x + body, y + dip, color);
                }
            }

            foreach ((int x, int y) in new[] { (27, 17), (28, 17), (29, 17), (30, 18), (18, 21) })
            {
                on.Set(x + body, y + dip, ShellShine);
            }
        });
        Layer(on =>
        {
            Leg(on, 15, -1, 0, ShellLeg);
            Leg(on, 24, 0, 3, ShellLeg);
            Leg(on, 34, 1, 0, ShellLeg);
        });

        // Feelers are single pixels without a line round them, which would make clubs of them.
        Stroke(cell, 43 + body, 23 + dip + headDip, 47 + body, 17 + dip + headDip - feeler, ShellBelly);
        Stroke(cell, 47 + body, 17 + dip + headDip - feeler, 50 + body, 16 + dip + headDip - feeler, ShellBelly);
        return cell;
    }

    // The head, with its eye and a horn that sweeps up.
    private static void BeetleHead(Image on, int left, int top, bool shut)
    {
        string[] rows =
        [
            "......hh",
            ".....hh.",
            "ddddhh..",
            "ddddhd..",
            "dddeed..",
            "dddeed..",
            "dddddddd",
            "ddddddd.",
            "dddd.hh.",
        ];
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                uint? color = rows[y][x] switch
                {
                    'd' => ShellHead,
                    'h' => ShellHorn,
                    'e' => !shut ? ShellEye : y == 5 ? ShellHorn : ShellHead,
                    _ => null,
                };
                if (color is uint painted)
                {
                    on.Set(left + x, top + y, painted);
                }
            }
        }
    }

    // On its back: the shell underneath, the belly uppermost and six legs in the air.
    private static Image Upturned(int reach, int swing, bool shut)
    {
        Image cell = new(56, 40);
        void Layer(Action<Image> draw)
        {
            Image layer = new(56, 40);
            draw(layer);
            Lay(cell, layer, ShellLine);
        }

        void Leg(Image on, int hip, int lean, int way, uint color)
        {
            (int kneeX, int kneeY) = (hip + (lean * 3), 26 - (reach / 2) - 1);
            (int footX, int footY) = (hip + (lean * 2) + (way * swing), 25 - reach - Math.Abs(lean));
            Stroke(on, hip, 27, kneeX, kneeY, color);
            Stroke(on, hip + 1, 27, kneeX + 1, kneeY, color);
            Stroke(on, kneeX, kneeY, footX, footY, color);
        }

        Layer(on =>
        {
            Leg(on, 18, -1, -1, ShellFarLeg);
            Leg(on, 27, 0, 1, ShellFarLeg);
            Leg(on, 36, 1, -1, ShellFarLeg);
        });
        Layer(on => BeetleHead(on, 37, 29, shut));
        Layer(on =>
        {
            for (int y = 29; y <= 38; y++)
            {
                for (int x = 9; x <= 41; x++)
                {
                    double across = (x - 25) / 15.4;
                    double down = (y - 29) / 9.6;
                    if ((across * across) + (down * down) > 1)
                    {
                        continue;
                    }

                    on.Set(x, y, y <= 30 ? ShellLight : down < 0.55 ? ShellMid : ShellShade);
                }
            }
        });
        Layer(on =>
        {
            for (int y = 26; y <= 29; y++)
            {
                for (int x = y == 26 ? 15 : 12; x <= (y == 26 ? 36 : 39); x++)
                {
                    on.Set(x, y, x % 5 == 0 ? ShellHead : ShellBelly);
                }
            }
        });
        Layer(on =>
        {
            Leg(on, 15, -1, 1, ShellLeg);
            Leg(on, 24, 0, -1, ShellLeg);
            Leg(on, 33, 1, 1, ShellLeg);
        });
        return cell;
    }

    // A line of whole pixels from one to another.
    private static void Stroke(Image on, int fromX, int fromY, int toX, int toY, uint color)
    {
        int steps = Math.Max(Math.Max(Math.Abs(toX - fromX), Math.Abs(toY - fromY)), 1);
        for (int step = 0; step <= steps; step++)
        {
            on.Set(fromX + (int)Math.Round((toX - fromX) * step / (double)steps), fromY + (int)Math.Round((toY - fromY) * step / (double)steps), color);
        }
    }

    // A bed of soil behind a plank edge, bare, sown, sprouting, and then young and ripe for each crop. A ripe crop is the
    // same art as the one that grows wild.
    public static void Garden(string path, params string[] herbs)
    {
        uint soil = 0xFF5A3A26;
        uint soilLight = 0xFF7A5234;
        uint soilDark = 0xFF3C2418;
        uint wood = 0xFF8A5A32;
        uint woodLight = 0xFFB27E48;
        uint woodDark = 0xFF5E3A20;
        uint line = 0xFF160D08;
        Dictionary<char, uint> colors = new()
        {
            ['k'] = 0xFFE8D6A8, ['l'] = 0xFF86C04A, ['g'] = 0xFF4E8A30, ['r'] = 0xFFC8202E, ['R'] = 0xFFF0505A, ['b'] = 0xFF2848D0,
            ['B'] = 0xFF50A0FF, ['c'] = 0xFF14A8A0, ['C'] = 0xFF9CF8E8, ['s'] = 0xFF5CD8C8,
        };
        string[] sown = [".k....k...", "kkk..kkk.."];
        string[] sprout = ["l...l", "ll.ll", ".lgl.", "..g..", "..g.."];
        string[][] young =
        [
            ["...r...", "..rRr..", ".r.g.r.", "rRrgrRr", ".rrgrr.", "...g...", ".r.g.r.", "rRrgrRr", ".rrgrr.", "...g..."],
            ["...b...", "..bBb..", "..bBb..", "...g...", ".l.g...", "llg..l.", ".llg.ll", "...gll.", "...g...", "...g..."],
            [".......", ".......", "..ccc..", ".cCcCc.", "ccccccc", "..sss..", "...s...", "...s...", "...s...", "..sss.."],
        ];
        Image sheet = new(32 * (3 + (young.Length * 2)), 44);
        for (int frame = 0; frame * 32 < sheet.Width; frame++)
        {
            Image cell = new(32, 44);
            void Layer(Action<Image> draw)
            {
                Image layer = new(32, 44);
                draw(layer);
                Lay(cell, layer, line);
            }

            Layer(on =>
            {
                for (int y = 35; y <= 38; y++)
                {
                    for (int x = y == 35 ? 6 : 3; x <= (y == 35 ? 25 : 28); x++)
                    {
                        on.Set(x, y, ((x * 7) + (y * 3)) % 11 == 0 ? soilLight : y >= 37 ? soilDark : soil);
                    }
                }
            });

            // Plants are put down at their middles, with their feet in the soil.
            void Plant(string[] art, int middle)
                => Layer(on =>
                {
                    for (int y = 0; y < art.Length; y++)
                    {
                        for (int x = 0; x < art[y].Length; x++)
                        {
                            if (art[y][x] != '.')
                            {
                                on.Set(middle - (art[y].Length / 2) + x, 38 - art.Length + y, colors[art[y][x]]);
                            }
                        }
                    }
                });

            if (frame == 1)
            {
                Plant(sown, 11);
                Plant(sown, 22);
            }
            else if (frame == 2)
            {
                Plant(sprout, 8);
                Plant(sprout, 16);
                Plant(sprout, 24);
            }
            else if (frame >= 3 && (frame - 3) % 2 == 0)
            {
                Plant(young[(frame - 3) / 2], 10);
                Plant(young[(frame - 3) / 2], 22);
            }
            else if (frame >= 4)
            {
                Image herb = Png.Read(herbs[(frame - 4) / 2]);
                for (int y = 0; y < herb.Height; y++)
                {
                    for (int x = 0; x < herb.Width; x++)
                    {
                        if (herb.Alpha(x, y) != 0)
                        {
                            cell.Set(((32 - herb.Width) / 2) + x, 39 - herb.Height + y, herb.Get(x, y));
                        }
                    }
                }
            }

            Layer(on =>
            {
                for (int x = 2; x <= 29; x++)
                {
                    on.Set(x, 39, woodLight);
                    on.Set(x, 40, wood);
                    on.Set(x, 41, x % 13 == 0 ? woodDark : wood);
                    on.Set(x, 42, woodDark);
                }

                foreach (int post in new[] { 2, 28 })
                {
                    for (int y = 37; y <= 42; y++)
                    {
                        on.Set(post, y, woodLight);
                        on.Set(post + 1, y, woodDark);
                    }
                }
            });
            sheet.Paste(cell, frame * 32, 0);
        }

        Png.Write(path, sheet);
    }

    // A notice board under a little roof, with three bills pinned to it.
    public static void Board(string path)
    {
        uint wood = 0xFF7A4A2A;
        uint dark = 0xFF54301C;
        uint light = 0xFFA0673A;
        uint paper = 0xFFE8D6A8;
        uint shade = 0xFFC4AC7A;
        uint ink = 0xFF6A5538;
        uint seal = 0xFFB02E26;
        Image board = new(48, 50);
        void Layer(Action<Image> draw)
        {
            Image layer = new(48, 50);
            draw(layer);
            Lay(board, layer, 0xFF1C1009);
        }

        void Fill(Image on, int left, int top, int wide, int high, uint color)
        {
            for (int y = top; y < top + high; y++)
            {
                for (int x = left; x < left + wide; x++)
                {
                    on.Set(x, y, color);
                }
            }
        }

        Layer(on =>
        {
            Fill(on, 7, 12, 4, 38, wood);
            Fill(on, 37, 12, 4, 38, wood);
            Fill(on, 7, 12, 1, 38, light);
            Fill(on, 37, 12, 1, 38, light);
        });
        Layer(on =>
        {
            Fill(on, 4, 14, 40, 22, wood);
            Fill(on, 4, 14, 40, 1, light);
            Fill(on, 4, 21, 40, 1, dark);
            Fill(on, 4, 28, 40, 1, dark);
            Fill(on, 4, 35, 40, 1, dark);
        });
        Layer(on =>
        {
            for (int row = 0; row < 8; row++)
            {
                Fill(on, 16 - (row * 2), 4 + row, 16 + (row * 4), 1, row % 3 == 2 ? dark : row < 2 ? light : wood);
            }
        });
        foreach ((int left, int top, int wide, int high) in new[] { (8, 17, 10, 13), (21, 16, 10, 11), (33, 18, 8, 14) })
        {
            Layer(on =>
            {
                Fill(on, left, top, wide, high, paper);
                Fill(on, left, top + high - 2, wide, 2, shade);
                for (int line = top + 4; line < top + high - 2; line += 2)
                {
                    Fill(on, left + 2, line, wide - 4 - (line % 3), 1, ink);
                }

                Fill(on, left + (wide / 2) - 1, top + 1, 2, 2, seal);
            });
        }

        Png.Write(path, board);
    }

    // Puts a layer on a picture with a one pixel line round it, so that what is in front stands off what is behind.
    private static void Lay(Image target, Image layer, uint line)
    {
        for (int y = 0; y < target.Height; y++)
        {
            for (int x = 0; x < target.Width; x++)
            {
                if (layer.Alpha(x, y) != 0)
                {
                    target.Set(x, y, layer.Get(x, y));
                }
                else if (layer.Alpha(x - 1, y) != 0 || layer.Alpha(x + 1, y) != 0 || layer.Alpha(x, y - 1) != 0 || layer.Alpha(x, y + 1) != 0)
                {
                    target.Set(x, y, line);
                }
            }
        }
    }

    private static Image Plant(int headX, int headY, int gape, int swell, bool shut, double wither)
    {
        uint Wilt(uint color)
        {
            uint Mix(int shift, int dead) => (uint)Math.Round((((color >> shift) & 0xFF) * (1 - (wither * 0.75))) + (dead * wither * 0.75)) << shift;
            return 0xFF000000 | Mix(16, 0x6E) | Mix(8, 0x58) | Mix(0, 0x3A);
        }

        uint leafDeep = Wilt(0xFF4C8426);
        uint leaf = Wilt(0xFF7DB838);
        uint leafLight = Wilt(0xFFC4E866);
        uint petalDeep = Wilt(0xFF6E1F45);
        uint petal = Wilt(0xFFAD2F58);
        uint petalLight = Wilt(0xFFD9577A);
        uint spot = Wilt(0xFFF2C4B0);
        uint maw = 0xFF2A0A18;
        uint tooth = Wilt(0xFFFFF4D8);
        uint line = 0xFF10180F;
        Image cell = new(48, 56);
        void Layer(Action<Image> draw)
        {
            Image layer = new(48, 56);
            draw(layer);
            Lay(cell, layer, line);
        }

        // A leaf from its root to its tip, widest a third of the way out, lit along its upper side.
        void Leaf(Image on, double fromX, double fromY, double toX, double toY, double wide)
        {
            for (int step = 0; step <= 40; step++)
            {
                double along = step / 40.0;
                double x = fromX + ((toX - fromX) * along);
                double y = fromY + ((toY - fromY) * along);
                int half = (int)Math.Round(wide * Math.Sin(Math.PI * Math.Pow(along, 0.75)));
                for (int off = -half; off <= half; off++)
                {
                    int at = (int)Math.Round(y) + off;
                    if (at <= 54)
                    {
                        on.Set((int)Math.Round(x), at, off < -half / 2 ? leafLight : off > half / 2 ? leafDeep : leaf);
                    }
                }
            }
        }

        double droop = wither * 8;
        (int middle, int center) = (25 + headX, Math.Min(22 + headY, 48));
        Layer(on =>
        {
            Leaf(on, 22, 52, 5, 40 + droop, 3);
            Leaf(on, 27, 52, 42, 42 + droop, 3);
        });

        // Yellow-green, so that it stands out from pines at dusk. The stalk bows back from the root and comes forward into the head.
        Layer(on =>
        {
            for (int step = 0; step <= 60; step++)
            {
                double along = step / 60.0;
                double rest = 1 - along;
                double x = (rest * rest * 23) + (2 * rest * along * (15 + (headX / 3.0))) + (along * along * (middle - 5));
                double y = (rest * rest * 52) + (2 * rest * along * (34 + (headY / 2.0))) + (along * along * (center + 3));
                for (int dy = -3; dy <= 3; dy++)
                {
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        if ((dx * dx) + (dy * dy) <= 8 && y + dy <= 54)
                        {
                            on.Set((int)Math.Round(x) + dx, (int)Math.Round(y) + dy, dx < -1 ? leafDeep : dx > 1 ? leafLight : leaf);
                        }
                    }
                }
            }
        });
        Layer(on =>
        {
            Leaf(on, 23, 54, 8, 52, 3);
            Leaf(on, 25, 54, 40, 53, 2);
        });

        // A ruff of leaves behind the head.
        Layer(on =>
        {
            Leaf(on, middle - 4, center, middle - 15 - swell, Math.Min(center - 9, 52), 3);
            Leaf(on, middle - 5, center + 2, middle - 17 - swell, Math.Min(center + 3, 52), 2);
            Leaf(on, middle - 3, center + 4, middle - 11, Math.Min(center + 12, 52), 2);
        });

        double wide = 11 + swell;
        double high = 10 + swell - (wither >= 1 ? 2 : 0);
        Layer(on =>
        {
            for (int y = -14; y <= 14; y++)
            {
                for (int x = -15; x <= 15; x++)
                {
                    double across = x / wide;
                    double up = y / high;
                    if ((across * across) + (up * up) > 1 || center + y > 54)
                    {
                        continue;
                    }

                    // The mouth opens as a wedge from the middle of the head forwards.
                    double opening = gape * (x + 1) / wide;
                    int off = y - 2;
                    if (x >= -1 && Math.Abs(off) <= opening)
                    {
                        bool fang = x % 3 == 1 && Math.Abs(off) >= opening - 2 && opening >= 2.5;
                        on.Set(middle + x, center + y, fang ? tooth : maw);
                    }
                    else
                    {
                        double light = (across * 0.35) - up;
                        on.Set(middle + x, center + y, light > 0.55 ? petalLight : light < -0.35 ? petalDeep : petal);
                    }
                }
            }

            void Dot(int x, int y, uint color)
            {
                if (on.Alpha(middle + x, center + y) != 0)
                {
                    on.Set(middle + x, center + y, color);
                }
            }

            foreach ((int x, int y) in new[] { (-6, -4), (-5, -4), (-6, -3), (-1, -8), (0, -8), (-7, 3) })
            {
                Dot(x, y, spot);
            }

            if (shut)
            {
                Dot(2, -4, line);
                Dot(3, -4, line);
                Dot(4, -4, line);
            }
            else
            {
                uint iris = 0xFFFFD84A;
                Dot(2, -5, iris);
                Dot(3, -5, line);
                Dot(4, -5, iris);
                Dot(2, -4, iris);
                Dot(3, -4, line);
                Dot(4, -4, iris);
                Dot(3, -6, iris);
            }
        });
        return cell;
    }

    // A victor's wreath, open at the top and tied at the foot.
    private static void Laurel(Image sheet, int left)
        => Stamp(
            sheet,
            left,
            new() { ['#'] = Line, ['g'] = 0xFF4F7A2C, ['l'] = 0xFF84B040, ['s'] = 0xFFBFDA6A, ['y'] = 0xFFE9BE4A, ['o'] = 0xFF9A7222 },
            [
                "..................",
                "....##......##....",
                "...#sl#....#ls#...",
                "...#lg#....#gl#...",
                "..##g##....##g##..",
                ".#sl#g#....#g#ls#.",
                ".#lgg#......#ggl#.",
                "..###g#....#g###..",
                ".#sl#g#....#g#ls#.",
                ".#lgg#......#ggl#.",
                "..###g#....#g###..",
                "...#sl##..##ls#...",
                "...#lggg##gggl#...",
                "....###gyyg###....",
                "......#yooy#......",
                ".....#yo##oy#.....",
                ".....##....##.....",
                "..................",
            ]);

    // Slime gel, the antidote, the five charms and what comes out of the water go after the icons already there.
    public static void Icons(string path)
    {
        Image old = Png.Read(path);
        Image sheet = new(52 * 18, 18);
        sheet.Paste(old.Crop(0, 0, 16 * 18, 18), 0, 0);
        Charms(sheet, 18 * 18);
        Catches(sheet, 23 * 18);
        Hides(sheet, 32 * 18);
        Night(sheet, 34 * 18);
        Webs(sheet, 36 * 18);
        Relic(sheet, 38 * 18);
        Jelly(sheet, 39 * 18);
        Oils(sheet, 40 * 18);
        Heartstone(sheet, 42 * 18);
        Winter(sheet, 45 * 18);
        Laurel(sheet, 51 * 18);
        Dictionary<char, uint> colors = new() { ['#'] = Line, ['d'] = Deep, ['g'] = Body, ['l'] = Light, ['s'] = Shine, ['c'] = 0xFF8A5A2E, ['k'] = 0xFFB9D6DE, ['t'] = 0xFF2FC1B0, ['u'] = 0xFF15796F, ['w'] = 0xFFF4FFFF };
        Stamp(
            sheet,
            16 * 18,
            colors,
            [
                "..................",
                "..................",
                "........##........",
                ".......#ll#.......",
                "......#lssg#......",
                "......#lsgg#......",
                ".....#llgggg#.....",
                "....#lsgggggg#....",
                "...#lsggggggdg#...",
                "...#lgggggggdd#...",
                "...#gggggggddd#...",
                "...#ggggggdddd#...",
                "....#ggddddddd#...",
                "..##.#ddddddd##...",
                ".#lg#.#######.....",
                ".#gd#.............",
                "..##..............",
                "..................",
            ]);
        Stamp(
            sheet,
            17 * 18,
            colors,
            [
                "..................",
                "......######......",
                "......#cccc#......",
                "......######......",
                ".......#kk#.......",
                ".......#kk#.......",
                "......#kkkk#......",
                ".....#kk..kk#.....",
                "....#kwtttttk#....",
                "....#wttwwtttk#...",
                "....#wtwwwwttu#...",
                "....#ttwwwwtuu#...",
                "....#tttwwttuu#...",
                "....#ttttttuuu#...",
                ".....#uuuuuuu#....",
                "......#######.....",
                "..................",
                "..................",
            ]);
        // Ember jelly is slime gel that never cooled.
        for (int y = 0; y < 18; y++)
        {
            for (int x = 0; x < 18; x++)
            {
                sheet.Set((44 * 18) + x, y, Heated(sheet.Get((16 * 18) + x, y)));
            }
        }

        Png.Write(path, sheet);
    }

    // The dog walking, and under that the dog standing and wagging: its first frame with the tip of the tail swung.
    public static void Hound(string path, string dog)
    {
        Image walking = Png.Read(dog);
        Image sheet = new(walking.Width, walking.Height * 2);
        sheet.Paste(walking, 0, 0);
        int[] swing = [0, 1, 1, 0, -1, -1];
        for (int frame = 0; frame < swing.Length; frame++)
        {
            Image cell = walking.Crop(0, 0, 40, 32);
            for (int y = 9; y <= 13; y++)
            {
                for (int x = 2; x <= 13; x++)
                {
                    bool tail = x - swing[frame] is >= 2 and <= 11;
                    cell.Set(x, y, tail ? walking.Get(x - swing[frame], y) : x <= 11 ? 0 : walking.Get(x, y));
                }
            }

            sheet.Paste(cell, frame * 40, walking.Height);
        }

        Png.Write(path, sheet);
    }

    // A book open on a stand, with a glint over it.
    public static void Tome(string path)
    {
        Dictionary<char, uint> colors = new() { ['#'] = 0xFF1C1008, ['d'] = 0xFF4A2C18, ['m'] = 0xFF6E4424, ['l'] = 0xFF95643A, ['p'] = 0xFFEBDDB8, ['q'] = 0xFFB5A480, ['c'] = 0xFF6A44A0, ['g'] = 0xFFE8D8FF };
        Image sheet = new(22, 21);
        Stamp(
            sheet,
            0,
            colors,
            [
                "..........gg..........",
                ".........gggg.........",
                "..........gg..........",
                "......................",
                "..####..........####..",
                ".#pppp###....###pppp#.",
                ".#pqqqpppp##ppppqqqp#.",
                ".#ppppppppqqpppppppp#.",
                ".#pqqqqqppqqppqqqqqp#.",
                ".#ppppppppqqpppppppp#.",
                ".#cccccpppqqpppccccc#.",
                "..#####cccccccc#####..",
                ".......########.......",
                ".........#mm#.........",
                ".........#mm#.........",
                ".........#mm#.........",
                ".........#mm#.........",
                ".........#mm#.........",
                ".......##dmmd##.......",
                "......#lmmmmmml#......",
                "......##########......",
            ]);
        Png.Write(path, sheet);
    }

    // A spot the hound has found, as scratched earth with a bone's end showing, and then as the hole dug there.
    public static void Cache(string path)
    {
        Dictionary<char, uint> colors = new() { ['#'] = 0xFF1C1008, ['d'] = 0xFF4A2C18, ['m'] = 0xFF6E4424, ['l'] = 0xFF95643A, ['b'] = 0xFFEBDDB8, ['s'] = 0xFFB5A480 };
        Image sheet = new(48, 12);
        Stamp(
            sheet,
            0,
            colors,
            [
                "........................",
                "........................",
                "........................",
                "..............##........",
                ".............#bb#.......",
                "............#bs##.......",
                ".........####bs##.......",
                ".......##llm#bs#m##.....",
                ".....##llmmmmmmmmml##...",
                "....#lmmmdmmmlmmdmmml#..",
                "...#mmdmmmmmdmmmmmdmmm#.",
                "..#dddddddddddddddddddd#",
            ]);
        Stamp(
            sheet,
            24,
            colors,
            [
                "........................",
                "........................",
                "........................",
                "........................",
                "........................",
                "........................",
                "..................##....",
                "....##...........#ll##..",
                "...#ll#...######.#mmml#.",
                "..#lmmm###dddddd##mmmm#.",
                ".#mmmdm#d########d#dmmm#",
                "#dddddd#############ddd#",
            ]);
        Png.Write(path, sheet);
    }

    // The ember slime is the slime's own art in other colors, so that it moves exactly as that does.
    public static void Embers(string path, string slime)
    {
        Image sheet = Png.Read(slime);
        for (int y = 0; y < sheet.Height; y++)
        {
            for (int x = 0; x < sheet.Width; x++)
            {
                sheet.Set(x, y, Heated(sheet.Get(x, y)));
            }
        }

        Png.Write(path, sheet);
    }

    private static uint Heated(uint color)
        => color == Line ? 0xFF2A0C08
            : color == Deep ? 0xFF8C2416
            : color == Body ? 0xFFD2501C
            : color == Light ? 0xFFF28C2E
            : color == Shine ? 0xFFFFD468
            : color == Glint ? 0xFFFFF4C8
            : color == Eye ? 0xFF1C0A06
            : color;

    // Cinder oil, rime oil and water: the same stoppered flask, one with a flame on its label and one with a flake of frost.
    private static void Oils(Image sheet, int left)
    {
        string[] flask =
        [
            "..................",
            "..................",
            ".......####.......",
            ".......#cc#.......",
            ".......####.......",
            "........##........",
            ".....########.....",
            "....#sllllllg#....",
            "...#slllllllggd#..",
            "...#slggggggggd#..",
            "...#lgggggggggd#..",
            "...#lgggggggggd#..",
            "...#lgggggggggd#..",
            "...#lggggggggdd#..",
            "....#dddddddddd#..",
            ".....##########...",
            "..................",
            "..................",
        ];
        string[][] marks =
        [
            ["...x...", "..xx...", "..xyx..", ".xyyx..", ".xyyyx.", "..xxx.."],
            ["...x...", ".x.x.x.", "..xyx..", "xxyyyxx", "..xyx..", ".x.x.x."],
            ["...x...", "...x...", "..xyx..", ".xyxxx.", ".xxxxx.", "..xxx.."],
        ];
        Dictionary<char, uint>[] colors =
        [
            new() { ['#'] = 0xFF1A1018, ['c'] = 0xFF8A5A2E, ['s'] = 0xFFFFE0B0, ['l'] = 0xFFE8893A, ['g'] = 0xFFB4501E, ['d'] = 0xFF73290F, ['x'] = 0xFFFFD45A, ['y'] = 0xFFFFF2C0 },
            new() { ['#'] = 0xFF1A1018, ['c'] = 0xFF8A5A2E, ['s'] = 0xFFF4FFFF, ['l'] = 0xFF9CD4F0, ['g'] = 0xFF4E8CC4, ['d'] = 0xFF2A4E86, ['x'] = 0xFFD8F4FF, ['y'] = 0xFFFFFFFF },
            new() { ['#'] = 0xFF14161E, ['c'] = 0xFF8A5A2E, ['s'] = 0xFFFFFFFF, ['l'] = 0xFFCFE8F4, ['g'] = 0xFF9FC4DC, ['d'] = 0xFF65869E, ['x'] = 0xFF2F6FD0, ['y'] = 0xFFBFE4FF },
        ];
        for (int oil = 0; oil < colors.Length; oil++)
        {
            // The water flask comes after the heartstone.
            int at = left + ((oil < 2 ? oil : 3) * 18);
            Stamp(sheet, at, colors[oil], flask);
            for (int y = 0; y < marks[oil].Length; y++)
            {
                for (int x = 0; x < marks[oil][y].Length; x++)
                {
                    if (marks[oil][y][x] != '.')
                    {
                        sheet.Set(at + 5 + x, 8 + y, colors[oil][marks[oil][y][x]]);
                    }
                }
            }
        }
    }

    // A rough grey stone split to show the light inside it.
    private static void Heartstone(Image sheet, int left)
        => Stamp(
            sheet,
            left,
            new() { ['#'] = 0xFF17131B, ['a'] = 0xFFBDBAB6, ['b'] = 0xFF97969C, ['c'] = 0xFF73737E, ['d'] = 0xFF565562, ['t'] = 0xFF5FE0C4, ['u'] = 0xFF2E8A7C, ['w'] = 0xFFB8FFEA },
            [
                "..................",
                "..................",
                "......#####.......",
                "....##aaabb##.....",
                "...#aaabbbbbc#....",
                "..#aabbbutbbcc#...",
                "..#abbbutwtbccc#..",
                ".#abbbutwwtubccd#.",
                ".#bbbutwwtubcccd#.",
                ".#bbccutwtucccdd#.",
                ".#bcccccutccccdd#.",
                "..#ccccccucccddd#.",
                "..#cddccccccdddd#.",
                "...#ddddddddddd#..",
                "....##ddddddd##...",
                "......#######.....",
                "..................",
                "..................",
            ]);

    // Minnow, trout, eel, glowfin, goldscale and boot, then chowder, deepwater tonic and eel broth.
    private static void Catches(Image sheet, int left)
    {
        // A fish facing right: tail, body from belly to back, and an eye.
        void Fish(int at, int length, int deep, uint back, uint side, uint belly, bool spotted)
        {
            Image layer = new(18, 18);
            int start = (18 - length - 4) / 2;
            for (int x = 0; x < length; x++)
            {
                double along = (x + 0.5) / length;
                int half = Math.Max(1, (int)Math.Round(Math.Sin(Math.PI * (0.12 + (along * 0.8))) * deep));
                for (int y = -half; y < half; y++)
                {
                    uint color = y < -half / 2 ? back : y < half / 3 ? side : belly;
                    layer.Set(start + 4 + x, 9 + y, spotted && y < 0 && ((x * 3) + y + 18) % 5 == 0 ? back : color);
                }
            }

            for (int x = 0; x < 4; x++)
            {
                for (int y = -(4 - x); y < 4 - x; y++)
                {
                    layer.Set(start + x, 9 + y, back);
                }
            }

            layer.Set(start + 4 + length - 3, 8, 0xFF14100C);
            Image placed = new(18, 18);
            Lay(placed, layer, 0xFF14100C);
            sheet.Paste(placed, at, 0);
        }

        Fish(left, 9, 2, 0xFF5E7A8C, 0xFFB4C8D4, 0xFFEAF4F8, false);
        Fish(left + 18, 12, 4, 0xFF5C5A24, 0xFFB08A3A, 0xFFE8CF8A, true);
        Fish(left + 54, 10, 4, 0xFF14606A, 0xFF35C4B8, 0xFFC8FFF2, true);
        Fish(left + 72, 11, 4, 0xFFA8661A, 0xFFF0B428, 0xFFFFEE8C, false);

        Dictionary<char, uint> colors = new()
        {
            ['#'] = 0xFF14100C, ['d'] = 0xFF2E3A4A, ['e'] = 0xFF51657A, ['E'] = 0xFF8CA2B4, ['y'] = 0xFFFFE27A,
            ['b'] = 0xFF4A2E18, ['B'] = 0xFF7A5030, ['t'] = 0xFFA87848, ['c'] = 0xFF8A5A2E, ['k'] = 0xFFB9D6DE,
            ['s'] = 0xFFB0602A, ['S'] = 0xFFE89A48, ['w'] = 0xFFF8EFD8, ['g'] = 0xFF55A043,
            ['u'] = 0xFF1F5FA8, ['U'] = 0xFF3F9AE0, ['v'] = 0xFFCDF2FF,
            ['o'] = 0xFF4E6A2A, ['O'] = 0xFF8FA23E, ['P'] = 0xFFD2D878,
        };
        Stamp(
            sheet,
            left + 36,
            colors,
            [
                "..................",
                "..................",
                "..........####....",
                ".........#EEEE#...",
                "........#EEeye##..",
                "........#Eeeeeed#.",
                "........#eed####..",
                ".......#Eed#......",
                "......#Eed#.......",
                "...###Eed#........",
                "..#EEEed#.........",
                ".#Eeedd#..........",
                ".#ed####..........",
                ".#dd#.............",
                "..#dd###..........",
                "...##ddd#.........",
                ".....###..........",
                "..................",
            ]);
        Stamp(
            sheet,
            left + 90,
            colors,
            [
                "..................",
                "..................",
                ".....#######......",
                ".....#tBBBb#......",
                ".....#BBBBb#......",
                ".....#BBBBb#......",
                ".....#BtBtb#......",
                ".....#BBBBb#......",
                ".....#BBBBb####...",
                ".....#BBBBBBttb#..",
                ".....#BBBBBBBBBb#.",
                ".....#bBBBBBBBBb#.",
                ".....#bbbbbbbbbb#.",
                ".....############.",
                "..................",
                "..................",
                "..................",
                "..................",
            ]);
        Stamp(
            sheet,
            left + 108,
            colors,
            [
                "..................",
                "..................",
                ".......w...w......",
                "......w...w.......",
                ".......w...w......",
                "..................",
                "...############...",
                "..#wwSSwwwgSwww#..",
                "..#SSSwwSSSSwSS#..",
                "..##############..",
                "..#ttBBBBBBBBBb#..",
                "...#tBBBBBBBBb#...",
                "...#BBBBBBBBbb#...",
                "....#bbbbbbbb#....",
                ".....########.....",
                "..................",
                "..................",
                "..................",
            ]);
        Stamp(
            sheet,
            left + 126,
            colors,
            [
                "..................",
                "......######......",
                "......#cccc#......",
                "......######......",
                ".......#kk#.......",
                ".......#kk#.......",
                "......#kkkk#......",
                ".....#kk..kk#.....",
                "....#kvUUUUUk#....",
                "....#vUUvvUUUk#...",
                "....#vUUUUUvUu#...",
                "....#UUvUUUUuu#...",
                "....#UUUUUvUuu#...",
                "....#UUUUUUuuu#...",
                ".....#uuuuuuu#....",
                "......#######.....",
                "..................",
                "..................",
            ]);
        Stamp(
            sheet,
            left + 144,
            colors,
            [
                "..................",
                "......######......",
                "......#cccc#......",
                "......######......",
                ".......#kk#.......",
                ".......#kk#.......",
                "......#kkkk#......",
                ".....#kk..kk#.....",
                "....#kPOOOOOk#....",
                "....#POOPPOOOk#...",
                "....#POPPPPOOo#...",
                "....#OOPPPPOoo#...",
                "....#OOOPPOOoo#...",
                "....#OOOOOOooo#...",
                ".....#ooooooo#....",
                "......#######.....",
                "..................",
                "..................",
            ]);
    }

    // A shellback's plate, and the draught brewed from one.
    private static void Hides(Image sheet, int left)
    {
        Dictionary<char, uint> colors = new()
        {
            ['#'] = ShellLine, ['d'] = ShellShade, ['M'] = ShellMid, ['L'] = ShellLight, ['S'] = ShellShine, ['b'] = ShellBelly, ['c'] = 0xFF8A5A2E, ['k'] = 0xFFB9D6DE,
        };
        Stamp(
            sheet,
            left,
            colors,
            [
                "..................",
                "..................",
                "..................",
                "......######......",
                "....##LLSLMM##....",
                "...#LLSSLMMMMd#...",
                "..#LLLMMMMMMMMd#..",
                "..#LMMddddddMMd#..",
                ".#LMMdMMMMMMdMMd#.",
                ".#MMdMMMMMMMMdMd#.",
                ".#LLLLLLLLLLLLLL#.",
                ".#dddddddddddddd#.",
                "..##bb#bbbb#bb##..",
                "....##.####.##....",
                "..................",
                "..................",
                "..................",
                "..................",
            ]);
        Stamp(
            sheet,
            left + 18,
            colors,
            [
                "..................",
                "......######......",
                "......#cccc#......",
                "......######......",
                ".......#kk#.......",
                ".......#kk#.......",
                "......#kkkk#......",
                ".....#kk..kk#.....",
                "....#kSLLLLLk#....",
                "....#SLLMMLLLk#...",
                "....#SMMMMMMLd#...",
                "....#LMddddMMd#...",
                "....#LLMMMMMdd#...",
                "....#LLLLLLddd#...",
                ".....#ddddddd#....",
                "......#######.....",
                "..................",
                "..................",
            ]);
    }

    // Frostbloom, the frost pelt, hearth cider, the frost char, the rime heart and the Winter Heart charm.
    private static void Winter(Image sheet, int left)
    {
        Dictionary<char, uint> colors = new()
        {
            ['#'] = 0xFF0B1022, ['d'] = 0xFF4F6290, ['m'] = 0xFFA9C0E0, ['w'] = 0xFFF4FAFF, ['t'] = 0xFF3D7FA3, ['c'] = 0xFF94D1E4,
            ['g'] = 0xFF3F7A52, ['y'] = 0xFFF2B544, ['b'] = 0xFF8A5A2E, ['B'] = 0xFF55331C, ['k'] = 0xFFC98A48, ['r'] = 0xFFC0483C, ['p'] = 0xFFF2B0A0,
        };
        string[][] icons =
        [
            [
                "..................",
                ".......####.......",
                "......#wwwm#......",
                "...###.#ww#.###...",
                "..#wwm#.##.#mww#..",
                "..#wwwm####mwww#..",
                "...#mww#yy#wwm#...",
                "....###yyyy###....",
                "...#mww#yy#wwm#...",
                "..#wwwm####mwww#..",
                "..#wwm#.#g#.#mww#.",
                "...###..#g#..###..",
                "........#g#.......",
                ".....##.#g#.##....",
                "....#gg##g##gg#...",
                ".....##ggggg##....",
                ".......#####......",
                "..................",
            ],
            [
                "..................",
                "....##......##....",
                "...#wm#....#mw#...",
                "...#wwm####mww#...",
                "....#wwwwwwww#....",
                "...#wwwwwwwwww#...",
                "..#mwwmwwwwmwwm#..",
                "..#wwwwwwwwwwww#..",
                "..#mwwwwmmwwwwm#..",
                "...#wwmwwwwmww#...",
                "...#mwwwwwwwwm#...",
                "..#dmwwmwwmwwmd#..",
                "..#d#mwwwwwwm#d#..",
                "...#..#mwwm#..#...",
                "......#dmmd#......",
                ".......#dd#.......",
                "........##........",
                "..................",
            ],
            [
                "......w...w.......",
                ".......w...w......",
                "......w...w.......",
                "..................",
                "...##########.....",
                "...#wwwwwwww#.....",
                "...#kkkkkkkk####..",
                "...#bkbbbbbB#..#..",
                "...#bkbyybbB#..#..",
                "...#bkyyyybB#..#..",
                "...#bkbyybbB#..#..",
                "...#bkbbbbbB####..",
                "...#bkbbbbbB#.....",
                "...#bbbbbbbB#.....",
                "...#BBBBBBBB#.....",
                "....########......",
                "..................",
                "..................",
            ],
            [
                "..................",
                "..................",
                "..................",
                "..................",
                ".......###........",
                "......#ttt#.......",
                "....##tttttt##..#.",
                "..##tttwtttttt##t#",
                ".#tt#ttttttttttt#.",
                ".#mmmmmmmtttttt#..",
                "..#rrrrrrmmmmm#t#.",
                "...##rrrrrr###.##.",
                ".....###r##.......",
                "........#.........",
                "..................",
                "..................",
                "..................",
                "..................",
            ],
            [
                "..................",
                "..................",
                "....###....###....",
                "...#cww#..#ccc#...",
                "..#cwwcc##ccccc#..",
                "..#cwcccccccccct#.",
                "..#cccccccccccct#.",
                "..#tccccwwcccctt#.",
                "...#tcccwcccctt#..",
                "...#ttccccccttt#..",
                "....#ttccccttt#...",
                ".....#ttcctttd#...",
                "......#ttttdd#....",
                ".......#ttdd#.....",
                "........#dd#......",
                ".........##.......",
                "..................",
                "..................",
            ],
            [
                "..................",
                ".......#..#.......",
                "......#k##k#......",
                ".......#kk#.......",
                ".....###kk###.....",
                "....#mw####wm#....",
                "...#mwwwccwwwm#...",
                "..#dmwcwccwcwmd#..",
                "..#dmmcccccccmd#..",
                "..#dwcccwwcccwd#..",
                "..#dmmcccccccmd#..",
                "..#dmwcwccwcwmd#..",
                "...#dwwwccwwwd#...",
                "....#dw#cc#wd#....",
                ".....##dccd##.....",
                ".......#dd#.......",
                "........##........",
                "..................",
            ],
        ];
        for (int i = 0; i < icons.Length; i++)
        {
            Stamp(sheet, left + (i * 18), colors, icons[i]);
        }
    }

    // Wisp ember and the nightfall draught.
    private static void Night(Image sheet, int left)
    {
        Dictionary<char, uint> colors = new()
        {
            ['#'] = 0xFF0E2A38, ['t'] = 0xFF2496AE, ['c'] = 0xFF56D8D0, ['w'] = 0xFFC8FFF0, ['b'] = 0xFF8A5A2E, ['k'] = 0xFFB9D6DE, ['p'] = 0xFF2A2468, ['q'] = 0xFF4A44A0, ['y'] = 0xFFF4ECC0,
        };
        Stamp(
            sheet,
            left,
            colors,
            [
                "..................",
                "..........##......",
                ".........#t#......",
                "........#tt#......",
                ".......#tct#......",
                "......#tcct##.....",
                ".....#tccctt#t#...",
                "....#tcwwcctttt#..",
                "....#tcwwwcccct#..",
                "...#tccwwwwwcct#..",
                "...#tcwwwwwwcct#..",
                "...#tccwwwwccct#..",
                "....#tccwwccct#...",
                "....##ttcccctt#...",
                "......##tttt##....",
                "........####......",
                "..................",
                "..................",
            ]);
        Stamp(
            sheet,
            left + 18,
            colors,
            [
                "..................",
                "......######......",
                "......#bbbb#......",
                "......######......",
                ".......#kk#.......",
                ".......#kk#.......",
                "......#kkkk#......",
                ".....#kk..kk#.....",
                "....#kqqqqqqk#....",
                "....#qqqyyqqqk#...",
                "....#qqyyqqqqp#...",
                "....#qqyyqqqpp#...",
                "....#qqqyyqppp#...",
                "....#qqqqqpppp#...",
                ".....#ppppppp#....",
                "......#######.....",
                "..................",
                "..................",
            ]);
    }

    // In the order of the Charm enum: toadstone, lodestone, wellspring pearl, leech fang and ember.
    private static void Charms(Image sheet, int left)
    {
        Dictionary<char, uint> colors = new()
        {
            ['#'] = 0xFF14100C, ['c'] = 0xFF8A5A2E, ['d'] = 0xFF2F6B3A, ['g'] = 0xFF55A043, ['l'] = 0xFF9AD45C, ['y'] = 0xFFFFD84A,
            ['r'] = 0xFFB02E26, ['R'] = 0xFFE0584A, ['m'] = 0xFFB8C4CC, ['M'] = 0xFFF2F8FA,
            ['b'] = 0xFF1F5FA8, ['B'] = 0xFF3F9AE0, ['w'] = 0xFFCDF2FF,
            ['i'] = 0xFFE8DDC0, ['I'] = 0xFFFFFAEA, ['s'] = 0xFFB8A684,
            ['o'] = 0xFFE0661A, ['O'] = 0xFFFFA62E, ['Y'] = 0xFFFFE27A,
        };
        string[][] charms =
        [
            [
                "..................",
                "..................",
                "....##......##....",
                "...#yy#....#yy#...",
                "...#y##....##y#...",
                "...#ll######ll#...",
                "..#llllllllllgg#..",
                "..#lllgggggggggd#.",
                ".#llgggggggggggd#.",
                ".#lg##########gd#.",
                ".#ggggggggggggdd#.",
                ".#dggggggggggddd#.",
                "..#dddggggggddd#..",
                "...#dddddddddd#...",
                "....##########....",
                "..................",
                "..................",
                "..................",
            ],
            [
                "..................",
                "..................",
                "......######......",
                "....##RRRRRR##....",
                "...#RRRrrrrrrr#...",
                "...#RRr####rrr#...",
                "..#RRr#....#rrr#..",
                "..#RRr#....#rrr#..",
                "..#RRr#....#rrr#..",
                "..#RRr#....#rrr#..",
                "..#RRr#....#rrr#..",
                "..####......####..",
                "..#MMm#....#MMm#..",
                "..#Mmm#....#Mmm#..",
                "..####......####..",
                "..................",
                "..................",
                "..................",
            ],
            [
                "..................",
                "........##........",
                ".......#cc#.......",
                "......##cc##......",
                ".......#BB#.......",
                "......#BwBb#......",
                ".....#BwwBBb#.....",
                "....#BwwBBBBb#....",
                "...#BBwBBBBBBb#...",
                "...#BwBBBBBBBb#...",
                "...#BBBBBBBBbb#...",
                "...#BBBBBBBbbb#...",
                "....#BBBBbbbb#....",
                ".....#bbbbbb#.....",
                "......######......",
                "..................",
                "..................",
                "..................",
            ],
            [
                "..................",
                "..##..........##..",
                "..#c##......##c#..",
                "...#cc######cc#...",
                "....##cccccc##....",
                "......######......",
                ".....#IIiiis#.....",
                ".....#Iiiiis#.....",
                "......#Iiiis#.....",
                "......#Iiiis#.....",
                ".......#Iiis#.....",
                ".......#Iis#......",
                "........#is#......",
                "........#s#.......",
                ".......#s#........",
                ".......##.........",
                "..................",
                "..................",
            ],
            [
                "..................",
                "........##........",
                ".......#oo#.......",
                ".......#oo#.......",
                "......#oOo#...#...",
                "...#..#oOOo#.#o#..",
                "..#o##oOOOOo#oo#..",
                "..#oooOOYOOOooo#..",
                "..#ooOOYYYOOOoo#..",
                "..#oOOYYYYYOOoo#..",
                "..#oOYYYMYYYOoo#..",
                "..#ooOYMMMYOOor#..",
                "...#oOYMMMYOor#...",
                "...#rooYYYOorr#...",
                "....##rrrrrr##....",
                "......######......",
                "..................",
                "..................",
            ],
        ];
        for (int i = 0; i < charms.Length; i++)
        {
            Stamp(sheet, left + (i * 18), colors, charms[i]);
        }
    }

    // Spider silk, a hank of it, and the snare, a bundle tied up with a cord.
    private static void Webs(Image sheet, int left)
    {
        Dictionary<char, uint> colors = new()
        {
            ['#'] = 0xFF2A2C3A, ['w'] = 0xFFF4F6FF, ['g'] = 0xFFC8CCDC, ['d'] = 0xFF8C90A8, ['b'] = 0xFF8A5A2E, ['l'] = 0xFFC08A50,
        };
        Stamp(
            sheet,
            left,
            colors,
            [
                "..................",
                "..................",
                "......######......",
                "....##wwgwwg##....",
                "...#wwgwwgwwgd#...",
                "..#wgwwgwwgwwgd#..",
                "..#gwwgwwgwwgwd#..",
                "..#bbbbbbbbbbbb#..",
                "..#llllllllllbb#..",
                "..#wwgwwgwwgwgd#..",
                "..#wgwwgwwgwgdd#..",
                "...#wwgwwgwgdd#...",
                "....##wgwggd##....",
                "......######......",
                "..................",
                "..................",
                "..................",
                "..................",
            ]);
        Stamp(
            sheet,
            left + 18,
            colors,
            [
                "..................",
                "..................",
                "..g............g..",
                "...g..........g...",
                "....g..####..g....",
                ".....g#wwgg#g.....",
                "....#wwwwbwgg#....",
                "....#gwwwbwggd#...",
                "...#wwgwwbgwggd#..",
                "...#bbbbblbbbbb#..",
                "...#wgwwwbwggdd#..",
                "....#gwwwbgggd#...",
                "....#wggwbwgdd#...",
                ".....g#ggbgd#g....",
                "....g..####..g....",
                "...g..........g...",
                "..g............g..",
                "..................",
            ]);
    }

    // A grave medallion, its gold tarnished green in the grooves.
    private static void Relic(Image sheet, int left)
    {
        Dictionary<char, uint> colors = new() { ['#'] = 0xFF2A1A0C, ['g'] = 0xFFD9A23C, ['l'] = 0xFFFFDD7A, ['d'] = 0xFF8C5E22, ['v'] = 0xFF4E8A6A };
        Stamp(
            sheet,
            left,
            colors,
            [
                "..................",
                ".......####.......",
                "......#l..l#......",
                "......#l..d#......",
                ".....##llgg##.....",
                "....#llggggggd#...",
                "...#llgvvvvgggd#..",
                "...#lgvgllgvggd#..",
                "...#lgvlvvlvggd#..",
                "...#lgvlvvlvgdd#..",
                "...#ggvgllgvgdd#..",
                "...#gggvvvvggdd#..",
                "....#gggggggdd#...",
                ".....##dddd##.....",
                ".......####.......",
                "..................",
                "..................",
                "..................",
            ]);
    }

    // The Royal Jelly charm: a bead of the queen's gel hung from a little crown.
    private static void Jelly(Image sheet, int left)
    {
        Dictionary<char, uint> colors = new() { ['#'] = 0xFF0A1F1E, ['d'] = 0xFF136458, ['g'] = 0xFF1F9B82, ['G'] = 0xFF4FD0A8, ['w'] = 0xFFD0FFEA, ['y'] = 0xFFE8AC34, ['Y'] = 0xFFFFE07A, ['k'] = 0xFF2A1A0C };
        Stamp(
            sheet,
            left,
            colors,
            [
                "..................",
                "....k...kk...k....",
                "....kk.kYYk.kk....",
                "....kYkkYykkyk....",
                "....kYYyyyyyyk....",
                "....kkkkkkkkkk....",
                "......##GG##......",
                ".....#GGGGgg#.....",
                "....#GwwGgggg#....",
                "...#GwGGgggggd#...",
                "...#GGGgggggdd#...",
                "...#Ggggggggdd#...",
                "...#ggggggdddd#...",
                "....#gdddddddd#...",
                ".....##dddd##.....",
                ".......####.......",
                "..................",
                "..................",
            ]);
    }

    // Breakable pots, 20 by 24 each: a tall terracotta urn and a squat glazed jar, each followed by its shards.
    public static void Urns(string path)
    {
        Image sheet = new(20 * 4, 24);

        // Half the width of each row from the mouth down, which is the whole of a pot's shape.
        int[] tall = [4, 4, 3, 3, 4, 5, 6, 7, 7, 7, 7, 7, 6, 6, 5, 4, 3, 3, 4, 4];
        int[] squat = [5, 5, 4, 5, 7, 8, 8, 8, 8, 8, 7, 6, 5, 4];
        sheet.Paste(Pot(tall, 4, 0xFF5D331F, 0xFF894B25, 0xFFB16730, 0xFFD98C4C, 0xFFE8D2A4), 0, 0);
        sheet.Paste(Shards(0xFF5D331F, 0xFF894B25, 0xFFB16730, 0xFFD98C4C), 20, 0);
        sheet.Paste(Pot(squat, 3, 0xFF21364A, 0xFF2F546E, 0xFF45789A, 0xFF7FB4CC, 0xFFC9B27C), 40, 0);
        sheet.Paste(Shards(0xFF21364A, 0xFF2F546E, 0xFF45789A, 0xFF7FB4CC), 60, 0);
        Png.Write(path, sheet);
    }

    // A powder keg is the barrel's own art with its staves stained red, a flame burnt on its belly and a fuse out of
    // its head. Standing, then twice alight: the spark turns and the whole of it glows with every other frame.
    public static void Keg(string path, string barrel)
    {
        Image wood = Png.Read(barrel);
        string[] mark = ["...y...", "..yy...", "..yyy..", ".yyyyy.", ".yywyy.", "yywwwyy", ".ywwwy.", "..yyy.."];
        (int X, int Y)[] fuse = [(16, 7), (16, 6), (16, 5), (17, 4), (18, 3), (19, 3), (20, 3), (21, 4)];
        Image sheet = new(32 * 3, 36);
        for (int frame = 0; frame < 3; frame++)
        {
            Image keg = new(32, 36);
            for (int y = 0; y < wood.Height; y++)
            {
                for (int x = 0; x < wood.Width; x++)
                {
                    uint pixel = wood.Get(x, y);
                    int red = (int)(pixel >> 16) & 255;
                    int green = (int)(pixel >> 8) & 255;
                    int blue = (int)pixel & 255;
                    if (pixel >> 24 == 0)
                    {
                        continue;
                    }

                    // Only the wood is stained; the iron hoops are grayer than they are red.
                    if (red > blue * 3 / 2 && red > 36)
                    {
                        (green, blue) = (green * 2 / 5, blue * 3 / 5);
                    }

                    if (frame == 2)
                    {
                        (red, green, blue) = (Math.Min(255, red + 80), Math.Min(255, green + 48), Math.Min(255, blue + 24));
                    }

                    keg.Set(x + 2, y + 7, (pixel & 0xFF000000) | (uint)((red << 16) | (green << 8) | blue));
                }
            }

            for (int y = 0; y < mark.Length; y++)
            {
                for (int x = 0; x < mark[y].Length; x++)
                {
                    if (mark[y][x] != '.')
                    {
                        keg.Set(x + 12, y + 19, mark[y][x] == 'w' ? 0xFFFFE890 : 0xFFE8A030);
                    }
                }
            }

            foreach ((int x, int y) in fuse)
            {
                keg.Set(x, y, 0xFFC8B48C);
                keg.Set(x, y + 1, keg.Get(x, y + 1) >> 24 == 0 ? 0xFF3A2C20 : keg.Get(x, y + 1));
            }

            if (frame > 0)
            {
                (int sparkX, int sparkY) = fuse[^1];
                int slant = frame == 2 ? 1 : 0;
                for (int reach = 1; reach <= 3; reach++)
                {
                    uint ember = reach == 1 ? 0xFFFFE070 : reach == 2 ? 0xFFFF9830 : 0xFFE04820;
                    foreach ((int alongX, int alongY) in new[] { (1, slant), (-1, -slant), (-slant, 1), (slant, -1) })
                    {
                        if (reach < 3 || slant == 0)
                        {
                            keg.Set(sparkX + (alongX * reach), sparkY + (alongY * reach), ember);
                        }
                    }
                }

                keg.Set(sparkX, sparkY, 0xFFFFFFF0);
            }

            sheet.Paste(keg, frame * 32, 0);
        }

        Png.Write(path, sheet);
    }

    // Spikes in the floor: sunk, with only their slots showing; peeping out as a warning; and driven up.
    public static void Spikes(string path)
    {
        Image sheet = new(32 * 3, 16);
        int[] lengths = [0, 3, 12];
        for (int frame = 0; frame < lengths.Length; frame++)
        {
            int left = frame * 32;
            for (int x = 0; x < 32; x++)
            {
                bool end = x is 0 or 31;
                sheet.Set(left + x, 13, end ? 0xFF141218 : 0xFF8A8890);
                sheet.Set(left + x, 14, end ? 0xFF141218 : 0xFF55535C);
                sheet.Set(left + x, 15, 0xFF141218);
            }

            for (int spike = 0; spike < 5; spike++)
            {
                int middle = left + 4 + (spike * 6);
                for (int x = -1; x <= 1; x++)
                {
                    sheet.Set(middle + x, 13, 0xFF141218);
                }

                // Each is a thin cone: one pixel at the point, two below it and three at the root, lit from the left.
                for (int up = 0; up < lengths[frame]; up++)
                {
                    int y = 12 - up;
                    int fromTip = lengths[frame] - 1 - up;
                    int from = fromTip < 8 ? 0 : -1;
                    int to = fromTip < 4 ? 0 : 1;
                    sheet.Set(middle + from - 1, y, 0xFF141218);
                    sheet.Set(middle + to + 1, y, 0xFF141218);
                    for (int x = from; x <= to; x++)
                    {
                        sheet.Set(middle + x, y, fromTip < 2 ? 0xFFF0F2F8 : x == to && to > from ? 0xFF5E6170 : x == from ? 0xFFD4D8E4 : 0xFF9AA0AE);
                    }
                }

                if (lengths[frame] > 0)
                {
                    sheet.Set(middle, 12 - lengths[frame], 0xFF141218);
                }
            }
        }

        Png.Write(path, sheet);
    }

    private static Image Pot(int[] halves, int band, uint deep, uint shade, uint body, uint shine, uint trim)
    {
        Image layer = new(20, 24);
        int top = 23 - halves.Length;
        int widest = halves.Max();
        for (int row = 0; row < halves.Length; row++)
        {
            int half = halves[row];
            for (int x = 10 - half; x < 10 + half; x++)
            {
                // Lit from the left: a glint a third of the way across, shadow down the right side.
                double across = (x - (10 - half) + 0.5) / (half * 2);
                uint color = across < 0.12 ? shade : across < 0.2 ? body : across < 0.36 ? shine : across < 0.68 ? body : across < 0.86 ? shade : deep;

                // A painted band round the belly, broken into a pattern.
                int below = row - (halves.Length / 2);
                if (below == 0 && half > band)
                {
                    color = (x % 3 == 0) ? deep : trim;
                }
                else if (below is -2 or 2 && half == widest)
                {
                    color = deep;
                }

                // The rim catches the light and shades what is just under it.
                if (row == 0)
                {
                    color = across < 0.6 ? shine : body;
                }
                else if (row == 2)
                {
                    color = deep;
                }

                layer.Set(x, top + row, color);
            }
        }

        Image cell = new(20, 24);
        Lay(cell, layer, 0xFF1C0E0A);
        return cell;
    }

    // What is left of one: its foot still standing and pieces round it.
    private static Image Shards(uint deep, uint shade, uint body, uint shine)
    {
        Image layer = new(20, 24);
        Dictionary<char, uint> colors = new() { ['d'] = deep, ['s'] = shade, ['b'] = body, ['h'] = shine };
        string[] rows =
        [
            ".......h............",
            "......hbd...........",
            "......bbsd...hb.....",
            "..hb..sbbsd.hbsd....",
            ".hbbs..sbbd..sd.hbd.",
            ".sddd.dssssd.d..sdd.",
        ];
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                if (colors.TryGetValue(rows[y][x], out uint color))
                {
                    layer.Set(x, 17 + y, color);
                }
            }
        }

        Image cell = new(20, 24);
        Lay(cell, layer, 0xFF1C0E0A);
        return cell;
    }

    // A spike of rock about to come away from the roof, cracked at its root. Its streaks and colors are those of the
    // fixed stalactites, so that only the crack and the way it hangs alone set it apart.
    public static void Dripstone(string path)
    {
        // Each row from the roof down, drawn by hand: h is the lit streak, then m, s and d into shadow.
        string[] rows =
        [
            ".mmmmmmssmmmss..",
            "mmhhmmmmmhmmssd.",
            ".mmhhmmmshhmssd.",
            ".smhhmmmshhmsd..",
            "..shhmsmshmssd..",
            "..smhhsmmhmsd...",
            ".smmhhsmhhmsd...",
            ".sd.mhsmhhmsd...",
            "..d.mhsmhmmsd...",
            "....mhhshmssdd..",
            "....smhshmsd.d..",
            "....smhhsmsd....",
            "...smmhhsmsd....",
            "...sd.mhsmsd....",
            "......mhmmd.....",
            ".....smhmsd.....",
            ".....smhhsd.....",
            "......mhsd......",
            "......mhsdd.....",
            "......mhsd......",
            "......shsd......",
            ".......hsd......",
            ".......hmd......",
            ".......mhd......",
            ".......mh.......",
            ".......sh.......",
            "........h.......",
            "........h.......",
        ];
        Dictionary<char, uint> colors = new() { ['h'] = 0xFFC9A07A, ['m'] = 0xFFA47E63, ['s'] = 0xFF7D6053, ['d'] = 0xFF47373C };
        Image layer = new(16, 32);
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                if (colors.TryGetValue(rows[y][x], out uint color))
                {
                    layer.Set(x, y, color);
                }
            }
        }

        Image cell = new(16, 32);
        Lay(cell, layer, 0xFF100A12);

        // The crack that gives it away.
        foreach ((int x, int y) in new[] { (2, 3), (3, 3), (4, 4), (5, 3), (6, 3), (7, 4), (8, 4), (9, 3), (10, 3), (11, 4), (12, 4), (6, 5), (6, 6), (7, 7) })
        {
            if (cell.Alpha(x, y) != 0)
            {
                cell.Set(x, y, 0xFF1E141C);
            }
        }

        Png.Write(path, cell);
    }

    // A fat springy mushroom, 32 by 24: at rest, pressed flat, and thrown tall.
    public static void Springcap(string path)
    {
        Image sheet = new(32 * 3, 24);
        sheet.Paste(Mushroom(15, 9, 8, [(9, 3), (17, 1), (23, 4), (5, 6)]), 0, 0);
        sheet.Paste(Mushroom(15, 6, 5, [(8, 2), (17, 1), (24, 3), (4, 4)]), 32, 0);
        sheet.Paste(Mushroom(12, 11, 11, [(10, 4), (17, 2), (21, 6), (8, 8)]), 64, 0);
        Png.Write(path, sheet);
    }

    // The cap is half an oval so wide and tall, on a stem; its spots are placed from the cap's top.
    private static Image Mushroom(int wide, int high, int stem, (int X, int Y)[] spots)
    {
        Image cell = new(32, 24);
        Image stalk = new(32, 24);
        for (int y = 23 - stem; y < 23; y++)
        {
            int half = y >= 21 ? 7 : 5;
            for (int x = 16 - half; x < 16 + half; x++)
            {
                stalk.Set(x, y, y < 25 - stem ? 0xFF9C8466 : x < 16 - half + 2 ? 0xFFCDB690 : x < 17 ? 0xFFEFDDB8 : 0xFFB89E78);
            }
        }

        Lay(cell, stalk, 0xFF1A0C1E);
        Image cap = new(32, 24);
        int bottom = 23 - stem;
        int top = bottom - high;
        for (int y = top; y <= bottom; y++)
        {
            double down = (bottom - y) / (high + 0.5);
            int half = (int)Math.Round(wide * Math.Sqrt(Math.Max(1 - (down * down), 0)));
            for (int x = 16 - half; x < 16 + half; x++)
            {
                double across = (x - 16 + 0.5) / wide;
                uint color = y >= bottom ? 0xFF5A1F52 : across > 0.55 || y == bottom - 1 ? 0xFF8C2F7A : across < -0.35 && y < top + (high / 2) + 1 ? 0xFFE066C0 : 0xFFBC45A0;
                cap.Set(x, y, color);
            }
        }

        foreach ((int x, int y) in spots)
        {
            foreach ((int dx, int dy) in new[] { (0, 0), (1, 0), (2, 0), (0, 1), (1, 1) })
            {
                if (cap.Alpha(x + dx, top + y + dy) != 0)
                {
                    cap.Set(x + dx, top + y + dy, dy == 0 ? 0xFFFFE6F6u : 0xFFF2B4DEu);
                }
            }
        }

        Lay(cell, cap, 0xFF1A0C1E);
        return cell;
    }

    private static void Stamp(Image sheet, int left, Dictionary<char, uint> colors, string[] rows)
    {
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                if (colors.TryGetValue(rows[y][x], out uint color))
                {
                    sheet.Set(left + x, y, color);
                }
            }
        }
    }

    // The slime's dome, grown large enough to carry a face with lashes, a crown and the remains of past meals.
    private static Image Sovereign(int wide, int high, int middle, int ground, Face face)
    {
        uint line = 0xFF0A1F1E;
        uint deep = 0xFF136458;
        uint shade = 0xFF1A806E;
        uint body = 0xFF1F9B82;
        uint light = 0xFF4FD0A8;
        uint shine = 0xFFD0FFEA;
        Image cell = new(112, 96);
        bool Inside(int x, int y)
        {
            double up = (ground - y + 0.5) / high;
            if (up < 0 || up > 1)
            {
                return false;
            }

            double half = wide / 2.0 * Math.Sqrt(1 - Math.Pow(Math.Max(up - 0.18, 0) / 0.82, 2));
            if (up < 0.1)
            {
                half -= up < 0.05 ? 2 : 1;
            }

            return Math.Abs(x + 0.5 - middle) < Math.Floor(half + 0.1);
        }

        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 112; x++)
            {
                if (!Inside(x, y))
                {
                    continue;
                }

                bool edge = !Inside(x - 1, y) || !Inside(x + 1, y) || !Inside(x, y - 1) || y == ground;
                double across = (x + 0.5 - middle) / (wide / 2.0);
                double up = (double)(ground - y) / high;
                uint color = up - (across * 0.2) < 0.14 || across < -0.8 ? deep
                    : up - (across * 0.25) < 0.3 || across < -0.62 ? shade
                    : up + (across * 0.35) > 0.74 && up > 0.62 ? light
                    : body;
                cell.Set(x, y, edge ? line : color);
            }
        }

        (int X, int Y) At(double across, double up) => (middle + (int)Math.Round(across * wide / 2), ground - (int)Math.Round(up * high));
        void Marks((int X, int Y) at, Dictionary<char, uint> colors, string[] rows)
        {
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    int px = at.X + x - (rows[y].Length / 2);
                    int py = at.Y + y - (rows.Length / 2);
                    if (colors.TryGetValue(rows[y][x], out uint color) && cell.Alpha(px, py) != 0 && cell.Get(px, py) != line)
                    {
                        cell.Set(px, py, color);
                    }
                }
            }
        }

        // What she has swallowed rides at the same share of her body in every frame; the last of her only hides it.
        if (high >= 24)
        {
            Dictionary<char, uint> sunk = new() { ['b'] = 0xFF9AD8B8, ['B'] = 0xFF62AE94, ['c'] = 0xFFB6C660, ['C'] = 0xFF7E9A48, ['o'] = light };
            Marks(At(-0.46, 0.34), sunk, [".bb......bb.", "bbbbbbbbbbbb", ".BBBBBBBBBB.", "BB........BB"]);
            Marks(At(-0.16, 0.17), sunk, [".cccc.", "ccCCcc", "cCcccC", ".CCCC."]);
            Marks(At(-0.58, 0.56), sunk, ["oo", "oo"]);
            Marks(At(-0.34, 0.5), sunk, ["o"]);
        }

        if (high >= 12)
        {
            Marks(At(-0.3, 0.74), new() { ['w'] = shine }, ["..wwww", ".wwwww", "www...", "ww....", "w....."]);
        }

        Dictionary<char, uint> features = new() { ['#'] = 0xFF081410, ['w'] = 0xFFF4FFE8, ['d'] = deep, ['r'] = 0xFFB8325A };
        foreach ((double across, bool near) in new[] { (0.12, false), (0.52, true) })
        {
            (int X, int Y) eye = At(across, 0.5);
            if (face is Face.Open or Face.Bite)
            {
                Marks(eye, features, near ? [".....#", ".###..", "#ww##.", "#ww##.", "#####.", "####w.", ".###.."] : ["#.....", "..###.", ".#ww##", ".#ww##", ".#####", ".####w", "..###."]);
            }
            else if (face == Face.Shut)
            {
                Marks(eye, features, ["#....#", ".####."]);
            }
        }

        if (face == Face.Bite)
        {
            Marks(At(0.34, 0.2), features, [".############.", "##wddddddddw##", "#dwddrrrrddwd#", ".#ddrrrrrrdd#.", "...########..."]);
        }
        else if (face != Face.None)
        {
            Marks(At(0.34, 0.27), features, ["#......#", ".######."]);
        }

        // The crown is the same pixels in every frame, set down on the top of the dome.
        Dictionary<char, uint> gold = new() { ['#'] = 0xFF2A1A0C, ['g'] = 0xFFE8AC34, ['l'] = 0xFFFFE07A, ['d'] = 0xFFA66A1C, ['r'] = 0xFFD83848, ['w'] = 0xFFFFC8C8, ['b'] = 0xFF7AD8F0 };
        string[] crown =
        [
            "...........##...........",
            "..........#ll#..........",
            ".##.......#lg#.......##.",
            "#ll#.....#lggd#.....#ll#",
            "#lg#....#lggggd#....#gd#",
            "#lgg#..#lggggggd#..#ggd#",
            "#lggg##lggggggggd##gggd#",
            "#lgggggggggrrgggggggggd#",
            "#lgbbggggrrwrrggggbbggd#",
            "#lgbbggggrrrrrggggbbggd#",
            "#ddddddddddddddddddddddd",
            "########################",
        ];
        for (int y = 0; y < crown.Length; y++)
        {
            for (int x = 0; x < crown[y].Length; x++)
            {
                if (gold.TryGetValue(crown[y][x], out uint color))
                {
                    cell.Set(middle - 13 + x, ground - high - 7 + y, color);
                }
            }
        }

        return cell;
    }

    // A dome that spreads at its foot, lit from above and in front.
    private static Image Blob(int wide, int high, int middle, int ground, Face face)
    {
        Image cell = new(64, 48);
        bool Inside(int x, int y)
        {
            double up = (ground - y + 0.5) / high;
            if (up < 0 || up > 1)
            {
                return false;
            }

            double half = wide / 2.0 * Math.Sqrt(1 - Math.Pow(Math.Max(up - 0.18, 0) / 0.82, 2));
            if (up < 0.1)
            {
                half -= 1;
            }

            return Math.Abs(x + 0.5 - middle) < Math.Floor(half + 0.1);
        }

        for (int y = 0; y < 48; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                if (!Inside(x, y))
                {
                    continue;
                }

                bool edge = !Inside(x - 1, y) || !Inside(x + 1, y) || !Inside(x, y - 1) || y == ground;
                double across = (x + 0.5 - middle) / (wide / 2.0);
                double up = (double)(ground - y) / high;
                uint color = up - (across * 0.25) < 0.22 || across < -0.7 ? Deep : up + (across * 0.35) > 0.72 && up > 0.6 ? Light : Body;
                cell.Set(x, y, edge ? Line : color);
            }
        }

        // Marks sit at the same share of the body in every frame, so they ride with it.
        (int X, int Y) At(double across, double up) => (middle + (int)Math.Round(across * wide / 2), ground - (int)Math.Round(up * high));
        void Dot((int X, int Y) at, int dx, int dy, uint color)
        {
            if (cell.Alpha(at.X + dx, at.Y + dy) != 0 && cell.Get(at.X + dx, at.Y + dy) != Line)
            {
                cell.Set(at.X + dx, at.Y + dy, color);
            }
        }

        if (high >= 8)
        {
            (int X, int Y) gleam = At(-0.35, 0.72);
            Dot(gleam, 0, 0, Shine);
            Dot(gleam, 1, 0, Shine);
            Dot(gleam, 0, 1, Shine);
        }

        foreach (double across in new[] { 0.12, 0.55 })
        {
            (int X, int Y) eye = At(across, 0.5);
            switch (face)
            {
                case Face.Open:
                case Face.Bite:
                    Dot(eye, 0, -1, Glint);
                    Dot(eye, 1, -1, Eye);
                    Dot(eye, 0, 0, Eye);
                    Dot(eye, 1, 0, Eye);
                    Dot(eye, 0, 1, Eye);
                    Dot(eye, 1, 1, Eye);
                    Dot(eye, 0, 2, Eye);
                    Dot(eye, 1, 2, Eye);
                    break;
                case Face.Shut:
                    Dot(eye, 0, 0, Eye);
                    Dot(eye, 1, 0, Eye);
                    break;
            }
        }

        if (face == Face.Bite)
        {
            (int X, int Y) mouth = At(0.35, 0.22);
            for (int dx = -2; dx <= 3; dx++)
            {
                Dot(mouth, dx, 0, Eye);
                Dot(mouth, dx, 1, dx is -2 or 3 ? Eye : Deep);
            }

            Dot(mouth, -1, 1, Glint);
            Dot(mouth, 2, 1, Glint);
        }

        return cell;
    }

    private enum Face
    {
        None,
        Open,
        Shut,
        Bite,
    }
}

// The fighting pit's art: the shieldbearer from the skeleton, the pit's backdrop, its gong, the cellar door that leads
// down to it and its keeper from the blacksmith.
internal static class Pit
{
    private static readonly uint Line = 0xFF0C0A10;

    private static readonly uint[] Iron = [0xFF0C0A10, 0xFF262A33, 0xFF3D434F, 0xFF5A616D, 0xFF7E858F, 0xFFAAB0B6];

    private static readonly uint[] Crimson = [0xFF0C0A10, 0xFF3A1216, 0xFF58191C, 0xFF7C2524, 0xFF9E3A2E];

    private static readonly uint[] Bronze = [0xFF140C06, 0xFF4A2C12, 0xFF74481A, 0xFFA06C24, 0xFFCC9A3A, 0xFFEFD078];

    private static readonly uint[] Stone = [0xFF0E0C12, 0xFF1B1820, 0xFF27232D, 0xFF332E39, 0xFF423C47, 0xFF554E59];

    private static readonly uint[] Timber = [0xFF120A06, 0xFF2A180E, 0xFF442816, 0xFF5E3A1F, 0xFF7A4E2A];

    private static readonly uint[] Sand = [0xFF2E2014, 0xFF4C3722, 0xFF644A2F, 0xFF7A5D3C, 0xFF8F714A, 0xFFA8895C];

    public static void Make()
    {
        Shieldbearer();
        Backdrop();
        Gong();
        Cellar();
        Keeper();
    }

    private static void Put(Image image, int x, int y, uint pixel)
    {
        if (x >= 0 && y >= 0 && x < image.Width && y < image.Height)
        {
            image.Set(x, y, pixel);
        }
    }

    private static void Fill(Image image, int left, int top, int width, int height, uint pixel)
    {
        for (int y = top; y < top + height; y++)
        {
            for (int x = left; x < left + width; x++)
            {
                Put(image, x, y, pixel);
            }
        }
    }

    // A fixed scatter, so that the same pixels come out every time.
    private static int Grain(int x, int y)
    {
        unchecked
        {
            uint mixed = (uint)((x * 374761393) + (y * 668265263));
            mixed = (mixed ^ (mixed >> 13)) * 1274126177;
            return (int)((mixed ^ (mixed >> 16)) % 100);
        }
    }

    private static (int Red, int Green, int Blue) Split(uint pixel) => ((int)((pixel >> 16) & 0xFF), (int)((pixel >> 8) & 0xFF), (int)(pixel & 0xFF));

    private static bool Bone(uint pixel)
    {
        (int red, int green, int blue) = Split(pixel);
        return (pixel >> 24) != 0 && red > 135 && green > 118 && blue > 85;
    }

    // The skeleton, with a red cloth, an iron cap and a kite shield on the arm it leads with.
    private static void Shieldbearer()
    {
        Image skeleton = Png.Read("Assets/Enemies/Skeleton.png");
        Image sheet = new(skeleton.Width, skeleton.Height);

        // Where the shield's middle is in each frame, and whether it is swung behind the body.
        (int X, int Y, bool Behind)[][] held =
        [
            [.. Enumerable.Repeat((61, 55, false), 6)],
            [.. Enumerable.Repeat((61, 55, false), 6)],
            [(61, 55, false), (66, 52, false), (65, 49, false), (28, 54, true), (30, 58, true), (37, 56, true)],
            [(56, 54, false), (63, 62, false), (66, 66, false), (0, 0, false), (0, 0, false), (0, 0, false)],
        ];
        for (int row = 0; row < 4; row++)
        {
            for (int column = 0; column < 6; column++)
            {
                Image frame = skeleton.Crop(column * 96, row * 80, 96, 80);
                int top = Enumerable.Range(0, 80).FirstOrDefault(y => Enumerable.Range(44, 20).Any(x => Bone(frame.Get(x, y))), 31);
                bool fallen = row == 3 && column >= 3;
                (int Left, int Right, int Top) skull = Skull(frame);
                Image body = Dress(frame, fallen ? (0, 0) : (skull.Left, skull.Top + 27));
                if (!fallen)
                {
                    Cap(body, skull);
                }

                Image cell = new(96, 80);
                (int x, int y, bool behind) = held[row][column];

                // The shield breathes and strides with the head.
                if (row < 2)
                {
                    y += top - 31;
                }

                if (fallen)
                {
                    cell.Paste(body, 0, 0);
                    Dropped(cell, 74, 75);
                }
                else if (behind)
                {
                    Shield(cell, x, y);
                    Over(cell, body);
                }
                else
                {
                    cell.Paste(body, 0, 0);
                    Shield(cell, x, y);
                }

                sheet.Paste(cell, column * 96, row * 80);
            }
        }

        Png.Write("Assets/Enemies/Shieldbearer.png", sheet);
    }

    private static void Over(Image under, Image over)
    {
        for (int y = 0; y < over.Height; y++)
        {
            for (int x = 0; x < over.Width; x++)
            {
                if (over.Alpha(x, y) != 0)
                {
                    under.Set(x, y, over.Get(x, y));
                }
            }
        }
    }

    // The cloth about the hips is dyed red, and the rest of what was leather and rust is turned to iron.
    private static Image Dress(Image frame, (int X, int Y) hips)
    {
        Image result = new(frame.Width, frame.Height);
        for (int y = 0; y < frame.Height; y++)
        {
            for (int x = 0; x < frame.Width; x++)
            {
                uint pixel = frame.Get(x, y);
                (int red, int green, int blue) = Split(pixel);
                if ((pixel >> 24) != 0 && !Bone(pixel))
                {
                    int light = (red + green + blue) / 3;
                    if (light > 34 && red - blue > 26 && red - green > 18 && Math.Abs(x - hips.X) <= 8 && Math.Abs(y - hips.Y) <= 7)
                    {
                        pixel = Crimson[light < 52 ? 1 : light < 68 ? 2 : light < 90 ? 3 : 4];
                    }
                    else if (light > 40 && red - blue > 8)
                    {
                        pixel = Iron[light < 58 ? 2 : light < 84 ? 3 : light < 112 ? 4 : 5];
                    }
                }

                result.Set(x, y, pixel);
            }
        }

        return result;
    }

    // The skull is the highest broad patch of bone.
    private static (int Left, int Right, int Top) Skull(Image frame)
    {
        for (int y = 0; y < frame.Height - 4; y++)
        {
            List<int> row = [.. Enumerable.Range(0, frame.Width).Where(x => Bone(frame.Get(x, y)))];
            foreach (int left in row)
            {
                int wide = Enumerable.Range(left, 12).TakeWhile(x => x < frame.Width && Bone(frame.Get(x, y))).Count();
                if (wide >= 4)
                {
                    List<int> under = [.. Enumerable.Range(left - 4, 14).Where(x => x >= 0 && x < frame.Width && Bone(frame.Get(x, y + 3)))];
                    if (under.Count >= 6)
                    {
                        return (under.Min(), under.Max(), y);
                    }
                }
            }
        }

        return (49, 59, 31);
    }

    private static void Cap(Image image, (int Left, int Right, int Top) skull)
    {
        (int left, int right, int top) = skull;
        right = Math.Min(right, left + 10);
        int wide = right - left + 1;
        for (int y = -2; y <= 3; y++)
        {
            int inset = y switch { -2 => 3, -1 => 1, 0 => 0, _ => 0 };
            int from = left + inset - (y == 3 ? 1 : 0);
            int to = left + wide - 1 - inset + (y == 3 ? 1 : 0);
            for (int x = from; x <= to; x++)
            {
                bool edge = x == from || x == to || y == -2;
                uint pixel = edge ? Line : y == 3 ? Iron[2] : x < from + 3 ? Iron[3] : y < 1 ? Iron[5] : Iron[4];
                Put(image, x, top + y, pixel);
            }
        }

        // A nose guard comes down between the eyes.
        Fill(image, right - 3, top + 4, 1, 3, Iron[3]);
    }

    private static void Shield(Image image, int middle, int heart)
    {
        // Half widths down a kite shield, from its rounded head to its point.
        int[] half = [3, 5, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 5, 5, 5, 4, 4, 3, 3, 2, 2, 1, 1, 0];
        int top = heart - (half.Length / 2);
        for (int i = 0; i < half.Length; i++)
        {
            for (int x = -half[i]; x <= half[i]; x++)
            {
                bool outline = Math.Abs(x) == half[i] || i == 0 || i == half.Length - 1 || (i == 1 && Math.Abs(x) > half[0]);
                bool rim = !outline && (Math.Abs(x) == half[i] - 1 || i == 1 || (i > 0 && Math.Abs(x) >= half[Math.Min(i + 1, half.Length - 1)]));
                uint pixel = outline ? Line
                    : rim ? Iron[x < 0 ? 3 : 4]
                    : Math.Abs(x) <= 0 || i == 9 ? Bronze[x < 0 ? 3 : 4]
                    : Crimson[x < 0 ? 2 : 3];
                Put(image, middle + x, top + i, pixel);
            }
        }

        // The boss over where the arms of the cross meet.
        Fill(image, middle - 2, top + 8, 5, 3, Iron[3]);
        Fill(image, middle - 1, top + 7, 3, 5, Iron[3]);
        Fill(image, middle - 1, top + 8, 2, 2, Iron[5]);
        Put(image, middle - 4, top + 3, Crimson[4]);
        Put(image, middle - 3, top + 4, Crimson[1]);
        Put(image, middle + 3, top + 14, Crimson[1]);
    }

    // Let fall, it lies on its back on the ground.
    private static void Dropped(Image image, int middle, int bottom)
    {
        int[] half = [6, 10, 12, 11, 7];
        int top = bottom - half.Length + 1;
        for (int i = 0; i < half.Length; i++)
        {
            for (int x = -half[i]; x <= half[i]; x++)
            {
                bool outline = Math.Abs(x) >= half[i] - (i == 0 ? 0 : 1) || i == 0 || i == half.Length - 1;
                uint pixel = outline ? Line : i == 1 ? Iron[4] : Math.Abs(x) < 2 ? Iron[3] : Crimson[x < 0 ? 2 : 3];
                Put(image, middle + x, top + i, pixel);
            }
        }
    }

    // A vault of dressed stone, a gallery of onlookers behind a rail, two barred gates and a floor of sand.
    private static void Backdrop()
    {
        Image room = new(960, 360);
        Masonry(room, 0, 0, 960, 120, 1, 24, 12);
        Masonry(room, 0, 120, 960, 180, 2, 32, 16);

        // Beams hold the vault up.
        Fill(room, 0, 116, 960, 10, Timber[2]);
        Fill(room, 0, 116, 960, 1, Line);
        Fill(room, 0, 117, 960, 2, Timber[3]);
        Fill(room, 0, 125, 960, 1, Line);
        for (int x = 64; x < 960; x += 208)
        {
            Fill(room, x, 0, 14, 116, Timber[1]);
            Fill(room, x + 2, 0, 3, 116, Timber[2]);
            Fill(room, x - 1, 0, 1, 116, Line);
            Fill(room, x + 14, 0, 1, 116, Line);
            for (int i = 0; i < 22; i++)
            {
                Fill(room, x - 1 - i, 94 + i, 4, 1, Timber[1]);
                Fill(room, x + 11 + i, 94 + i, 4, 1, Timber[1]);
            }
        }

        // Onlookers crowd the arches above the floor.
        int seat = 0;
        for (int left = 132; left < 900; left += 112)
        {
            Arch(room, left, 138, 88, 62);
            for (int x = left + 12; x < left + 80; x += 17)
            {
                Onlooker(room, x + (Grain(x, 3) % 5) - 2, 199 + (Grain(x, 7) % 3), seat++);
            }
        }

        // The rail they lean on.
        Fill(room, 118, 196, 820, 6, Timber[3]);
        Fill(room, 118, 196, 820, 1, Timber[4]);
        Fill(room, 118, 195, 820, 1, Line);
        Fill(room, 118, 202, 820, 1, Line);
        for (int x = 124; x < 938; x += 14)
        {
            Fill(room, x, 203, 4, 14, Timber[2]);
            Fill(room, x, 203, 1, 14, Timber[3]);
            Fill(room, x - 1, 203, 1, 14, Line);
            Fill(room, x + 4, 203, 1, 14, Line);
        }

        Fill(room, 118, 217, 820, 5, Timber[1]);
        Fill(room, 118, 217, 820, 1, Line);
        Fill(room, 118, 222, 820, 1, Line);

        Portcullis(room, 322, 232);
        Portcullis(room, 874, 232);

        // Sand, raked here and stained there.
        for (int y = 300; y < 360; y++)
        {
            for (int x = 0; x < 960; x++)
            {
                int grain = Grain(x, y);
                int tone = y < 303 ? 5 : y < 318 ? 3 : y < 336 ? 2 : 1;
                if (grain < 8)
                {
                    tone = Math.Max(tone - 1, 0);
                }
                else if (grain > 93)
                {
                    tone = Math.Min(tone + 1, 5);
                }

                room.Set(x, y, Sand[tone]);
            }
        }

        Fill(room, 0, 299, 960, 1, Line);
        foreach ((int x, int y, int wide) in new[] { (260, 322, 18), (431, 340, 11), (590, 326, 24), (712, 347, 14), (808, 318, 9) })
        {
            for (int dx = -wide; dx <= wide; dx++)
            {
                for (int dy = -3; dy <= 3; dy++)
                {
                    if ((dx * dx * 9) + (dy * dy * wide * wide) <= wide * wide * 9 && Grain(x + dx, y + dy) < 78)
                    {
                        Put(room, x + dx, y + dy, 0xFF4A2418);
                    }
                }
            }
        }

        Png.Write("Assets/Backgrounds/Pit.png", room);
    }

    private static void Masonry(Image room, int left, int top, int width, int height, int tone, int block, int course)
    {
        for (int y = top; y < top + height; y++)
        {
            int row = (y - top) / course;
            for (int x = left; x < left + width; x++)
            {
                int shifted = x + (row % 2 * (block / 2));
                int within = shifted % block;
                int down = (y - top) % course;
                int stone = Grain(shifted / block, row);
                int shade = tone + (stone % 3 == 0 ? 1 : 0);
                if (within == 0 || down == 0)
                {
                    shade = 0;
                }
                else if (down == 1 || within == 1)
                {
                    shade++;
                }
                else if (Grain(x, y) < 4)
                {
                    shade--;
                }

                Put(room, x, y, Stone[Math.Clamp(shade, 0, Stone.Length - 1)]);
            }
        }
    }

    private static void Arch(Image room, int left, int top, int width, int height)
    {
        int radius = width / 2;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                double dx = x - radius + 0.5;
                double dy = Math.Min(y - 28, 0) * (radius / 28.0);
                double reach = Math.Sqrt((dx * dx) + (dy * dy));
                if (reach <= radius - 6)
                {
                    Put(room, left + x, top + y, y < 14 ? Line : 0xFF16111A);
                }
                else if (reach <= radius)
                {
                    bool joint = ((int)(Math.Atan2(dy, dx) * 8) + (y / 12)) % 3 == 0 && Grain(x / 3, y / 3) < 40;
                    Put(room, left + x, top + y, reach > radius - 1 || reach <= radius - 5 ? Line : joint ? Stone[3] : Stone[5]);
                }
            }
        }
    }

    // Someone seen from the waist up in the gloom of the gallery, sized against the hero.
    private static void Onlooker(Image room, int middle, int bottom, int seat)
    {
        uint[] coats = [0xFF3B2430, 0xFF26303F, 0xFF33362A, 0xFF402E22, 0xFF2E2840];
        uint[] skins = [0xFF8A6048, 0xFF6C4634, 0xFF9A7258];
        uint[] hairs = [0xFF1D1410, 0xFF4A2E18, 0xFF6A6460, 0xFF5A1E14];
        uint coat = coats[seat % coats.Length];
        uint skin = skins[(seat * 7) % skins.Length];
        uint hair = hairs[(seat * 3) % hairs.Length];
        int head = bottom - 24;
        for (int y = head + 9; y <= bottom; y++)
        {
            int half = y < head + 11 ? 4 : y < head + 13 ? 6 : 7;
            for (int x = -half; x <= half; x++)
            {
                Put(room, middle + x, y, Math.Abs(x) == half ? Line : coat);
            }
        }

        for (int y = 0; y < 9; y++)
        {
            int half = y is 0 or 8 ? 2 : y is 1 or 7 ? 3 : 4;
            for (int x = -half; x <= half; x++)
            {
                bool hooded = seat % 4 == 1;
                uint pixel = Math.Abs(x) == half || y == 0 ? Line
                    : y < 3 || (x < -1 && y < 7) ? (hooded ? coat : hair)
                    : skin;
                Put(room, middle + x, head + y, pixel);
            }
        }

        Put(room, middle + 1, head + 4, Line);
        Put(room, middle + 3, head + 4, Line);

        // Some have a fist in the air.
        if (seat % 5 == 2)
        {
            Fill(room, middle + 7, head - 2, 3, 15, coat);
            Fill(room, middle + 6, head - 2, 1, 15, Line);
            Fill(room, middle + 7, head - 5, 3, 3, skin);
            Fill(room, middle + 7, head - 6, 3, 1, Line);
        }
    }

    private static void Portcullis(Image room, int left, int top)
    {
        Fill(room, left - 5, top - 5, 52, 73, Stone[4]);
        Fill(room, left - 6, top - 6, 54, 1, Line);
        Fill(room, left - 6, top - 6, 1, 74, Line);
        Fill(room, left + 47, top - 6, 1, 74, Line);
        Fill(room, left - 1, top - 1, 44, 69, Line);
        Fill(room, left, top, 42, 68, 0xFF08060A);
        for (int x = left + 3; x < left + 42; x += 9)
        {
            Fill(room, x, top, 2, 68, Iron[2]);
            Fill(room, x, top, 1, 68, Iron[3]);
        }

        for (int y = top + 8; y < top + 68; y += 15)
        {
            Fill(room, left, y, 42, 2, Iron[2]);
            Fill(room, left, y, 42, 1, Iron[3]);
        }
    }

    // A bronze disc hung in a timber frame, taller than whoever strikes it.
    private static void Gong()
    {
        Image gong = new(44, 60);
        foreach (int post in new[] { 2, 37 })
        {
            Fill(gong, post, 3, 5, 57, Timber[2]);
            Fill(gong, post + 1, 3, 1, 57, Timber[4]);
            Fill(gong, post - 1, 3, 1, 57, Line);
            Fill(gong, post + 5, 3, 1, 57, Line);
            Fill(gong, post - 2, 56, 9, 4, Timber[1]);
            Fill(gong, post - 2, 55, 9, 1, Line);
        }

        Fill(gong, 0, 2, 44, 5, Timber[3]);
        Fill(gong, 0, 2, 44, 1, Timber[4]);
        Fill(gong, 0, 1, 44, 1, Line);
        Fill(gong, 0, 7, 44, 1, Line);
        Fill(gong, 14, 7, 1, 10, Bronze[1]);
        Fill(gong, 29, 7, 1, 10, Bronze[1]);
        for (int y = -15; y <= 15; y++)
        {
            for (int x = -15; x <= 15; x++)
            {
                double reach = Math.Sqrt((x * x) + (y * y));
                if (reach > 15.4)
                {
                    continue;
                }

                int tone = reach > 14.2 ? 0 : reach > 11.5 ? 2 : reach > 10.5 ? 1 : reach > 5 ? 3 : reach > 4 ? 1 : 4;
                if (tone is 2 or 3 or 4 && x + y < -6)
                {
                    tone++;
                }
                else if (tone is 2 or 3 && x + y > 10)
                {
                    tone--;
                }

                Put(gong, 22 + x, 30 + y, Bronze[tone]);
            }
        }

        Png.Write("Assets/Props/Gong.png", gong);
    }

    // An arched way through the tavern's wall, with steps going down into the dark.
    private static void Cellar()
    {
        Image door = new(44, 62);
        for (int y = 0; y < 62; y++)
        {
            for (int x = 0; x < 44; x++)
            {
                double dx = x - 21.5;
                double dy = Math.Min(y - 22, 0);
                double reach = Math.Sqrt((dx * dx) + (dy * dy));
                if (reach > 22)
                {
                    continue;
                }

                if (reach > 21 || (reach > 15 && reach <= 16))
                {
                    door.Set(x, y, Line);
                }
                else if (reach > 16)
                {
                    bool joint = y < 22 ? (int)((Math.Atan2(dy, dx) + Math.PI) * 5) != (int)((Math.Atan2(dy, dx + 1) + Math.PI) * 5) : (y - 22) % 10 == 0;
                    door.Set(x, y, joint ? Stone[2] : Stone[dx < 0 ? 5 : 4]);
                }
                else
                {
                    door.Set(x, y, 0xFF0A070C);
                }
            }
        }

        // Each step down is narrower and darker than the one before.
        for (int step = 0; step < 4; step++)
        {
            int y = 56 - (step * 6);
            int inset = step * 3;
            Fill(door, 7 + inset, y, 30 - (inset * 2), 2, Stone[Math.Max(4 - step, 1)]);
            Fill(door, 7 + inset, y + 2, 30 - (inset * 2), 4, Stone[Math.Max(2 - step, 0)]);
        }

        Png.Write("Assets/Props/CellarDoor.png", door);
    }

    // The keeper of the pit is the blacksmith gone grey, in a red leather apron, with a hammer to beat the gong with.
    private static void Keeper()
    {
        Image smith = Png.Read("Assets/Characters/Blacksmith.png");
        Image keeper = new(smith.Width, smith.Height);
        int head = Enumerable.Range(0, smith.Height).First(y => Enumerable.Range(0, 64).Any(x => smith.Alpha(x, y) != 0));
        for (int y = 0; y < smith.Height; y++)
        {
            for (int x = 0; x < smith.Width; x++)
            {
                uint pixel = smith.Get(x, y);
                (int red, int green, int blue) = Split(pixel);
                int light = (red + green + blue) / 3;
                bool brown = (pixel >> 24) != 0 && light is > 28 and < 105 && red - blue > 18 && red > green;
                if (brown && y < head + 17)
                {
                    pixel = Iron[light < 45 ? 2 : light < 62 ? 3 : light < 80 ? 4 : 5];
                }
                else if (brown && y < head + 38)
                {
                    pixel = Crimson[light < 42 ? 1 : light < 56 ? 2 : light < 74 ? 3 : 4];
                }

                keeper.Set(x, y, pixel);
            }
        }

        Png.Write("Assets/Characters/PitMaster.png", keeper);
    }
}

/// <summary>Pixels as 0xAARRGGBB.</summary>
// The art of a weapon put away is two cells side by side: with it there, and what is left while it is in hand. The
// middle of a cell is the point of the body it hangs from.
internal static class Stowage
{
    private static readonly uint Edge = 0xFF0E080A;

    // How far forward the back is bent walking and sprinting, in degrees.
    private static readonly int[] Leans = [18, 50];

    // A large weapon is one of its own held pictures, hung across the back by its middle. Nothing is left behind. The
    // rows under the first hold it slanted further for each lean of the back.
    public static void Slung(string path, string weapon, int row, int column, bool mirrored, int shift, int rise, Func<Image, int, Image> leaning)
    {
        Image upright = Hung(Png.Read(weapon), (row, column), mirrored, shift, rise);
        Image stow = new(192, 96 * (Leans.Length + 1));
        stow.Paste(upright, 0, 0);
        for (int lean = 0; lean < Leans.Length; lean++)
        {
            stow.Paste(leaning(upright, Leans[lean]), 0, 96 * (lean + 1));
        }

        Png.Write(path, stow);
    }

    // One frame of a weapon sheet, centred in a cell.
    public static Image Hung(Image sheet, (int Row, int Column) frame, bool mirrored, int shift, int rise)
    {
        Image held = sheet.Crop(frame.Column * 96, frame.Row * 96, 96, 96);
        (int left, int top, int right, int bottom) = (96, 96, 0, 0);
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 96; x++)
            {
                if (held.Alpha(x, y) > 0)
                {
                    (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x), Math.Max(bottom, y));
                }
            }
        }

        Image hung = new(96, 96);
        int across = 48 - ((right - left + 1) / 2) + shift;
        int down = 48 - ((bottom - top + 1) / 2) - rise;
        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
            {
                int from = mirrored ? left + right - x : x;
                hung.Set(across + x - left, down + y - top, held.Get(from, y));
            }
        }

        return hung;
    }

    public static Image HalfTurned(Image picture)
    {
        Image turned = new(96, 96);
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 96; x++)
            {
                turned.Set(x, y, picture.Get(95 - x, 95 - y));
            }
        }

        return turned;
    }

    // A picture turned clockwise about its middle without new colors: enlarged eightfold with its corners smoothed,
    // turned, and sampled back down. With its outline taken off first and drawn afresh, a solid shape keeps a clean
    // edge; a bow's string is nothing but line, and keeps its outline through the turn.
    public static Image Turned(Image picture, int degrees, bool relined)
    {
        bool Dark(uint pixel) => pixel >> 24 != 0 && ((pixel >> 16) & 0xFF) < 40 && ((pixel >> 8) & 0xFF) < 30 && (pixel & 0xFF) < 30;
        uint[] all = Enumerable.Range(0, 96 * 96).Select(at => picture.Get(at % 96, at / 96)).ToArray();
        uint edge = all.Where(Dark).GroupBy(pixel => pixel).OrderByDescending(group => group.Count()).First().Key;
        Image large = new(96, 96);
        for (int at = 0; at < all.Length; at++)
        {
            large.Set(at % 96, at / 96, all[at] >> 24 == 0 || (relined && Dark(all[at])) ? 0 : all[at]);
        }

        for (int pass = 0; pass < 3; pass++)
        {
            large = Doubled(large);
        }

        (double sine, double cosine) = Math.SinCos(degrees * Math.PI / 180);
        int[] offsets = relined ? [0, 1, 2, 3, 4, 5, 6, 7] : [3, 4];
        Image turned = new(96, 96);
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 96; x++)
            {
                uint[] samples = offsets.SelectMany(down => offsets.Select(across =>
                {
                    (double fromX, double fromY) = ((x * 8) + across + 0.5 - 384, (y * 8) + down + 0.5 - 384);
                    int sourceX = (int)Math.Floor((cosine * fromX) + (sine * fromY) + 384);
                    int sourceY = (int)Math.Floor((cosine * fromY) - (sine * fromX) + 384);
                    return sourceX is >= 0 and < 768 && sourceY is >= 0 and < 768 ? large.Get(sourceX, sourceY) : 0;
                })).ToArray();
                uint[] counted = relined ? samples.Where(pixel => pixel != 0).ToArray() : samples;
                if (counted.Length >= (relined ? 24 : 1))
                {
                    turned.Set(x, y, counted.GroupBy(pixel => pixel).OrderByDescending(group => group.Count()).First().Key);
                }
            }
        }

        if (!relined)
        {
            return turned;
        }

        Image lined = turned.Crop(0, 0, 96, 96);
        for (int y = 1; y < 95; y++)
        {
            for (int x = 1; x < 95; x++)
            {
                if (turned.Alpha(x, y) == 0 && (turned.Alpha(x - 1, y) > 0 || turned.Alpha(x + 1, y) > 0 || turned.Alpha(x, y - 1) > 0 || turned.Alpha(x, y + 1) > 0))
                {
                    lined.Set(x, y, edge);
                }
            }
        }

        return lined;
    }

    // Twice the size, with a corner filled wherever two sides that meet there agree and the other two do not.
    private static Image Doubled(Image small)
    {
        Image large = new(small.Width * 2, small.Height * 2);
        for (int y = 0; y < small.Height; y++)
        {
            for (int x = 0; x < small.Width; x++)
            {
                uint here = small.Get(x, y);
                uint above = y > 0 ? small.Get(x, y - 1) : here;
                uint after = x < small.Width - 1 ? small.Get(x + 1, y) : here;
                uint before = x > 0 ? small.Get(x - 1, y) : here;
                uint below = y < small.Height - 1 ? small.Get(x, y + 1) : here;
                large.Set(2 * x, 2 * y, before == above && before != below && above != after ? above : here);
                large.Set((2 * x) + 1, 2 * y, above == after && above != before && after != below ? after : here);
                large.Set(2 * x, (2 * y) + 1, below == before && below != after && before != above ? before : here);
                large.Set((2 * x) + 1, (2 * y) + 1, after == below && after != above && below != before ? below : here);
            }
        }

        return large;
    }

    // A blade hangs at the hip in a scabbard that runs down and back from the belt. The scabbard stays when the blade
    // is drawn; the hilt, guard and pommel standing out of it go with the hand. A second row holds it trailing nearly
    // level, as it lies behind a body that is bent over or crouched.
    public static void Scabbard(string path, int length, int grip, int guard)
    {
        Image stow = new(192, 192);
        foreach ((int cell, int row, double back, double down) in new[]
        {
            (0, 0, -0.76, 0.65), (1, 0, -0.76, 0.65), (0, 1, -0.95, 0.31), (1, 1, -0.95, 0.31),
        })
        {
            Image layer = new(96, 96);
            for (int y = 0; y < 96; y++)
            {
                for (int x = 0; x < 96; x++)
                {
                    // How far along the scabbard from its mouth, and how far to one side of it.
                    double along = ((x - 48) * back) + ((y - 48) * down);
                    double aside = ((x - 48) * down) - ((y - 48) * back);
                    double wide = Math.Abs(aside);
                    if (along >= -0.5 && along <= length && wide <= (along > length - 2 ? 0.8 : 1.4))
                    {
                        bool metal = along < 1.5 || along > length - 3;
                        layer.Set(x, y, metal
                            ? aside < 0 ? 0xFFD2D6E0 : 0xFF80869A
                            : aside < -0.5 ? 0xFF8A5230 : aside > 0.5 ? 0xFF40221A : 0xFF63361F);
                    }
                    else if (cell == 0 && along < -0.5 && along >= -2 && wide <= guard)
                    {
                        layer.Set(x, y, aside < 0 ? 0xFFC9B27C : 0xFF8A7448);
                    }
                    else if (cell == 0 && along < -2 && along >= -2 - grip && wide <= 1)
                    {
                        layer.Set(x, y, (int)Math.Floor(along) % 2 == 0 ? 0xFF6A3222 : 0xFF361813);
                    }
                    else if (cell == 0 && along < -2 - grip && along >= -4.5 - grip && wide <= 1.4)
                    {
                        layer.Set(x, y, aside < 0 ? 0xFFE8D2A4 : 0xFF8A7448);
                    }
                }
            }

            for (int y = 1; y < 95; y++)
            {
                for (int x = 1; x < 95; x++)
                {
                    bool beside = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }.Any(step => layer.Alpha(x + step.Item1, y + step.Item2) > 0);
                    stow.Set((cell * 96) + x, (row * 96) + y, layer.Alpha(x, y) > 0 ? layer.Get(x, y) : beside ? Edge : 0);
                }
            }
        }

        Png.Write(path, stow);
    }
}

// The body art is flat, with nothing to tell an arm from the torso: the sleeve and the shirt are often one color, and
// the lines between them have gaps. So that the game can layer things by depth, the two arms are marked: a marker pixel
// by its blue (254 near, 253 far), any other by its alpha (253 near, 252 far). The near arm is outlined by hand in each
// pose where something could be layered across it. The far arm, which only shows where nothing is in front of it, is
// whatever joins its hand within a band beside the torso without crossing a line, or is outlined by hand where that
// cannot find it.
internal static class Arms
{
    // The corners of each outline, in pixels from the head anchor. A pixel on the line is inside it.
    private static readonly Dictionary<string, Outline[]> Outlines = new()
    {
        ["Tunic"] =
        [
            new([0, 1, 2, 3, 4, 5], "-10,17 -6,16 -5,18 -5,24 -3,26 -3,29 -8,29 -9,28 -9,23 -10,21"),
            new([6], "-15,13 -11,12 -12,15 -13,17 -13,20 -14,21 -17,21 -18,18 -16,16"),
            new([7], "-14,13 -11,12 -10,17 -9,19 -9,23 -11,24 -14,24 -15,23 -15,18"),
            new([8], "-15,15 -11,14 -10,17 -11,20 -8,22 -8,25 -10,26 -13,26 -14,23 -15,19"),
            new([9], "-11,16 0,16 1,15 6,15 7,17 7,21 3,22 1,20 -11,20"),
            new([10], "-9,15 2,15 3,13 6,13 7,15 7,19 3,19 2,18 -8,18"),
            new([11], "-12,17 -4,16 0,16 1,15 4,15 5,17 5,21 0,21 -3,19 -12,19"),
            new([12], "-18,15 -15,11 -12,12 -13,16 -14,17 -13,20 -15,21 -18,21 -19,18"),
            new([13], "-16,12 -12,12 -13,15 -12,16 -13,21 -14,22 -16,22 -17,19 -17,16 -16,15"),
            new([14], "-14,13 -11,11 -10,14 -11,18 -11,23 -12,24 -15,24 -16,22 -16,18 -15,15"),
            new([15], "-16,15 -12,13 -11,16 -12,18 -10,19 -10,22 -12,23 -15,23 -16,21 -17,17"),
            new([16], "-13,14 -10,13 -9,17 -10,19 -10,22 -11,24 -14,24 -15,22 -15,20 -14,17"),
            new([17], "-17,14 -14,12 -12,14 -13,16 -11,18 -12,21 -13,22 -16,22 -18,20 -18,17"),
            new([18, 23], "-10,17 -6,16 -5,19 -5,23 -3,24 -3,28 -8,28 -9,26 -9,23 -10,21"),
            new([19], "-11,17 -7,16 -6,19 -6,22 -3,23 -3,27 -5,28 -8,28 -9,27 -9,24 -10,22 -11,20"),
            new([21, 54], "-7,9 9,9 9,15 0,15 -3,14 -6,12"),
            new([22], "-2,13 1,13 3,16 6,18 8,19 7,22 3,21 1,19 0,16"),
            new([24, 25], "-16,15 -9,15 -9,17 -15,18 -15,19 -10,19 -9,21 -9,24 -11,25 -15,25 -19,24 -20,21 -19,18 -17,17"),
            new([26], "-17,13 -14,12 -13,17 -14,19 -14,22 -15,23 -18,23 -20,21 -19,18 -18,17"),
            new([27], "-17,12 -14,11 -13,14 -15,16 -16,18 -16,21 -17,22 -20,22 -21,19 -20,17 -18,16"),
            new([28], "-17,10 -14,10 -14,14 -15,16 -14,17 -15,20 -17,21 -19,20 -20,17 -18,15"),
            new([29], "-17,13 -13,12 -13,16 -15,18 -14,19 -14,22 -16,23 -19,23 -20,20 -19,18 -17,17"),
            new([30], "-13,15 -9,12 -8,17 -7,19 -8,20 -2,21 -2,24 -4,25 -7,25 -9,22 -12,21 -13,19"),
            new([31, 66, 67, 68, 69, 70, 71], "-13,16 -9,13 -7,18 -9,19 -7,20 -3,21 -3,24 -5,25 -8,25 -9,23 -12,21 -13,19"),
            new([32], "-6,12 -2,13 -1,16 0,19 1,17 4,18 4,22 3,23 0,23 -2,22 -5,21 -6,18"),
            new([33], "-4,12 0,11 1,16 2,17 5,17 6,21 3,22 0,22 -3,20 -4,17"),
            new([34], "-13,14 -10,13 -9,17 -10,20 -6,21 -6,25 -8,26 -11,26 -12,23 -13,20 -14,17"),
            new([35], "-15,10 -9,10 -9,16 -11,20 -9,22 -8,27 -12,27 -12,23 -14,21 -15,16"),
            new([36], "-12,15 -6,14 -1,15 0,16 0,19 -3,20 -9,20 -12,18"),
            new([37], "-13,12 -8,10 -2,11 -2,15 -7,16 -13,16"),
            new([38], "-12,7 -7,7 -6,5 -5,5 -3,8 -3,11 -8,13 -12,12"),
            new([39], "-12,7 -10,6 -9,6 -7,8 -8,11 -5,12 -5,15 -9,16 -13,16 -13,11 -12,10"),
            new([40], "-7,6 -6,7 -4,8 -4,10 -7,11 -6,12 -6,15 -9,17 -12,16 -12,12 -10,9"),
            new([41], "-13,7 -11,7 -9,9 -9,12 -6,13 -6,16 -9,17 -12,15 -14,11 -14,8"),
            new([42], "-10,13 -6,12 -5,16 -4,15 -1,15 0,16 0,19 -3,20 -8,21 -10,19"),
            new([44], "-12,16 -8,15 -9,18 -5,19 -5,24 -7,24 -10,23 -10,21 -12,20"),
            new([47, 57], "-22,7 -18,7 -12,4 -8,6 -8,11 -14,12 -18,12 -22,11"),
            new([48], "-23,12 -19,11 -14,7 -4,7 -4,11 -10,11 -14,11 -18,14 -19,18 -24,18"),
            new([49], "-26,10 -21,9 -16,6 -5,6 -5,11 -11,10 -15,11 -20,12 -22,15 -26,15"),
            new([50], "-26,10 -20,9 -15,6 -5,6 -5,11 -15,11 -20,13 -22,15 -26,15"),
            new([51], "-26,10 -20,9 -15,6 -5,6 -5,11 -15,11 -20,12 -22,17 -26,17"),
            new([52, 53], "-26,9 -20,8 -15,6 -5,6 -5,10 -15,10 -20,11 -22,15 -26,15"),
            new([55], "-10,17 -7,16 -6,19 -6,22 -4,23 -4,27 -5,28 -8,28 -9,26 -9,23 -10,22"),
            new([58], "-2,13 1,13 3,16 6,18 8,19 8,23 4,22 1,20 0,16"),
            new([60], "-15,13 -11,13 -12,17 -13,18 -13,21 -17,21 -18,18 -15,16"),
            new([61], "-15,15 -11,14 -11,17 -10,19 -10,22 -12,23 -15,23 -16,21 -15,17"),
            new([62], "-15,16 -11,15 -11,18 -9,22 -9,25 -11,26 -14,25 -15,23 -16,19"),
            new([63], "-10,15 0,15 1,15 5,15 6,17 6,20 2,20 1,19 -9,19"),
            new([64], "-9,16 -2,16 0,15 2,14 6,13 7,15 7,19 3,19 1,18 -9,18"),
            new([65], "-10,16 -3,16 -1,15 3,15 4,17 4,20 0,21 -3,19 -10,19"),
        ],
        ["Armor"] =
        [
            new([0, 1, 2, 3, 4, 5], "-9,13 -4,13 -3,14 -4,17 -6,18 -6,23 -5,25 -3,26 -3,27 -5,28 -9,28 -9,26 -10,22 -11,19 -10,16"),
            new([6], "-13,12 -9,12 -10,17 -12,18 -12,22 -14,22 -16,21 -16,17 -15,14"),
            new([7], "-14,13 -9,13 -10,17 -12,18 -12,21 -14,22 -17,21 -17,18 -15,15"),
            new([8], "-12,12 -8,12 -7,15 -8,18 -8,21 -11,21 -12,19"),
            new([9, 63], "-7,12 -3,12 -2,14 7,15 7,19 1,19 -7,18"),
            new([10, 64], "-7,12 -3,12 -2,14 7,15 7,19 -6,18 -7,16"),
            new([11, 65], "-7,12 -3,12 -2,15 7,15 7,19 -7,18"),
            new([12], "-15,13 -11,12 -10,15 -12,17 -12,20 -13,21 -17,21 -17,19 -16,17"),
            new([13], "-14,13 -9,13 -10,17 -13,19 -13,23 -15,23 -16,21 -15,17"),
            new([14], "-13,13 -9,13 -9,17 -12,19 -12,21 -14,21 -16,20 -15,17 -14,15"),
            new([15], "-14,12 -10,12 -9,16 -11,19 -12,20 -16,19 -16,15"),
            new([16], "-13,12 -9,12 -9,15 -11,17 -11,21 -14,22 -14,19 -14,15"),
            new([17], "-14,13 -10,12 -9,16 -11,17 -11,21 -13,22 -16,22 -16,18 -15,16"),
            new([18], "-9,13 -3,13 -3,16 -5,18 -5,22 -3,25 -3,27 -8,27 -9,25 -10,21 -10,18 -9,16"),
            new([19, 55], "-8,15 -3,16 -3,23 -6,24 -8,21 -8,18"),
            new([21, 54], "-3,12 2,8 9,8 9,15 0,15 -3,15"),
            new([22], "-4,11 0,12 3,15 6,18 8,19 8,22 5,22 1,20 0,16 -3,14"),
            new([23], "-9,13 -3,13 -3,16 -5,18 -5,22 -3,24 -3,26 -6,27 -9,23 -10,19 -9,16"),
            new([24, 25], "-15,14 -11,14 -14,17 -15,20 -12,21 -8,20 -7,24 -9,25 -16,25 -18,23 -19,19 -17,15"),
            new([26], "-17,14 -13,14 -15,18 -14,19 -11,20 -9,22 -10,23 -15,23 -18,22 -20,19 -19,16"),
            new([27], "-18,14 -14,14 -16,17 -15,19 -16,20 -19,20 -21,19 -20,15"),
            new([28], "-17,13 -13,13 -14,17 -13,20 -15,21 -19,20 -20,17 -19,14"),
            new([29], "-17,12 -13,12 -14,16 -13,19 -15,20 -18,20 -19,17 -18,14"),
            new([30], "-8,13 -5,13 -5,17 -4,18 -4,22 -6,23 -11,22 -11,17 -9,15"),
            new([31, 66, 67, 68, 69, 70, 71], "-6,13 -3,13 -3,17 -4,20 -4,23 -7,23 -7,20 -5,18 -5,15"),
            new([32], "-4,10 2,11 3,13 6,14 8,16 8,18 4,18 0,16 -4,14"),
            new([33], "-2,11 2,11 2,13 5,14 7,16 7,20 1,20 -2,17 -3,14"),
            new([34], "-13,14 -10,13 -9,16 -9,20 -8,22 -9,24 -12,25 -13,21 -14,16"),
            new([35], "-13,13 -9,13 -9,22 -13,22 -14,19"),
            new([36], "-10,13 -6,12 -5,16 -1,16 -1,19 -9,19 -11,17 -11,15"),
            new([37], "-10,10 -7,9 -3,9 -2,12 -2,15 -7,17 -11,16 -11,13"),
            new([38], "-12,8 -7,7 -6,5 -4,6 -3,8 -3,11 -7,13 -11,13"),
            new([39], "-11,7 -9,5 -7,6 -6,8 -6,12 -8,14 -11,14 -12,10"),
            new([40], "-8,6 -6,6 -4,8 -4,11 -7,12 -7,14 -11,14 -12,10"),
            new([41], "-11,6 -9,5 -7,6 -7,9 -6,13 -8,16 -11,16 -12,11"),
            new([42], "-10,12 -6,12 -5,16 0,16 0,19 -6,19 -9,16"),
            new([44], "-9,13 -6,13 -5,16 0,16 1,19 -8,19 -11,17 -10,14"),
            new([47, 57], "-22,8 -17,6 -11,6 -11,9 -16,11 -18,13 -22,12"),
            new([48], "-26,12 -21,11 -16,10 -14,7 -8,7 -8,11 -15,12 -19,14 -21,16 -26,16"),
            new([49], "-26,13 -20,11 -14,9 -13,7 -8,7 -8,11 -15,13 -19,15 -22,17 -26,16"),
            new([50], "-26,13 -20,11 -15,10 -13,7 -8,7 -8,11 -15,12 -20,15 -26,16"),
            new([51], "-26,12 -21,10 -14,8 -13,7 -8,7 -8,11 -15,12 -21,15 -26,16"),
            new([52], "-26,12 -20,10 -13,7 -8,7 -8,11 -15,12 -19,16 -26,16"),
            new([53], "-26,12 -19,9 -12,7 -8,7 -8,11 -14,12 -20,16 -26,16"),
            new([58], "-4,12 0,13 3,15 7,18 7,23 4,22 1,20 0,17 -3,15"),
            new([60], "-13,11 -9,12 -10,16 -12,18 -12,22 -14,22 -16,21 -15,17 -14,14"),
            new([61], "-14,13 -10,13 -11,17 -12,19 -12,21 -15,22 -16,20 -15,16"),
            new([62], "-11,13 -8,13 -8,17 -8,21 -11,21 -12,18"),
        ],
        ["Robe"] =
        [
            new([0, 1, 2, 3, 4, 5], "-8,13 -5,13 -4,17 -4,22 -4,26 -4,29 -7,29 -9,27 -12,25 -12,24 -11,21 -10,18 -9,14"),
            new([6], "-13,12 -11,12 -11,17 -12,19 -13,21 -14,23 -17,23 -18,20 -17,16 -15,15"),
            new([7], "-14,14 -10,13 -10,18 -9,20 -12,22 -12,23 -15,23 -16,18 -15,15"),
            new([8], "-12,13 -9,13 -8,16 -8,20 -10,21 -13,20 -13,17"),
            new([9], "-10,15 2,15 3,16 7,16 7,21 2,21 0,20 -10,20"),
            new([10], "-8,14 2,14 3,13 7,13 7,19 2,19 -7,19"),
            new([11], "-7,16 1,16 2,18 5,18 6,21 4,23 1,23 -1,19 -7,19"),
            new([12], "-17,15 -13,11 -9,12 -9,14 -13,17 -15,18 -16,22 -18,22 -20,19 -19,17"),
            new([13], "-14,13 -11,12 -10,16 -11,19 -12,23 -15,23 -16,20 -15,16"),
            new([14], "-14,13 -11,12 -10,16 -11,19 -13,23 -15,22 -16,19 -15,15"),
            new([15], "-14,13 -11,12 -9,16 -11,19 -13,21 -17,21 -18,19 -15,17"),
            new([16], "-14,14 -10,13 -10,17 -11,19 -12,22 -14,22 -16,20 -15,16"),
            new([17], "-16,14 -12,13 -11,17 -13,20 -14,22 -17,23 -18,20 -17,17"),
            new([18], "-9,14 -4,14 -4,20 -3,23 -4,25 -4,29 -7,30 -8,27 -12,26 -12,23 -11,20 -10,17"),
            new([19], "-9,15 -6,15 -5,18 -5,23 -6,26 -10,26 -11,23 -11,20 -10,17"),
            new([21, 54], "-7,10 9,10 9,15 0,15 -3,14 -6,13"),
            new([22, 58], "-1,15 3,16 6,18 6,22 3,24 0,24 0,21 -1,18"),
            new([23], "-9,14 -4,14 -4,20 -3,23 -3,25 -4,29 -6,29 -7,26 -10,26 -11,22 -10,17"),
            new([24, 25], "-17,15 -12,13 -10,16 -12,19 -9,20 -8,24 -10,26 -17,26 -20,22 -19,17"),
            new([26], "-20,15 -13,13 -11,17 -14,18 -13,19 -13,23 -17,23 -21,21 -21,17"),
            new([27], "-19,15 -14,13 -13,17 -15,19 -15,23 -19,23 -22,22 -22,19 -20,16"),
            new([28], "-20,14 -14,13 -13,17 -14,19 -14,22 -18,23 -20,21 -21,19"),
            new([29], "-17,13 -12,13 -10,16 -13,18 -11,19 -11,23 -15,24 -19,23 -20,19 -19,17"),
            new([30], "-8,13 -4,13 -4,18 -5,20 -3,22 -3,25 -6,26 -9,25 -10,22 -11,19 -9,15"),
            new([31, 66, 67, 68, 69, 70, 71], "-8,13 -5,13 -4,17 -5,19 -3,21 -3,26 -6,27 -9,26 -10,23 -11,19 -9,15"),
            new([32], "-6,12 -3,12 -2,16 -1,19 1,20 2,20 2,25 -1,26 -4,25 -5,22 -6,19"),
            new([33], "-4,12 0,12 0,19 2,20 5,20 5,24 2,26 -1,26 -2,23 -4,20"),
            new([34], "-10,13 -7,12 -6,17 -6,21 -4,22 -4,25 -7,26 -11,26 -11,22 -11,16"),
            new([35], "-16,14 -12,14 -12,18 -8,20 -8,25 -12,26 -16,26 -17,22 -17,16"),
            new([36], "-8,13 -5,13 -4,17 -4,20 -1,21 -1,25 -3,27 -7,26 -7,22 -10,20 -10,17"),
            new([37], "-12,14 -7,13 -2,13 -2,16 -7,18 -9,20 -12,20 -13,15"),
            new([38], "-12,9 -8,8 -6,7 -5,6 -3,8 -3,10 -6,11 -6,15 -11,17 -13,14"),
            new([39], "-9,5 -8,5 -7,6 -7,12 -5,13 -5,16 -9,17 -13,15 -13,11 -11,9 -10,6"),
            new([40], "-6,7 -4,8 -4,11 -6,13 -7,16 -11,18 -12,12 -8,10 -7,8"),
            new([41], "-11,8 -9,8 -8,9 -8,13 -6,14 -6,17 -9,19 -12,19 -13,12"),
            new([42], "-7,12 -4,12 -4,16 -1,13 1,13 2,17 -2,18 -3,22 -7,21 -8,17"),
            new([44], "-9,13 -6,13 -5,17 -4,19 -3,21 -3,24 -6,25 -9,24 -9,21 -11,19 -11,16"),
            new([47, 57], "-20,11 -17,9 -13,5 -9,8 -10,12 -14,12 -15,15 -20,15"),
            new([48], "-26,11 -20,9 -6,5 -4,10 -4,12 -12,13 -19,16 -26,15"),
            new([49, 50, 53], "-26,10 -20,8 -6,5 -4,9 -4,12 -12,13 -19,15 -26,15"),
            new([51], "-26,11 -19,9 -6,6 -4,10 -5,13 -12,13 -19,16 -26,15"),
            new([52], "-26,10 -20,8 -6,6 -4,10 -5,12 -14,13 -19,15 -26,14"),
            new([55], "-9,17 -6,17 -5,19 -5,23 -6,26 -10,27 -11,24 -11,20 -10,18"),
            new([60], "-13,12 -11,12 -11,17 -11,19 -13,21 -14,23 -16,23 -17,20 -16,16 -15,14"),
            new([61], "-14,13 -10,12 -10,17 -10,19 -11,20 -12,23 -15,23 -15,19 -15,15"),
            new([62], "-12,13 -9,13 -8,16 -8,19 -10,21 -13,20 -12,16"),
            new([63], "-8,15 2,15 3,16 7,16 7,21 2,21 0,20 -8,20"),
            new([64], "-9,14 2,13 7,13 8,18 2,19 -9,18"),
            new([65], "-8,16 0,16 1,18 5,18 6,21 4,23 1,22 -1,20 -8,20"),
        ],
        ["Dress"] =
        [
            new([0, 1, 2, 3, 4, 5], "-6,12 -3,12 -4,16 -4,20 -5,21 -5,23 -4,24 -5,26 -8,26 -9,25 -8,19 -8,16 -6,14"),
            new([6], "-12,12 -9,12 -9,14 -10,15 -10,18 -9,20 -10,22 -13,21 -14,19 -13,16 -13,13"),
            new([7], "-11,12 -8,12 -8,15 -9,17 -8,18 -8,21 -9,22 -12,22 -12,15"),
            new([8], "-9,10 -7,10 -7,15 -6,17 0,17 1,18 1,20 -7,20 -10,18 -11,15 -10,12"),
            new([9], "-5,9 -2,9 -2,15 1,14 3,11 7,11 7,15 3,17 -1,18 -4,18 -5,15"),
            new([10], "-4,12 -2,12 -1,15 2,15 3,13 7,13 7,16 2,18 -3,18 -4,16"),
            new([11], "-6,12 -4,12 -3,16 2,15 6,15 6,18 -3,18 -6,17"),
            new([12], "-13,11 -9,11 -9,14 -12,16 -12,21 -14,21 -16,20 -16,16 -14,15"),
            new([13], "-12,11 -9,11 -9,14 -11,16 -10,20 -12,22 -15,21 -14,17 -13,14"),
            new([14], "-11,10 -8,10 -8,14 -10,16 -10,20 -12,22 -14,21 -13,17 -12,13"),
            new([15], "-13,11 -8,11 -8,14 -11,15 -11,18 -12,20 -15,20 -16,18 -14,15"),
            new([16], "-12,12 -9,12 -9,15 -11,17 -11,21 -13,21 -14,20 -13,16 -13,13"),
            new([17], "-12,12 -9,12 -9,15 -11,16 -11,19 -12,21 -16,21 -16,18 -14,16 -13,14"),
            new([18], "-5,12 -3,12 -4,16 -4,20 -5,22 -4,24 -5,26 -8,26 -8,23 -7,21 -8,18 -7,15"),
            new([19, 55], "-8,15 -5,15 -5,19 -4,21 -4,24 -8,24 -9,22 -9,17"),
            new([21, 54], "-4,8 8,8 8,12 -4,13"),
            new([22], "-3,9 1,10 2,14 4,17 7,20 7,23 4,22 2,19 0,17 -1,14"),
            new([23], "-6,12 -3,12 -4,16 -4,20 -5,21 -4,23 -4,25 -5,26 -9,25 -9,23 -8,21 -8,17 -7,14"),
            new([24, 25], "-9,9 -6,10 -10,15 -13,18 -12,20 -9,22 -8,24 -9,26 -12,27 -16,26 -18,24 -18,19 -15,15 -12,11"),
            new([26], "-14,14 -11,14 -12,17 -11,18 -9,20 -9,23 -11,24 -15,23 -18,21 -18,17 -16,15"),
            new([27], "-13,10 -11,10 -12,17 -10,19 -10,22 -13,23 -19,22 -20,18 -18,15 -15,14"),
            new([28], "-13,9 -11,9 -11,17 -9,19 -9,22 -12,23 -17,22 -18,18 -16,15 -14,12"),
            new([29], "-14,14 -11,14 -12,17 -10,17 -10,21 -12,22 -17,22 -18,19 -17,16"),
            new([30], "-6,10 -4,10 -5,15 -5,19 -4,21 -5,25 -6,27 -9,26 -9,18 -7,13"),
            new([31, 66, 67, 68, 69, 70, 71], "-6,10 -4,10 -4,15 -5,19 -5,21 -4,22 -4,24 -6,26 -8,26 -9,20 -8,15"),
            new([32], "-3,10 0,10 -1,16 0,19 3,20 3,23 0,23 -2,21 -4,19 -4,14"),
            new([33], "-3,10 1,10 -1,16 0,18 3,19 5,20 4,23 0,24 -3,21 -4,18"),
            new([34], "-10,13 -8,12 -8,18 -8,20 -5,22 -5,25 -8,26 -13,26 -14,23 -12,17"),
            new([35], "-9,9 -7,9 -8,18 -6,20 -4,23 -4,26 -8,26 -10,23 -11,18 -10,12"),
            new([36], "-6,12 -4,12 -4,16 -1,16 0,17 0,19 -5,19 -8,18 -8,14"),
            new([37], "-9,12 -5,10 -5,13 -2,13 -2,16 -10,16"),
            new([38], "-11,8 -3,8 -2,10 -6,12 -11,12"),
            new([39], "-9,5 -8,5 -6,7 -7,9 -6,11 -5,13 -11,14 -12,12 -11,10 -10,7"),
            new([40], "-5,8 -3,9 -3,11 -5,12 -6,15 -10,15 -10,12 -7,10"),
            new([41], "-8,6 -6,6 -5,8 -8,11 -5,12 -5,14 -8,16 -11,16 -11,9"),
            new([42], "-5,10 -3,10 -3,14 1,13 2,15 0,17 -6,18 -6,13"),
            new([43], "-3,10 -1,10 -1,15 -2,18 -3,20 -3,25 -7,25 -7,22 -6,20 -5,17 -4,14"),
            new([44], "-5,11 -4,11 -4,19 -3,21 -3,23 -7,23 -8,21 -7,15"),
            new([47, 57], "-24,7 -19,6 -16,4 -10,4 -12,7 -16,8 -18,10 -20,12 -24,12"),
            new([48], "-20,11 -16,10 -11,8 -5,5 -4,8 -10,10 -15,12 -18,15 -21,14"),
            new([49], "-21,11 -17,10 -11,8 -5,5 -4,9 -12,11 -17,13 -19,15 -21,14"),
            new([50], "-22,11 -15,8 -6,5 -5,9 -12,10 -17,14 -21,14"),
            new([51], "-22,11 -14,8 -6,6 -5,9 -12,10 -18,14 -22,14"),
            new([52, 53], "-21,11 -13,8 -5,6 -5,9 -12,10 -18,14 -21,14"),
            new([58], "-2,10 1,10 2,15 4,18 7,20 7,23 3,22 1,19 -1,16"),
            new([60], "-12,12 -9,12 -10,16 -8,19 -8,21 -11,22 -14,20 -13,16"),
            new([61], "-11,13 -9,12 -9,17 -8,18 -8,22 -11,23 -12,22 -12,16"),
            new([62], "-8,10 -7,10 -7,16 -5,18 0,18 0,20 -6,20 -9,18 -9,13"),
            new([63], "-5,10 -2,10 -2,14 1,14 3,12 7,12 7,16 2,18 -4,18 -5,15"),
            new([64], "-4,10 -2,10 -1,16 1,15 3,14 7,14 7,17 1,18 -4,18"),
            new([65], "-6,11 -3,11 -2,16 0,15 5,15 6,18 -6,18"),
        ],
    };

    // The rows of poses that are drawn.
    private static readonly int Drawn = 13;

    // The poses that strike with the near arm, whose hand therefore holds the weapon in front of everything.
    private static readonly int[] Swinging = [21, 22, 46, 54, 58];

    // The poses that show the far hand as well as, or instead of, the one that usually holds the weapon.
    private static readonly int[] Bare = [20, 21, 22, 43, 46, 54, 58, 59];

    // The far arm where filling from the hand does not reach it: a sleeve swung back, or a gauntlet, which has no skin
    // to start from.
    private static readonly Dictionary<string, Outline[]> Hidden = new()
    {
        ["Armor"] =
        [
            new([21, 54], "-14,10 -11,8 -9,8 -9,12 -10,13 -7,15 -5,17 -7,19 -10,18 -14,16 -15,13"),
            new([22, 58], "-15,11 -12,9 -10,10 -10,13 -9,15 -9,18 -12,18 -15,15"),
            new([43], "6,12 9,12 11,13 11,19 8,20 6,19"),
            new([46], "1,15 7,14 9,15 9,20 5,21 1,19"),
        ],
        ["Robe"] =
        [
            new([21, 54], "-10,11 -8,12 -8,17 -12,19 -13,22 -17,23 -17,18 -16,14 -13,12"),
            new([22, 58], "-10,11 -8,11 -8,16 -11,19 -11,23 -13,25 -16,24 -16,21 -13,18 -13,14 -12,12"),
        ],
        ["Dress"] =
        [
            new([21, 54], "-8,10 -5,10 -5,13 -7,14 -7,19 -9,20 -11,19 -11,16 -10,12"),
            new([22, 58], "-10,10 -7,10 -7,13 -9,15 -9,18 -12,18 -12,13"),
        ],
    };

    private sealed record Outline(int[] Poses, string Corners);

    public static IEnumerable<int> Led(int columns) => Swinging.Concat(Leaping.Built(Swinging, columns));

    public static void Clear()
    {
        foreach (string outfit in Outlines.Keys)
        {
            string path = $"Assets/Hero/Body{outfit}.png";
            Image sheet = Png.Read(path);

            // Under the drawn poses an earlier run left them again with the weapon in the near hand.
            if (sheet.Height > Drawn * 96)
            {
                sheet = sheet.Crop(0, 0, sheet.Width, Drawn * 96);
            }

            for (int y = 0; y < sheet.Height; y++)
            {
                for (int x = 0; x < sheet.Width; x++)
                {
                    uint pixel = sheet.Get(x, y);
                    if (pixel >> 24 is 252 or 253)
                    {
                        sheet.Set(x, y, pixel | 0xFF000000);
                    }
                    else if (pixel >> 24 == 254)
                    {
                        sheet.Set(x, y, pixel | 0xFF);
                    }
                }
            }

            Png.Write(path, sheet);
        }
    }

    public static bool Covers(string outfit, int pose, int x, int y)
        => Outlines[outfit].Any(outline => outline.Poses.Contains(pose) && Inside(Corners(outline), x, y));

    public static void Mark(int columns)
    {
        string anchors = File.ReadAllText(Path.Combine("Source", "Customization", "BodyAnchors.cs"));
        foreach ((string outfit, Outline[] outlines) in Outlines)
        {
            int start = anchors.IndexOf($"> {outfit} {{ get; }}", StringComparison.Ordinal);
            string block = anchors[start..anchors.IndexOf("];", start, StringComparison.Ordinal)];
            (int X, int Y)[] heads = System.Text.RegularExpressions.Regex.Matches(block, @"new\((\d+), (\d+), (\d+), (\d+)\)")
                .Select(match => (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value)))
                .ToArray();
            foreach (string build in new[] { "", "Feminine" })
            {
                string path = $"Assets/Hero/Body{outfit}{build}.png";
                Image sheet = Png.Read(path);
                foreach (Outline outline in outlines)
                {
                    (int X, int Y)[] corners = Corners(outline);

                    // A leaping frame has the upper body of one of these poses, arm and all.
                    foreach (int pose in outline.Poses.Concat(Leaping.Built(outline.Poses, columns)))
                    {
                        (int left, int top) = (pose % columns * 128, pose / columns * 96);
                        for (int y = 0; y < 96; y++)
                        {
                            for (int x = 0; x < 128; x++)
                            {
                                uint pixel = sheet.Get(left + x, top + y);

                                // The far hand, which usually holds the weapon, can fall inside an outline.
                                bool farHand = pixel >> 24 == 254 && ((pixel >> 16) & 0xFF) / 40 == 4;
                                if (pixel >> 24 != 0 && !farHand && Inside(corners, x - heads[pose].X, y - heads[pose].Y))
                                {
                                    sheet.Set(left + x, top + y, Marked(pixel, 254, 253));
                                }
                            }
                        }
                    }
                }

                foreach (int pose in Swinging.Concat(Leaping.Built(Swinging, columns)))
                {
                    Lead(sheet, pose % columns * 128, pose / columns * 96);
                }

                for (int pose = 0; pose < heads.Length; pose++)
                {
                    bool leaping = pose >= Leaping.First(columns);
                    int drawn = leaping ? Leaping.Upper(pose - Leaping.First(columns)) : pose;
                    Beyond(sheet, outfit, drawn, leaping, pose % columns * 128, pose / columns * 96, heads[pose]);
                }

                Png.Write(path, sheet);
            }
        }
    }

    private static uint Marked(uint pixel, uint blue, uint alpha)
        => pixel >> 24 == 254 ? (pixel & 0xFFFFFF00) | blue : (pixel & 0x00FFFFFF) | (alpha << 24);

    private static void Lead(Image sheet, int left, int top)
    {
        for (int y = top; y < top + 96; y++)
        {
            for (int x = left; x < left + 128; x++)
            {
                if (Zone(sheet.Get(x, y)) == 4)
                {
                    sheet.Set(x, y, Marked(sheet.Get(x, y), 254, 253));
                }
            }
        }
    }

    // A leaping frame is told by the pose its upper body comes from, with legs below that are not to be filled into.
    private static void Beyond(Image sheet, string outfit, int pose, bool leaping, int left, int top, (int X, int Y) head)
    {
        // The poses that swing the far arm back show it behind the torso, every other in front.
        bool back = pose is 9 or 10 or 11;
        int cut = (outfit, pose) switch
        {
            ("Dress", 33) => 128,
            (not "Dress", >= 48 and <= 53) => -3,
            (_, >= 37 and <= 39) => 8,
            _ => back ? -4 : 5,
        };

        // A dress has folds that join the hand and are not it.
        int bottom = leaping ? 26 : outfit == "Dress" && pose <= 5 ? 28 : 34;
        uint At(int x, int y) => sheet.Get(left + x, top + y);
        bool Near(uint pixel) => pixel >> 24 == 253 || (pixel >> 24 == 254 && (pixel & 0xFF) == 254);
        bool Line(uint pixel) => pixel >> 24 == 255 && ((pixel >> 16) & 0xFF) < 46 && ((pixel >> 8) & 0xFF) < 46 && (pixel & 0xFF) < 46;
        bool Hand(int x, int y)
            => At(x, y) >> 24 != 0 && !Near(At(x, y))
                && (Zone(At(x, y)) == 4 || (Bare.Contains(pose) && Zone(At(x, y)) == 1 && y >= head.Y + 12 && y <= head.Y + (leaping ? 24 : 28)));

        List<(int X, int Y)> arm = [];
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (Hand(x, y))
                {
                    arm.Add((x, y));
                }
            }
        }

        HashSet<(int X, int Y)> seen = [.. arm];
        for (int at = 0; at < arm.Count; at++)
        {
            foreach ((int x, int y) in new[] { (arm[at].X + 1, arm[at].Y), (arm[at].X - 1, arm[at].Y), (arm[at].X, arm[at].Y + 1), (arm[at].X, arm[at].Y - 1) })
            {
                bool within = x is >= 0 and < 128 && y >= head.Y + 7 && y <= head.Y + bottom && y < 96
                    && (back ? x <= head.X + cut : x >= head.X + cut);
                if (within && At(x, y) >> 24 != 0 && !Near(At(x, y)) && !Line(At(x, y)) && seen.Add((x, y)))
                {
                    arm.Add((x, y));
                }
            }
        }

        // The line round the arm is part of it.
        foreach ((int x, int y) in arm.ToArray())
        {
            for (int near = 0; near < 9; near++)
            {
                (int toX, int toY) = (x + (near % 3) - 1, y + (near / 3) - 1);
                if (toX is >= 0 and < 128 && toY is >= 0 and < 96 && Line(At(toX, toY)) && seen.Add((toX, toY)))
                {
                    arm.Add((toX, toY));
                }
            }
        }

        foreach (Outline outline in Hidden.GetValueOrDefault(outfit, []).Where(outline => outline.Poses.Contains(pose)))
        {
            (int X, int Y)[] corners = Corners(outline);
            for (int y = 0; y < 96; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    if (At(x, y) >> 24 != 0 && !Near(At(x, y)) && Inside(corners, x - head.X, y - head.Y) && seen.Add((x, y)))
                    {
                        arm.Add((x, y));
                    }
                }
            }
        }

        foreach ((int x, int y) in arm)
        {
            sheet.Set(left + x, top + y, Marked(At(x, y), 253, 252));
        }
    }

    private static int Zone(uint pixel) => pixel >> 24 == 254 ? (int)((pixel >> 16) & 0xFF) / 40 : 0;

    private static (int X, int Y)[] Corners(Outline outline)
        => outline.Corners.Split(' ')
            .Select(corner => corner.Split(','))
            .Select(corner => (int.Parse(corner[0]), int.Parse(corner[1])))
            .ToArray();

    private static bool Inside((int X, int Y)[] corners, int x, int y)
    {
        bool odd = false;
        for (int index = 0; index < corners.Length; index++)
        {
            (int fromX, int fromY) = corners[index];
            (int toX, int toY) = corners[(index + 1) % corners.Length];
            (int alongX, int alongY) = (toX - fromX, toY - fromY);
            int squared = (alongX * alongX) + (alongY * alongY);
            double near = squared == 0 ? 0 : Math.Clamp((((x - fromX) * alongX) + ((y - fromY) * alongY)) / (double)squared, 0, 1);
            double offX = x - fromX - (near * alongX);
            double offY = y - fromY - (near * alongY);
            if ((offX * offX) + (offY * offY) <= 0.25)
            {
                return true;
            }

            if (fromY > y != toY > y && x < fromX + ((y - fromY) * alongX / (double)alongY))
            {
                odd = !odd;
            }
        }

        return odd;
    }
}

// The body art is drawn with the weapon in the far hand, which is the right hand of a figure facing left. Facing right
// the right hand is the near one, so every pose is made again under the others with the weapon in the near hand: the arm
// that hung or swung there goes behind the body, which is filled in where it was, and an arm is drawn from the near
// shoulder to where the weapon already is, so that no anchor or weapon picture changes. Poses that strike with the near
// arm are as they should be already, and those that show one arm only just call that one near.
internal static class RightHand
{
    private static readonly int Poses = 78;

    private static readonly uint Line = 0xFF07050A;

    // Whether a pose leans into a sprint, with the shoulders high up beside the head.
    private static bool Leaning(int pose) => pose is >= 48 and < 54 or >= 75;

    // The run carries on with the arm of the near side swinging forward across the chest in these frames, so its upper
    // body is taken from half a stride away, where that arm is out of the way.
    private static bool Crossing(int pose) => pose is >= 63 and < 66;

    public static void Make(int columns)
    {
        string anchors = File.ReadAllText(Path.Combine("Source", "Customization", "BodyAnchors.cs"));
        int[] led = Arms.Led(columns).ToArray();
        foreach (string outfit in new[] { "Tunic", "Armor", "Robe", "Dress" })
        {
            int start = anchors.IndexOf($"> {outfit} {{ get; }}", StringComparison.Ordinal);
            string block = anchors[start..anchors.IndexOf("];", start, StringComparison.Ordinal)];
            int[][] places = System.Text.RegularExpressions.Regex.Matches(block, @"new\((\d+), (\d+), (\d+), (\d+)\)")
                .Select(match => match.Groups.Values.Skip(1).Select(group => int.Parse(group.Value)).ToArray())
                .ToArray();
            foreach (string build in new[] { "", "Feminine" })
            {
                string path = $"Assets/Hero/Body{outfit}{build}.png";
                Image read = Png.Read(path);
                int height = Poses / columns * 96;
                Image sheet = new(read.Width, height * 2);
                sheet.Paste(read.Crop(0, 0, read.Width, height), 0, 0);
                for (int pose = 0; pose < Poses; pose++)
                {
                    Image cell = Cell(read, columns, pose);
                    if (!led.Contains(pose))
                    {
                        if (Crossing(pose))
                        {
                            cell = Joined(cell, Cell(read, columns, pose - 3), places[pose], places[pose - 3]);
                        }

                        cell = Swap(cell, places[pose], Leaning(pose), outfit, build.Length > 0);
                    }

                    sheet.Paste(cell, pose % columns * 128, height + (pose / columns * 96));
                }

                Png.Write(path, sheet);
            }
        }
    }

    // Running, jumping, creeping, sprinting and lunging low, the other arm is thrown out or back, and runs into the
    // shoulders where it cannot be cleanly taken off: it stays as it is, with a shield on its hand.
    private static bool Thrown(int pose) => Leaning(pose) || pose is (>= 9 and <= 17) or (>= 24 and <= 29) or 47 or 57;

    // The other arm of every pose again, as it is with a shield on it and as it is on a two-handed weapon. Facing left
    // it is the near arm, which is taken off, the body filled in where it was, and drawn anew from the shoulder; facing
    // right it is the far one, which shows only past the body. The shield arm reaches to where ShieldAnchors says, the
    // gripping one to a point of the haft behind the weapon hand, whichever way the weapon points in that pose.
    public static void Brace(int columns)
    {
        string anchors = File.ReadAllText(Path.Combine("Source", "Customization", "BodyAnchors.cs"));
        (int X, int Y)[] shields = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Path.Combine("Source", "Customization", "ShieldAnchors.cs")), @"new\((-?\d+), (-?\d+)\)")
            .Select(match => (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value)))
            .ToArray();
        (double X, double Y)[] aims = Greatweapons.Aims();
        int[] led = Arms.Led(columns).ToArray();
        foreach (string outfit in new[] { "Tunic", "Armor", "Robe", "Dress" })
        {
            int start = anchors.IndexOf($"> {outfit} {{ get; }}", StringComparison.Ordinal);
            string block = anchors[start..anchors.IndexOf("];", start, StringComparison.Ordinal)];
            int[][] places = System.Text.RegularExpressions.Regex.Matches(block, @"new\((\d+), (\d+), (\d+), (\d+)\)")
                .Select(match => match.Groups.Values.Skip(1).Select(group => int.Parse(group.Value)).ToArray())
                .ToArray();
            foreach (string build in new[] { "", "Feminine" })
            {
                // Only the feminine figure wears the dress.
                if (outfit == "Dress" && build.Length == 0)
                {
                    continue;
                }

                Image body = Png.Read($"Assets/Hero/Body{outfit}{build}.png");
                foreach (bool grip in new[] { false, true })
                {
                    Image sheet = new(body.Width, body.Height);
                    for (int pose = 0; pose < Poses; pose++)
                    {
                        int[] place = places[pose];

                        (int X, int Y) Reach((double X, double Y) shoulder)
                            => grip ? Haft(place, aims[Held(pose)], shoulder) : Strap(place, shields[pose]);

                        // Facing left, a strike drawn with the near arm is never shown: another stands in for it. Half
                        // way through the armed run that arm crosses the chest, so the upper body of half a stride
                        // earlier is carried on over the legs.
                        Image far = Cell(body, columns, pose);
                        if (Crossing(pose))
                        {
                            far = Carried(far, sheet, columns, place, places[pose - 3], pose - 3);
                        }
                        else if (!led.Contains(pose) && !Thrown(pose))
                        {
                            far = Engage(far, place, true, outfit, build.Length > 0, Reach);
                        }

                        Image near = Cell(body, columns, Poses + pose);
                        if (!Thrown(pose))
                        {
                            near = Engage(near, place, false, outfit, build.Length > 0, Reach);
                        }

                        (int left, int top) = (pose % columns * 128, pose / columns * 96);
                        sheet.Paste(far, left, top);
                        sheet.Paste(near, left, (Poses / columns * 96) + top);
                    }

                    Png.Write($"Assets/Hero/Body{outfit}{build}{(grip ? "Grip" : "Shield")}.png", sheet);
                }
            }
        }
    }

    // The archer's stance with both arms taken off and the body filled in behind them: the game draws the arms and bow
    // itself, at whatever angle is aimed.
    public static void Unarm(int columns)
    {
        string anchors = File.ReadAllText(Path.Combine("Source", "Customization", "BodyAnchors.cs"));
        int stance = (6 * columns) + 2;
        foreach (string outfit in new[] { "Tunic", "Armor", "Robe", "Dress" })
        {
            int start = anchors.IndexOf($"> {outfit} {{ get; }}", StringComparison.Ordinal);
            string block = anchors[start..anchors.IndexOf("];", start, StringComparison.Ordinal)];
            int[] place = System.Text.RegularExpressions.Regex.Matches(block, @"new\((\d+), (\d+), (\d+), (\d+)\)")[stance]
                .Groups.Values.Skip(1).Select(group => int.Parse(group.Value)).ToArray();
            foreach (string build in new[] { "", "Feminine" })
            {
                if (outfit == "Dress" && build.Length == 0)
                {
                    continue;
                }

                Image cell = Cell(Png.Read($"Assets/Hero/Body{outfit}{build}.png"), columns, stance);
                Png.Write($"Assets/Hero/Body{outfit}{build}Aim.png", Bare(cell, place[0], place[1], build.Length > 0));
            }
        }
    }

    private static Image Bare(Image cell, int headX, int headY, bool feminine)
    {
        Dictionary<(int X, int Y), uint> arms = [];
        Dictionary<(int X, int Y), uint> body = [];
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                uint pixel = cell.Get(x, y);
                if (pixel >> 24 != 0)
                {
                    (Near(pixel) || Far(pixel) || Zone(pixel) == 4 ? arms : body)[(x, y)] = pixel;
                }
            }
        }

        Dictionary<(int X, int Y), uint> result = new(body);
        (double X, double Y) shoulder = Shoulder(body, headX, headY, false);
        foreach (((int X, int Y) at, uint pixel) in Fill(body, arms, headY, (int)Math.Floor(shoulder.X) - 4))
        {
            result[at] = pixel;
        }

        // Sleeves drawn without a mark stick out at the shoulders: from the neck to above the belt only the torso stays,
        // outlined where that cuts through the figure. A bust reaches a pixel further.
        (int back, int front) = (headX - 4, headX + (feminine ? 6 : 5));
        foreach ((int X, int Y) at in result.Keys.Where(at => at.Y >= headY + 9 && at.Y <= headY + 18 && (at.X < back || at.X > front)).ToArray())
        {
            result.Remove(at);
        }

        for (int y = headY + 10; y <= headY + 18; y++)
        {
            foreach (int edge in new[] { back, front })
            {
                if (result.ContainsKey((edge, y)))
                {
                    result[(edge, y)] = Line;
                }
            }
        }

        // Outlines left with nothing inside them go, and so do scraps cut off from the figure.
        (int X, int Y)[] lone = result.Where(pair => IsDark(pair.Value) && !Around(pair.Key).Any(next => result.TryGetValue(next, out uint beside) && !IsDark(beside)))
            .Select(pair => pair.Key)
            .Where(at => arms.Keys.Any(was => Math.Abs(was.X - at.X) <= 2 && Math.Abs(was.Y - at.Y) <= 2))
            .ToArray();
        foreach ((int X, int Y) at in lone)
        {
            result.Remove(at);
        }

        foreach (List<(int X, int Y)> scrap in Pieces(result).Where(piece => piece.Count < 14).ToArray())
        {
            foreach ((int X, int Y) at in scrap)
            {
                result.Remove(at);
            }
        }

        Image bare = new(128, 96);
        foreach (((int x, int y), uint pixel) in result)
        {
            bare.Set(x, y, pixel);
        }

        // The face is left as it was, since hair and hats are fitted to it.
        for (int y = headY - 2; y <= headY + 6; y++)
        {
            for (int x = headX - 4; x <= headX + 5; x++)
            {
                if (!arms.ContainsKey((x, y)))
                {
                    bare.Set(x, y, cell.Get(x, y));
                }
            }
        }

        return bare;
    }

    // The pose whose weapon picture a pose is shown with, as PlayerSheet plans it for a two-handed weapon.
    private static int Held(int pose)
        => pose switch
        {
            35 or 47 or 57 => 45,
            >= 72 => new[] { 43, 21, 22, 46, 56, 44 }[pose - 72],
            >= 66 => 31,
            >= 60 => 0,
            _ => pose,
        };

    // One pose's upper body, arms and all, moved to sit under another's head, over that one's legs. The head stays that
    // one's own, which hair and hats are fitted to.
    private static Image Carried(Image legs, Image sheet, int columns, int[] under, int[] over, int upper)
    {
        Image from = Cell(sheet, columns, upper);
        Image built = new(128, 96);
        (int across, int down) = (under[0] - over[0], under[1] - over[1]);
        int waist = under[1] + 26;
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (y >= waist)
                {
                    built.Set(x, y, Near(legs.Get(x, y)) ? 0 : legs.Get(x, y));
                }
                else if (Math.Abs(x - under[0]) <= 5 && y - under[1] is >= -2 and <= 6)
                {
                    built.Set(x, y, legs.Get(x, y));
                }
                else if (x - across is >= 0 and < 128 && y - down is >= 0 and < 96)
                {
                    built.Set(x, y, from.Get(x - across, y - down));
                }

                // So does the weapon hand, wherever the arm now in front does not hide it.
                if (Zone(legs.Get(x, y)) == 4 && !Near(built.Get(x, y)))
                {
                    built.Set(x, y, legs.Get(x, y));
                }
            }
        }

        return built;
    }

    private static (int X, int Y) Strap(int[] place, (int X, int Y) from) => (place[0] + from.X, place[1] + from.Y);

    // Behind the weapon hand for choice, else wherever along the haft the arm can reach.
    private static (int X, int Y) Haft(int[] place, (double X, double Y) aim, (double X, double Y) shoulder)
    {
        (int X, int Y)[] holds = new[] { -7, -5, 6, -3, 4 }
            .Select(along => ((int)Math.Round(place[2] + (aim.X * along)), (int)Math.Round(place[3] + (aim.Y * along))))
            .ToArray();
        (int X, int Y)[] within = holds.Where(at => Distance(shoulder, at) <= 15.5).ToArray();
        return within.Length > 0 ? within[0] : holds.MinBy(at => Distance(shoulder, at));
    }

    // One pose with its other arm drawn to a point: the near one facing left, else the far one.
    private static Image Engage(Image cell, int[] place, bool nearSide, string outfit, bool feminine, Func<(double X, double Y), (int X, int Y)> reach)
    {
        Dictionary<(int X, int Y), uint> arm = [];
        Dictionary<(int X, int Y), uint> other = [];
        Dictionary<(int X, int Y), uint> body = [];
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                uint pixel = cell.Get(x, y);
                if (pixel >> 24 != 0)
                {
                    bool weaponHand = Zone(pixel) == 4;
                    bool mine = !weaponHand && (nearSide ? Near(pixel) : Far(pixel));
                    bool theirs = weaponHand || (nearSide ? Far(pixel) : Near(pixel));
                    (mine ? arm : theirs ? other : body)[(x, y)] = pixel;
                }
            }
        }

        (int headX, int headY) = (place[0], place[1]);
        (double X, double Y) shoulder = Shoulder(body, headX, headY, false);

        // The far shoulder shows a little further forward than the near one.
        if (!nearSide)
        {
            shoulder = (shoulder.X + 2, shoulder.Y);
        }

        (int X, int Y) hand = reach(shoulder);
        Dictionary<(int X, int Y), uint> result = new(body);
        Dictionary<(int X, int Y), uint> filled = arm.Count == 0 ? [] : Fill(body, arm, headY, (int)Math.Floor(shoulder.X) - 4);
        foreach (((int X, int Y) at, uint pixel) in filled)
        {
            result[at] = pixel;
        }

        foreach (((int X, int Y) at, uint pixel) in other)
        {
            result[at] = pixel;
        }

        Dictionary<(int X, int Y), uint> drawn = Limb(shoulder, (hand.X, hand.Y), arm, outfit, feminine);
        string[] fist = [".###.", "#332#", "#322#", "#221#", ".###."];
        for (int row = 0; row < fist.Length; row++)
        {
            for (int column = 0; column < fist[row].Length; column++)
            {
                (int X, int Y) at = (hand.X + column - 2, hand.Y + row - 2);
                if (fist[row][column] == '#')
                {
                    drawn[at] = Line;
                }
                else if (fist[row][column] != '.')
                {
                    // A gauntlet is plain steel, and a bare hand takes the skin's color.
                    int level = fist[row][column] - '0';
                    drawn[at] = outfit == "Armor"
                        ? level switch { 3 => 0xFFB0B2BEu, 2 => 0xFF8C8E9Au, _ => 0xFF686A76u }
                        : 0xFE2800FFu | ((uint)level << 8);
                }
            }
        }

        // The near arm lies over everything; the far one only shows where nothing else is.
        foreach (((int X, int Y) at, uint pixel) in drawn)
        {
            if (nearSide || !result.ContainsKey(at))
            {
                result[at] = Marked(nearSide ? pixel : Shaded(pixel), nearSide);
            }
        }

        if (nearSide)
        {
            // The shoulder keeps its own shape, which in armor is its plate.
            double around = outfit == "Armor" ? 4.5 : 3;
            foreach (((int X, int Y) at, uint pixel) in arm)
            {
                if (Distance(at, (shoulder.X, shoulder.Y - 1)) <= around && at.Y <= shoulder.Y + 1 && Zone(pixel) is not (1 or 4))
                {
                    result[at] = pixel;
                }
            }
        }

        // Outlines left with nothing inside them go.
        (int X, int Y)[] lone = result.Where(pair => IsDark(pair.Value) && !Around(pair.Key).Any(next => result.TryGetValue(next, out uint beside) && !IsDark(beside)))
            .Select(pair => pair.Key)
            .Where(at => arm.Keys.Any(was => Math.Abs(was.X - at.X) <= 2 && Math.Abs(was.Y - at.Y) <= 2))
            .ToArray();
        foreach ((int X, int Y) at in lone)
        {
            result.Remove(at);
        }

        // Spurs left standing where the arm was, joined to the figure by one side or none, go too.
        for (int pass = 0; pass < 3; pass++)
        {
            (int X, int Y)[] spurs = result.Keys
                .Where(at => !drawn.ContainsKey(at) && !other.ContainsKey(at) && arm.Keys.Any(was => Math.Abs(was.X - at.X) <= 2 && Math.Abs(was.Y - at.Y) <= 2))
                .Where(at => new[] { (at.X + 1, at.Y), (at.X - 1, at.Y), (at.X, at.Y + 1), (at.X, at.Y - 1) }.Count(result.ContainsKey) <= 1)
                .ToArray();
            foreach ((int X, int Y) at in spurs)
            {
                result.Remove(at);
            }
        }

        // So do scraps cut off from the rest of the figure.
        foreach (List<(int X, int Y)> scrap in Pieces(result).Where(piece => piece.Count < 14 && !piece.Any(other.ContainsKey)))
        {
            foreach ((int X, int Y) at in scrap)
            {
                result.Remove(at);
            }
        }

        Image engaged = new(128, 96);
        foreach (((int x, int y), uint pixel) in result)
        {
            if (x is >= 0 and < 128 && y is >= 0 and < 96)
            {
                engaged.Set(x, y, pixel);
            }
        }

        // The face is left as it was: an arm raised past it reads as passing beyond, and hair and hats are fitted to it.
        for (int y = headY - 2; y <= headY + 6; y++)
        {
            for (int x = headX - 4; x <= headX + 5; x++)
            {
                if (!arm.ContainsKey((x, y)))
                {
                    engaged.Set(x, y, cell.Get(x, y));
                }
            }
        }

        return engaged;
    }

    // The runs of pixels that touch one another, corners included.
    private static IEnumerable<List<(int X, int Y)>> Pieces(Dictionary<(int X, int Y), uint> picture)
    {
        HashSet<(int X, int Y)> seen = [];
        foreach ((int X, int Y) start in picture.Keys)
        {
            if (!seen.Add(start))
            {
                continue;
            }

            List<(int X, int Y)> piece = [start];
            for (int at = 0; at < piece.Count; at++)
            {
                piece.AddRange(Around(piece[at]).Where(next => picture.ContainsKey(next) && seen.Add(next)).ToArray());
            }

            yield return piece;
        }
    }

    private static Image Cell(Image sheet, int columns, int pose) => sheet.Crop(pose % columns * 128, pose / columns * 96, 128, 96);

    // One pose's body above the waist, moved to sit under the other's head, over the other's legs.
    private static Image Joined(Image legs, Image upper, int[] under, int[] over)
    {
        Image built = new(128, 96);
        (int across, int down) = (under[0] - over[0], under[1] - over[1]);
        int waist = under[1] + 26;
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (y >= waist)
                {
                    built.Set(x, y, Near(legs.Get(x, y)) ? 0 : legs.Get(x, y));
                }
                else if (x - across is >= 0 and < 128 && y - down is >= 0 and < 96)
                {
                    uint pixel = upper.Get(x - across, y - down);
                    built.Set(x, y, Far(pixel) || Zone(pixel) == 4 ? 0 : pixel);
                }
            }
        }

        return built;
    }

    private static Image Swap(Image cell, int[] place, bool leaning, string outfit, bool feminine)
    {
        (int headX, int headY, int handX, int handY) = (place[0], place[1], place[2], place[3]);
        Dictionary<(int X, int Y), uint> near = [];
        Dictionary<(int X, int Y), uint> far = [];
        Dictionary<(int X, int Y), uint> body = [];
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                uint pixel = cell.Get(x, y);
                if (pixel >> 24 != 0)
                {
                    (Near(pixel) ? near : Far(pixel) || Zone(pixel) == 4 ? far : body)[(x, y)] = pixel;
                }
            }
        }

        // Only one arm shows: it is already where it should be, and only changes sides.
        if (near.Count == 0)
        {
            Image same = cell.Crop(0, 0, 128, 96);
            foreach (((int x, int y), uint pixel) in far.Where(pair => Zone(pair.Value) == 4))
            {
                same.Set(x, y, Marked(pixel, true));
            }

            return same;
        }

        (double X, double Y) shoulder = Shoulder(body, headX, headY, leaning);
        (double X, double Y) hand = (handX, handY);
        Dictionary<(int X, int Y), uint> result = new(body);
        Dictionary<(int X, int Y), uint> filled = leaning ? [] : Fill(body, near, headY, (int)Math.Floor(shoulder.X) - 4);
        foreach (((int X, int Y) at, uint pixel) in filled)
        {
            result[at] = pixel;
        }

        // The arm that was near is now the far one, and shows only past the body.
        foreach (((int X, int Y) at, uint pixel) in near)
        {
            if (!filled.ContainsKey(at))
            {
                result[at] = Marked(Shaded(pixel), false);
            }
        }

        // A hand raised behind the head has its arm drawn already.
        bool raised = hand.Y < shoulder.Y - 2 && hand.X < shoulder.X + 3;
        if (raised)
        {
            foreach (((int X, int Y) at, uint pixel) in body.Where(pair => pair.Key.X <= headX - 7 && pair.Key.Y <= headY + 15))
            {
                result[at] = Marked(pixel, true);
            }
        }
        else
        {
            foreach (((int X, int Y) at, uint pixel) in Limb(shoulder, hand, near, outfit, feminine))
            {
                result[at] = Marked(pixel, true);
            }

            // The shoulder keeps its own shape, which in armor is its plate.
            double reach = outfit == "Armor" ? 4.5 : 3;
            foreach (((int X, int Y) at, uint pixel) in near)
            {
                if (Distance(at, (shoulder.X, shoulder.Y - 1)) <= reach && at.Y <= shoulder.Y + 1 && Zone(pixel) is not (1 or 4))
                {
                    result[at] = pixel;
                }
            }
        }

        foreach (((int X, int Y) at, uint pixel) in far)
        {
            if (Zone(pixel) == 4 || Distance(at, hand) <= 4.5)
            {
                result[at] = Marked(pixel, true);
            }
        }

        // A hand that was partly behind the body is made whole.
        if (far.Values.Count(pixel => Zone(pixel) == 4) < 18)
        {
            string[] fist = [".###.", "#332#", "#322#", "#221#", ".###."];
            for (int row = 0; row < fist.Length; row++)
            {
                for (int column = 0; column < fist[row].Length; column++)
                {
                    (int X, int Y) at = (handX + column - 2, handY + row - 2);
                    if (fist[row][column] == '#' && !(result.TryGetValue(at, out uint there) && Zone(there) == 4))
                    {
                        result[at] = Marked(Line, true);
                    }
                    else if (fist[row][column] is >= '0' and <= '4')
                    {
                        result[at] = 0xFEA000FE | ((uint)(fist[row][column] - '0') << 8);
                    }
                }
            }
        }

        // Outlines left with nothing inside them go, but not a point of the art that stood alone to begin with, such as
        // the tip of a toe.
        Dictionary<(int X, int Y), uint> before = near.Concat(far).Concat(body).ToDictionary();
        bool Alone(Dictionary<(int X, int Y), uint> picture, (int X, int Y) at)
            => !Around(at).Any(next => picture.TryGetValue(next, out uint beside) && !IsDark(beside));
        bool ByArm((int X, int Y) at) => near.Keys.Any(arm => Math.Abs(arm.X - at.X) <= 2 && Math.Abs(arm.Y - at.Y) <= 2);
        for (int pass = 0; pass < 2; pass++)
        {
            (int X, int Y)[] lone = result.Where(pair => IsDark(pair.Value) && Alone(result, pair.Key) && (ByArm(pair.Key) || !Alone(before, pair.Key)))
                .Select(pair => pair.Key)
                .ToArray();
            foreach ((int X, int Y) at in lone)
            {
                result.Remove(at);
            }
        }

        Image drawn = new(128, 96);
        foreach (((int x, int y), uint pixel) in result)
        {
            if (x is >= 0 and < 128 && y is >= 0 and < 96)
            {
                drawn.Set(x, y, pixel);
            }
        }

        return drawn;
    }

    private static (double X, double Y) Shoulder(Dictionary<(int X, int Y), uint> body, int headX, int headY, bool leaning)
    {
        int drop = leaning ? 10 : 15;
        int[] row = body.Keys.Where(at => at.Y >= headY + drop && at.Y <= headY + drop + 1 && at.X >= headX - 22 && at.X <= headX + 6)
            .Select(at => at.X)
            .ToArray();
        double middle = row.Length > 0 ? (row.Min() + row.Max()) / 2.0 : headX - 5;
        return (Math.Min(middle - 1.5, headX - 5), headY + drop);
    }

    // What of the body was under the near arm: each pixel of the arm inside the body's silhouette takes the color of the
    // body beside it in its row. Above the waist the body goes no farther back than behind its shoulders, whatever a
    // skirt flying out below might suggest.
    private static Dictionary<(int X, int Y), uint> Fill(Dictionary<(int X, int Y), uint> body, Dictionary<(int X, int Y), uint> arm, int headY, int behind)
    {
        Dictionary<int, int> back = Edges(body, arm, -1).ToDictionary(edge => edge.Key, edge => edge.Key < headY + 25 ? Math.Max(edge.Value, behind) : edge.Value);
        Dictionary<int, int> front = Edges(body, arm, 1);
        bool Within(int x, int y) => back.TryGetValue(y, out int from) && front.TryGetValue(y, out int to) && x >= from && x <= to;
        HashSet<(int X, int Y)> inside = [.. arm.Keys.Where(at => at.Y >= headY + 11 && Within(at.X, at.Y))];

        // The shadow the arm cast on the body goes with it.
        HashSet<(int X, int Y)> cast = [];
        foreach ((int x, int y) in inside)
        {
            foreach (int across in new[] { x + 1, x - 1, x + 2 })
            {
                if (body.TryGetValue((across, y), out uint pixel) && (IsDark(pixel) || (Zone(pixel) != 0 && Level(pixel) <= 1))
                    && back.TryGetValue(y, out int from) && front.TryGetValue(y, out int to) && across > from && across < to)
                {
                    cast.Add((across, y));
                }
            }
        }

        bool Good((int X, int Y) at)
            => body.TryGetValue(at, out uint pixel) && !cast.Contains(at) && Zone(pixel) is not (1 or 4 or 6) && !IsDark(pixel)
                && !(Zone(pixel) is 2 or 3 && Level(pixel) == 0);

        Dictionary<(int X, int Y), uint> filled = [];
        foreach ((int x, int y) in inside.Union(cast).OrderBy(at => at.Y).ThenByDescending(at => at.X))
        {
            (int X, int Y)? beside = Enumerable.Range(1, 11).Select(along => (x + along, y))
                .Concat(Enumerable.Range(1, 11).Select(along => (x - along, y)))
                .Where(Good)
                .Select(at => ((int X, int Y)?)at)
                .FirstOrDefault();
            if (beside is (int X, int Y) found)
            {
                filled[(x, y)] = Unmarked(body[found]);
            }
            else if (filled.TryGetValue((x, y - 1), out uint above))
            {
                filled[(x, y)] = above;
            }
        }

        foreach ((int x, int y) in filled.Keys.ToArray())
        {
            bool open = !body.ContainsKey((x - 1, y)) && !filled.ContainsKey((x - 1, y));
            if (open || (back.TryGetValue(y, out int edge) && edge == x))
            {
                filled[(x, y)] = Line;
            }
        }

        return filled;
    }

    // The silhouette's edge on one side in every row, run straight across the rows where the arm covers that edge.
    private static Dictionary<int, int> Edges(Dictionary<(int X, int Y), uint> body, Dictionary<(int X, int Y), uint> arm, int side)
    {
        Dictionary<int, int> known = [];
        foreach (IGrouping<int, (int X, int Y)> row in body.Keys.GroupBy(at => at.Y))
        {
            int edge = side < 0 ? row.Min(at => at.X) : row.Max(at => at.X);
            if (!arm.ContainsKey((edge + side, row.Key)) && !arm.ContainsKey((edge + (2 * side), row.Key)))
            {
                known[row.Key] = edge;
            }
        }

        Dictionary<int, int> edges = new(known);
        int[] rows = known.Keys.Order().ToArray();
        for (int index = 1; index < rows.Length; index++)
        {
            (int above, int below) = (rows[index - 1], rows[index]);
            for (int y = above + 1; y < below; y++)
            {
                edges[y] = (int)Math.Round(known[above] + ((known[below] - known[above]) * (y - above) / (double)(below - above)));
            }
        }

        return edges;
    }

    // An arm from the shoulder to the hand, in the sleeve of the outfit.
    private static Dictionary<(int X, int Y), uint> Limb((double X, double Y) shoulder, (double X, double Y) hand, Dictionary<(int X, int Y), uint> old, string outfit, bool feminine)
    {
        double distance = Distance(shoulder, hand);
        (double X, double Y) toward = ((hand.X - shoulder.X) / distance, (hand.Y - shoulder.Y) / distance);
        (double X, double Y) elbow;
        if (hand.Y > shoulder.Y + 4)
        {
            // A low hand: the upper arm hangs and the forearm reaches forward.
            elbow = (shoulder.X + 1.5 + (Math.Max(0, distance - 18) * toward.X), shoulder.Y + 7.5);
        }
        else
        {
            (double upperLength, double lowerLength) = (7.5, 8);
            if (distance >= upperLength + lowerLength)
            {
                elbow = (shoulder.X + (toward.X * distance * 0.47), shoulder.Y + (toward.Y * distance * 0.47) + 1);
            }
            else
            {
                double along = ((upperLength * upperLength) - (lowerLength * lowerLength) + (distance * distance)) / (2 * distance);
                double aside = Math.Sqrt(Math.Max((upperLength * upperLength) - (along * along), 0));
                (double X, double Y) one = (shoulder.X + (toward.X * along) - (toward.Y * aside), shoulder.Y + (toward.Y * along) + (toward.X * aside));
                (double X, double Y) other = (shoulder.X + (toward.X * along) + (toward.Y * aside), shoulder.Y + (toward.Y * along) - (toward.X * aside));

                // The elbow goes down and back.
                elbow = one.Y - (one.X * 0.8) >= other.Y - (other.X * 0.8) ? one : other;
            }
        }

        (double X, double Y) wrist = (hand.X - ((hand.X - elbow.X) * 0.22), hand.Y - ((hand.Y - elbow.Y) * 0.22));

        // Lit, plain and shaded.
        uint[] sleeve = Cloth(outfit == "Armor" ? 3 : 2);
        uint[] forearm = sleeve;
        if (outfit == "Armor")
        {
            uint[] grey = old.Values.Where(pixel => pixel >> 24 == 253 && !IsDark(pixel) && IsGrey(pixel))
                .OrderBy(pixel => ((pixel >> 16) & 0xFF) + ((pixel >> 8) & 0xFF) + (pixel & 0xFF))
                .ThenBy(pixel => pixel)
                .ToArray();
            forearm = grey.Length > 0
                ? new[] { 0.85, 0.55, 0.2 }.Select(part => grey[(int)(grey.Length * part)] | 0xFF000000).ToArray()
                : [0xFFC8C8D2, 0xFFA0A0AC, 0xFF6E6E7A];
        }

        (double upper, double lower) = outfit switch
        {
            "Tunic" => (2.2, 1.7),
            "Armor" => (2.2, 1.9),
            "Robe" => (2.3, 2.4),
            _ => (1.9, 1.6),
        };
        if (feminine)
        {
            (upper, lower) = (upper - 0.3, lower - 0.2);
        }

        Dictionary<(int X, int Y), uint> limb = [];
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                (double first, double firstSide) = From((x, y), shoulder, elbow);
                (double second, double secondSide) = From((x, y), elbow, wrist);
                bool top = first - upper <= second - lower;
                (double away, double side, double radius, uint[] tones) = top ? (first, firstSide, upper, sleeve) : (second, secondSide, lower, forearm);

                // A robe's wide sleeve ends in a band of its trim.
                if (!top && outfit == "Robe" && Distance((x, y), wrist) <= lower + 0.4 && Distance(elbow, wrist) > 3)
                {
                    tones = Cloth(3);
                }

                if (away <= radius)
                {
                    limb[(x, y)] = side > radius * 0.35 ? tones[2] : side > -radius * 0.4 ? tones[1] : tones[0];
                }
                else if (away <= radius + 1 && y > shoulder.Y - 1)
                {
                    limb[(x, y)] = Line;
                }
            }
        }

        return limb;
    }

    private static uint[] Cloth(int zone)
        => new[] { 3, 2, 1 }.Select(level => 0xFE0000FF | ((uint)(zone * 40) << 16) | ((uint)level << 8)).ToArray();

    // How far a point is from a stretch of line, and how far below its nearest point.
    private static (double Away, double Below) From((double X, double Y) at, (double X, double Y) from, (double X, double Y) to)
    {
        (double across, double down) = (to.X - from.X, to.Y - from.Y);
        double squared = (across * across) + (down * down);
        double part = squared == 0 ? 0 : Math.Clamp((((at.X - from.X) * across) + ((at.Y - from.Y) * down)) / squared, 0, 1);
        (double X, double Y) nearest = (from.X + (across * part), from.Y + (down * part));
        return (Distance(at, nearest), at.Y - nearest.Y);
    }

    private static double Distance((double X, double Y) from, (double X, double Y) to)
        => Math.Sqrt(((from.X - to.X) * (from.X - to.X)) + ((from.Y - to.Y) * (from.Y - to.Y)));

    private static IEnumerable<(int X, int Y)> Around((int X, int Y) at)
        => Enumerable.Range(0, 9).Select(index => (at.X + (index % 3) - 1, at.Y + (index / 3) - 1));

    private static bool Near(uint pixel) => pixel >> 24 == 253 || (pixel >> 24 == 254 && (pixel & 0xFF) == 254);

    private static bool Far(uint pixel) => pixel >> 24 == 252 || (pixel >> 24 == 254 && (pixel & 0xFF) == 253);

    private static int Zone(uint pixel) => pixel >> 24 == 254 ? (int)((pixel >> 16) & 0xFF) / 40 : 0;

    private static int Level(uint pixel) => (int)((pixel >> 8) & 0xFF);

    private static bool IsDark(uint pixel)
        => pixel >> 24 is not (0 or 254) && ((pixel >> 16) & 0xFF) < 46 && ((pixel >> 8) & 0xFF) < 46 && (pixel & 0xFF) < 46;

    private static bool IsGrey(uint pixel)
    {
        (int red, int green, int blue) = ((int)((pixel >> 16) & 0xFF), (int)((pixel >> 8) & 0xFF), (int)(pixel & 0xFF));
        return Math.Abs(red - green) < 20 && blue >= red - 5 && red > 60;
    }

    private static uint Marked(uint pixel, bool near)
        => pixel >> 24 == 254
            ? (pixel & 0xFFFFFF00) | (near ? 254u : 253u)
            : (pixel & 0x00FFFFFF) | ((near ? 253u : 252u) << 24);

    private static uint Unmarked(uint pixel) => pixel >> 24 == 254 ? pixel | 0xFF : pixel | 0xFF000000;

    // A step darker, as what is on the far side is.
    private static uint Shaded(uint pixel)
    {
        if (pixel >> 24 == 254)
        {
            return Level(pixel) > 0 ? pixel - 0x100 : pixel;
        }

        if (IsDark(pixel))
        {
            return pixel;
        }

        uint Dim(int shift) => (uint)(((pixel >> shift) & 0xFF) * 0.75) << shift;
        return (pixel & 0xFF000000) | Dim(16) | Dim(8) | Dim(0);
    }
}

// The greatsword, great axe and halberd, drawn from scratch along the line the longsword takes in each of its frames, so
// that they swing in step with it, with its smears flung out as far as they are longer.
internal static class Greatweapons
{
    private static readonly uint Edge = 0xFF0F080A;

    private static readonly uint[] Smear = [0xFFF4F8FF, 0xFFBCCCE8];

    // How far a weapon on the back points up from level, toward its far end, for each lean of the back.
    private static readonly (string Name, int Reach, double From, double To, int[] Slung)[] Weapons =
    [
        ("Greatsword", 36, -13, 36, [-55, -73, -105]),
        ("Greataxe", 31, -15, 31, [128, 110, 78]),
        ("Halberd", 42, -20, 42, [128, 110, 78]),
    ];

    // The way the blade points in each frame of the longsword: from the grip to the farthest of its outline.
    public static (double X, double Y)[] Aims()
    {
        Image sword = Png.Read("Assets/Hero/WeaponSword.png");
        (double X, double Y)[] aims = new (double, double)[sword.Height / 96 * 6];
        for (int frame = 0; frame < aims.Length; frame++)
        {
            (int X, int Y) far = (48, 48);
            for (int y = 0; y < 96; y++)
            {
                for (int x = 0; x < 96; x++)
                {
                    uint pixel = sword.Get((frame % 6 * 96) + x, (frame / 6 * 96) + y);
                    bool dark = pixel >> 24 != 0 && ((pixel >> 16) & 0xFF) < 45 && ((pixel >> 8) & 0xFF) < 45 && (pixel & 0xFF) < 45;
                    if (dark && Squared(x, y) > Squared(far.X, far.Y))
                    {
                        far = (x, y);
                    }
                }
            }

            double length = Math.Sqrt(Squared(far.X, far.Y));
            aims[frame] = length == 0 ? (1, 0) : ((far.X - 48) / length, (far.Y - 48) / length);
        }

        return aims;
    }

    public static void Make()
    {
        Image sword = Png.Read("Assets/Hero/WeaponSword.png");
        (double X, double Y)[] aims = Aims();
        foreach ((string name, int reach, double from, double to, int[] slung) in Weapons)
        {
            Image sheet = new(sword.Width, sword.Height);
            for (int frame = 0; frame < aims.Length; frame++)
            {
                (int left, int top) = (frame % 6 * 96, frame / 6 * 96);
                Image cell = Flung(sword.Crop(left, top, 96, 96), reach / 26.0);
                Lay(cell, name, aims[frame], 0);
                sheet.Paste(cell, left, top);
            }

            Png.Write($"Assets/Hero/Weapon{name}.png", sheet);

            // Nothing of a weapon this size stays behind when it is taken out, so the second cell of each row is empty.
            Image stow = new(192, 96 * slung.Length);
            for (int lean = 0; lean < slung.Length; lean++)
            {
                (double sine, double cosine) = Math.SinCos(slung[lean] * Math.PI / 180);
                Image cell = new(96, 96);
                Lay(cell, name, (cosine, -sine), (from + to) / 2);
                stow.Paste(cell, 0, 96 * lean);
            }

            Png.Write($"Assets/Hero/Stow{name}.png", stow);
        }
    }

    private static int Squared(int x, int y) => ((x - 48) * (x - 48)) + ((y - 48) * (y - 48));

    // The smears of a frame, scaled out from the grip as far as the cell allows.
    private static Image Flung(Image frame, double scale)
    {
        double farthest = 0;
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 96; x++)
            {
                if (Smear.Contains(frame.Get(x, y)))
                {
                    farthest = Math.Max(farthest, Math.Sqrt(Squared(x, y)));
                }
            }
        }

        Image flung = new(96, 96);
        double by = farthest == 0 ? 1 : Math.Max(1, Math.Min(scale, 46 / farthest));
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 96; x++)
            {
                int fromX = (int)Math.Round(48 + ((x - 48) / by));
                int fromY = (int)Math.Round(48 + ((y - 48) / by));
                if (fromX is >= 0 and < 96 && fromY is >= 0 and < 96 && Smear.Contains(frame.Get(fromX, fromY)))
                {
                    flung.Set(x, y, frame.Get(fromX, fromY));
                }
            }
        }

        return flung;
    }

    // A weapon laid along a direction, with the point so far along it at the middle of the cell, and outlined.
    private static void Lay(Image cell, string name, (double X, double Y) aim, double middle)
    {
        Image layer = new(96, 96);
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 96; x++)
            {
                // How far along the weapon toward its far end, and how far to the side its edge leads with.
                double along = ((x - 48) * aim.X) + ((y - 48) * aim.Y) + middle;
                double aside = ((y - 48) * aim.X) - ((x - 48) * aim.Y);
                uint color = name switch
                {
                    "Greatsword" => Greatsword(along, aside),
                    "Greataxe" => Greataxe(along, aside),
                    _ => Halberd(along, aside),
                };
                layer.Set(x, y, color);
            }
        }

        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 96; x++)
            {
                if (layer.Alpha(x, y) > 0)
                {
                    cell.Set(x, y, layer.Get(x, y));
                }
                else if (layer.Alpha(x - 1, y) > 0 || layer.Alpha(x + 1, y) > 0 || layer.Alpha(x, y - 1) > 0 || layer.Alpha(x, y + 1) > 0)
                {
                    cell.Set(x, y, Edge);
                }
            }
        }
    }

    private static uint Greatsword(double along, double aside)
    {
        double wide = Math.Abs(aside);
        if (along >= -13 && along < -9.5 && wide <= 1.6)
        {
            return aside < 0 ? 0xFFF6D66E : 0xFFB08A30;
        }

        if (along >= -9.5 && along < 3.5 && wide <= 0.9)
        {
            return ((int)Math.Floor(along / 2) & 1) == 0 ? 0xFF6A3222 : 0xFF3E1C15;
        }

        if (along >= 3.5 && along < 6 && wide <= 4.4)
        {
            return aside < -1 ? 0xFFF6D66E : aside > 1 ? 0xFF855A18 : 0xFFD6A834;
        }

        double half = along > 30 ? 1.7 * (36 - along) / 6 : 1.7;
        return along >= 6 && along <= 36 && wide <= half + 0.1
            ? aside < -0.6 ? 0xFFF4F8F8 : aside > 0.6 ? 0xFF65708A : 0xFFBCC8D6
            : 0u;
    }

    private static uint Wood(double aside) => aside < 0 ? 0xFFA05227 : 0xFF6A301B;

    private static uint Greataxe(double along, double aside)
    {
        double wide = Math.Abs(aside);

        // Two crescent blades, back to back, each broadest at its cutting edge.
        double off = along - 22;
        double reach = 7.2 - (off * off / 18);
        if (wide > 0.9 && wide <= reach && Math.Abs(off) <= 1.8 + (wide * 0.55))
        {
            return wide > reach - 1.5 ? 0xFFE8EEF4 : off < 0 ? 0xFF8C96A6 : 0xFF636A7A;
        }

        if (along >= 18.5 && along <= 25.5 && wide <= 1.5)
        {
            return 0xFF474E61;
        }

        if (along > 25.5 && along <= 31 && wide <= (31 - along) * 0.3)
        {
            return 0xFFBCC8D6;
        }

        if (along >= -15 && along < -12 && wide <= 1.4)
        {
            return 0xFF8C96A6;
        }

        return along >= -12 && along < 25.5 && wide <= 0.9 ? Wood(aside) : 0u;
    }

    private static uint Halberd(double along, double aside)
    {
        double wide = Math.Abs(aside);

        // The axe blade to one side, flaring as it goes out, and a hook curving back from the other.
        if (aside > 0.9 && aside <= 5.8 && along >= 23.5 - (aside * 0.8) && along <= 27.5 + (aside * 0.3))
        {
            return aside > 4.2 ? 0xFFE8EEF4 : along < 25 ? 0xFF636A7A : 0xFF8C96A6;
        }

        if (aside < -0.9 && aside >= -4.6 && along >= 25.5 + (aside * 0.7) && along <= 28 + (aside * 0.35))
        {
            return 0xFFBCC8D6;
        }

        double half = along > 36 ? 1.8 * (42 - along) / 6 : 1.8;
        if (along > 29 && along <= 42 && wide <= half + 0.1)
        {
            return aside < 0 ? 0xFFF4F8F8 : 0xFF8C96A6;
        }

        if (along >= 20 && along <= 29 && wide <= 1.3)
        {
            return 0xFF474E61;
        }

        if (along >= 16.5 && along < 20 && aside > 0.9 && aside <= 3.4 - ((along - 18) * 0.5))
        {
            return aside > 2 ? 0xFF7C1C26 : 0xFFB4303A;
        }

        if (along >= -20 && along < -17 && wide <= (along + 20.5) * 0.5)
        {
            return 0xFF8C96A6;
        }

        return along >= -17 && along < 20 && wide <= 0.9 ? Wood(aside) : 0u;
    }
}

// The shields: a row of pictures each, of the face, the back, then slung on the back as upright as each lean of it.
internal static class Shields
{
    private static readonly uint Edge = 0xFF0F080A;

    // How far forward the top of a slung shield tips, in degrees.
    private static readonly int[] Leans = [0, 18, 50];

    public static void Make()
    {
        foreach ((string name, double half, double height) in new[] { ("Buckler", 4.6, 5.6), ("Kite", 4.8, 9.4), ("Tower", 5.4, 11.4) })
        {
            Image sheet = new(32 * (2 + Leans.Length), 32);
            sheet.Paste(Picture(name, half, height, 1, 0, true), 0, 0);
            sheet.Paste(Picture(name, half, height, 1, 0, false), 32, 0);
            for (int lean = 0; lean < Leans.Length; lean++)
            {
                // Strapped flat to the back it is seen nearly edge on.
                sheet.Paste(Picture(name, half, height, 0.75, Leans[lean], true), 32 * (2 + lean), 0);
            }

            Png.Write($"Assets/Hero/Shield{name}.png", sheet);
        }
    }

    private static Image Picture(string name, double half, double height, double narrowed, int degrees, bool face)
    {
        (double sine, double cosine) = Math.SinCos(degrees * Math.PI / 180);
        Image layer = new(32, 32);
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                (double fromX, double fromY) = (x - 16, y - 16);
                double across = ((cosine * fromX) + (sine * fromY)) / narrowed;
                double down = (cosine * fromY) - (sine * fromX);
                double wide = Width(name, half, height, down);
                if (Math.Abs(across) <= wide)
                {
                    bool rim = Math.Abs(across) > wide - 1.3 || Math.Abs(across) > Width(name, half, height, down - 1.3) || Math.Abs(across) > Width(name, half, height, down + 1.3);
                    layer.Set(x, y, rim ? across < 0 ? 0xFFC8D0DC : 0xFF737C8E : face ? Face(name, across, down) : Back(across, down));
                }
            }
        }

        Image lined = layer.Crop(0, 0, 32, 32);
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                if (layer.Alpha(x, y) == 0 && (layer.Alpha(x - 1, y) > 0 || layer.Alpha(x + 1, y) > 0 || layer.Alpha(x, y - 1) > 0 || layer.Alpha(x, y + 1) > 0))
                {
                    lined.Set(x, y, Edge);
                }
            }
        }

        return lined;
    }

    // Half the breadth of a shield so far below its middle, or less than nothing past either end.
    private static double Width(string name, double half, double height, double down)
    {
        if (Math.Abs(down) > height)
        {
            return -1;
        }

        double part = down / height;
        return name switch
        {
            "Buckler" => half * Math.Sqrt(1 - (part * part)),
            "Kite" => part < -0.65 ? half - ((-0.65 - part) * height * 0.7) : part < 0 ? half : half * (1 - (part * 0.88)),
            _ => Math.Abs(part) > 0.84 ? half - 1.2 : half,
        };
    }

    private static uint Face(string name, double across, double down)
    {
        bool lit = across < 0;
        bool boss = (across * across) + (down * down) <= 3.5;
        switch (name)
        {
            case "Buckler":
                if (boss)
                {
                    return across + down < 0 ? 0xFFE8EEF4 : 0xFF636A7A;
                }

                return ((int)Math.Floor((across + 8) / 2) & 1) == 0 ? lit ? 0xFFB0713A : 0xFF8A4A24 : lit ? 0xFF8A4A24 : 0xFF6A301B;
            case "Kite":
                return Math.Abs(across) <= 0.9 || Math.Abs(down + 2.5) <= 0.9
                    ? lit ? 0xFFF6D66E : 0xFFB08A30
                    : lit ? 0xFFB4303A : 0xFF7C1C26;
            default:
                if (boss)
                {
                    return across + down < 0 ? 0xFFF6D66E : 0xFF855A18;
                }

                return Math.Abs(Math.Abs(down) - 5.5) <= 0.8
                    ? lit ? 0xFF8C96A6 : 0xFF636A7A
                    : lit ? 0xFF3E6EA8 : 0xFF274470;
        }
    }

    // Boards, with the straps the arm goes through.
    private static uint Back(double across, double down)
        => Math.Abs(down) <= 0.8 || Math.Abs(down - 3.5) <= 0.6
            ? 0xFF2E1A12
            : ((int)Math.Floor((across + 8) / 2) & 1) == 0 ? 0xFF6A3A22 : 0xFF552B1B;
}

internal static class Repairs
{
    // Slivers of something else stood out from the left side of the bookshelf.
    public static void Bookshelf(string path)
    {
        Image picture = Png.Read(path);
        foreach ((int top, int bottom) in new[] { (7, 11), (85, 90) })
        {
            for (int y = top; y <= bottom; y++)
            {
                picture.Set(1, y, 0);
                picture.Set(2, y, 0);
            }
        }

        Png.Write(path, picture);
    }

    // The cave's way out was cut from a bigger picture and kept its straight sides, standing on the rock like a
    // pasted card. The rock and greenery beside the frame are broken off unevenly and the whole given an outline.
    public static void CaveExit(string path)
    {
        Image picture = Png.Read(path);
        (int Rows, int Left, int Right)[] edges =
        [
            (1, 5, 5), (1, 4, 4), (26, 3, 3), (3, 2, 3), (3, 3, 2), (4, 2, 3), (3, 1, 2), (4, 2, 1), (4, 3, 2), (4, 2, 3),
            (3, 1, 2), (3, 2, 1), (3, 3, 2), (3, 2, 1), (5, 1, 0),
        ];
        int[] left = [.. edges.SelectMany(edge => Enumerable.Repeat(edge.Left, edge.Rows))];
        int[] right = [.. edges.SelectMany(edge => Enumerable.Repeat(edge.Right, edge.Rows))];
        bool Kept(int x, int y) => y >= 0 && y < left.Length && x >= left[y] && x < picture.Width - right[y];
        for (int y = 0; y < left.Length; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                if (!Kept(x, y))
                {
                    picture.Set(x, y, 0);
                }
                else if (picture.Alpha(x, y) > 0 && (y == 0 || !Kept(x - 1, y) || !Kept(x + 1, y) || !Kept(x, y - 1)))
                {
                    picture.Set(x, y, 0xFF0E0C14);
                }
            }
        }

        // The foot of the way out was left as flat blue strips and, in the middle, nothing at all, which showed as a
        // dark slot under the daylight: daylight is carried down to the floor, and rock is mirrored down so that it
        // does not streak.
        bool Day(uint pixel) => (pixel & 0xFF) > ((pixel >> 16) & 0xFF) + 30;
        for (int y = 63; y < picture.Height; y++)
        {
            for (int x = 2; x < picture.Width - 2; x++)
            {
                if (picture.Alpha(x, y) == 0 || picture.Get(x, y) == 0xFF2E4A62)
                {
                    uint above = picture.Get(x, y - 1);
                    uint mirrored = picture.Get(x, 125 - y);
                    picture.Set(x, y, Day(above) || mirrored >> 24 == 0 || Day(mirrored) ? above : mirrored);
                }
            }
        }

        Png.Write(path, picture);
    }

    // The birch's leaves kept a purple fringe from the keyed background, which takes the color of its outline.
    public static void Fringe(string path)
    {
        Image picture = Png.Read(path);
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                if (picture.Get(x, y) == 0xFF4F0C49)
                {
                    picture.Set(x, y, 0xFF161014);
                }
            }
        }

        Png.Write(path, picture);
    }

    // Flinching, the head is thrown back and its shut eye rose under the fringe of every style of hair: the eye is
    // moved down to where it sits on an upright head, or short of the open mouth of the figure in a dress.
    public static void Wince()
    {
        foreach ((string outfit, int drop, (int X, int Y)[] eye) in new[]
        {
            ("Tunic", 2, new[] { (53, 56), (54, 56) }),
            ("Armor", 2, new[] { (54, 61) }),
            ("Robe", 2, new[] { (56, 57), (55, 56), (56, 56) }),
            ("Dress", 1, new[] { (52, 60), (53, 60) }),
        })
        {
            string path = $"Assets/Hero/Body{outfit}.png";
            Image sheet = Png.Read(path);

            // The flinch is the fourth frame of the sixth row.
            (int left, int top) = (3 * 128, 5 * 96);
            foreach ((int x, int y) in eye)
            {
                uint lid = sheet.Get(left + x, top + y);
                uint under = sheet.Get(left + x, top + y + drop);
                bool drawn = lid >> 24 == 255;
                bool skin = under >> 24 == 254 && ((under >> 16) & 0xFF) / 40 == 1;
                if (drawn && skin)
                {
                    sheet.Set(left + x, top + y + drop, lid);
                    sheet.Set(left + x, top + y, under);
                }
            }

            Png.Write(path, sheet);
        }
    }

    // Three frames of the sprint in a robe showed bare ankles between hem and boot, which flickered as the others did
    // not: the boot is carried up to the hem.
    public static void Ankles()
    {
        string path = "Assets/Hero/BodyRobe.png";
        Image sheet = Png.Read(path);
        foreach ((int frame, int left, int top, int right, int bottom) in new[] { (48, 36, 86, 50, 95), (50, 70, 76, 84, 84), (53, 36, 78, 82, 84) })
        {
            for (int y = top; y < bottom; y++)
            {
                for (int x = left; x < right; x++)
                {
                    (int px, int py) = ((frame % 6 * 128) + x, (frame / 6 * 96) + y);
                    uint pixel = sheet.Get(px, py);
                    if (pixel >> 24 == 254 && ((pixel >> 16) & 0xFF) / 40 == 1)
                    {
                        sheet.Set(px, py, 0xFF5D2F1A);
                    }
                }
            }
        }

        Png.Write(path, sheet);
    }

    // The bat's raised wing ran off the top of its first frame, which left bare colour along the edge.
    public static void WingTip(string path)
    {
        Image sheet = Png.Read(path);
        sheet.Set(8, 0, sheet.Get(7, 0));
        sheet.Set(9, 0, sheet.Get(7, 0));
        Png.Write(path, sheet);
    }

    // The door was cut out of a wall, and kept the plaster and beam ends round its arch, which showed as a pale box
    // wherever it stood. Everything above the arch is cleared and the arch given an unbroken outline.
    public static void Doorway(string path)
    {
        Image door = Png.Read(path);
        int middle = door.Width / 2;
        int[] arch = [2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 3, 3, 3, 4, 4, 5, 6, 7, 9, 11, 11, 11];
        int Top(int x) => arch[Math.Min(Math.Abs(x - middle), arch.Length - 1)];
        for (int x = 0; x < door.Width; x++)
        {
            int top = Top(x);
            int beside = Top(x < middle ? x - 1 : x + 1);
            for (int y = 0; y < Math.Max(top + 1, beside); y++)
            {
                if (y < top)
                {
                    door.Set(x, y, 0);
                }
                else
                {
                    door.Set(x, y, 0xFF180A09);
                }
            }
        }

        for (int y = 59; y < 64; y++)
        {
            door.Set(door.Width - 1, y, door.Get(door.Width - 2, y));
        }

        Png.Write(path, door);
    }

    // The bay behind the tavern door was patched in with a mirrored speckle, spikes hanging from its beam and a seam
    // down its right side. Its plaster and braces are laid afresh, and the seam in the stonework closed.
    public static void TavernBay(string path)
    {
        Image room = Png.Read(path);
        uint[] plaster = [0xFFAE6E50, 0xFFB9734D, 0xFFB9734D, 0xFFBC7E56, 0xFFCF8952];
        double Grain(int x, int y)
        {
            uint hash = unchecked(((uint)x * 374761393u) + ((uint)y * 668265263u));
            hash = unchecked((hash ^ (hash >> 13)) * 1274126177u);
            return ((hash ^ (hash >> 16)) & 1023) / 1024.0;
        }

        double Mottle(int x, int y)
        {
            double across = x / 7.0;
            double down = y / 7.0;
            int left = (int)across;
            int above = (int)down;
            double high = double.Lerp(Grain(left, above), Grain(left + 1, above), across - left);
            double low = double.Lerp(Grain(left, above + 1), Grain(left + 1, above + 1), across - left);
            return double.Lerp(high, low, down - above);
        }

        // The lantern on the post overhangs the bay: its iron and flame are left as they are.
        bool Lantern(int x, int y)
        {
            uint pixel = room.Get(x, y);
            bool unlikePlaster = ((pixel >> 16) & 255) <= 0x8D || ((pixel >> 8) & 255) <= 0x50 || pixel == 0xFFECA856;
            return x >= 80 && y is >= 212 and <= 238 && unlikePlaster;
        }

        for (int y = 184; y < 270; y++)
        {
            for (int x = 7; x < 83; x++)
            {
                if (Lantern(x, y))
                {
                    continue;
                }

                double lamp = Math.Max(0, 1 - (Math.Sqrt(((83 - x) * (83 - x)) + ((232 - y) * (232 - y) / 3.0)) / 22));
                double tone = (Mottle(x, y) * 0.75) + (Grain(x + 101, y + 57) * 0.25) + (lamp * 0.6);
                int index = Math.Clamp((int)((tone - 0.15) / 0.7 * plaster.Length), 0, plaster.Length - 1);
                room.Set(x, y, y == 269 ? 0xFFA25939 : y == 184 ? 0xFF99694F : plaster[index]);
            }
        }

        uint[] timber = [0xFF2F1511, 0xFF6B2A18, 0xFF7A321A, 0xFF7A321A, 0xFF97401C, 0xFF4C2014];
        for (int y = 184; y < 209; y++)
        {
            int start = 7 + (int)Math.Round((208 - y) * 0.68);
            for (int i = 0; i < timber.Length; i++)
            {
                int x = start + i - 2;
                if (x >= 7)
                {
                    room.Set(x, y, timber[i]);
                    room.Set(89 - x, y, timber[i]);
                }
            }
        }

        for (int y = 270; y < 299; y++)
        {
            for (int x = 76; x < 83; x++)
            {
                room.Set(x, y, room.Get(151 - x, y));
            }
        }

        Png.Write(path, room);
    }
}

// Frostfell: the far landscape, ground and growing things under snow, the frost wolf, the Rime Troll and the guide, all
// made from art already here so that they match it, and the snow imp, ice and rotten ledges drawn from scratch.
internal static class Frost
{
    private static readonly uint Line = 0xFF0B1022;

    // Darkest to lightest: what white fur and snow are shaded with.
    private static readonly uint[] Snow = [0xFF0B1022, 0xFF2C3857, 0xFF4F6290, 0xFF7C93BC, 0xFFA9C0E0, 0xFFD3E3F6, 0xFFF4FAFF];

    private static readonly uint[] Glacier = [0xFF081226, 0xFF17314F, 0xFF285679, 0xFF3D7FA3, 0xFF62A9C8, 0xFF94D1E4, 0xFFD6F4FB];

    // A silver without the blue of the snow, so that a wolf stands out from it.
    private static readonly uint[] Silver = [0xFF0B0D14, 0xFF2E2F36, 0xFF4D4F58, 0xFF74767E, 0xFF9FA0A5, 0xFFCBCBCB, 0xFFF2F1EC];

    private static readonly uint[] Slate = [0xFF090B17, 0xFF191E34, 0xFF2B3453, 0xFF404D74, 0xFF5A6A94, 0xFF7C8DB3, 0xFFA6B5D2];

    public static void Make()
    {
        Landscape();
        Ground();
        Growth();
        Wolf();
        Troll();
        Guide();
        Imp();
        Ice();
        Ledge();
    }

    public static (double Hue, double Saturation, double Value) Shade(uint pixel)
    {
        double red = ((pixel >> 16) & 0xFF) / 255.0;
        double green = ((pixel >> 8) & 0xFF) / 255.0;
        double blue = (pixel & 0xFF) / 255.0;
        double most = Math.Max(red, Math.Max(green, blue));
        double spread = most - Math.Min(red, Math.Min(green, blue));
        if (spread <= 0)
        {
            return (0, 0, most);
        }

        double hue = most == red ? (green - blue) / spread : most == green ? 2 + ((blue - red) / spread) : 4 + ((red - green) / spread);
        return (((hue / 6) + 1) % 1, spread / most, most);
    }

    // The step of a ramp that stands for a brightness.
    public static uint Step(uint[] ramp, double value)
        => ramp[value < 0.12 ? 0 : value < 0.24 ? 1 : value < 0.38 ? 2 : value < 0.5 ? 3 : value < 0.62 ? 4 : value < 0.76 ? 5 : 6];

    public static Image Repaint(Image source, Func<int, int, uint, uint> paint)
    {
        Image result = new(source.Width, source.Height);
        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                if (source.Alpha(x, y) != 0)
                {
                    result.Set(x, y, (source.Get(x, y) & 0xFF000000) | (paint(x, y, source.Get(x, y)) & 0x00FFFFFF));
                }
            }
        }

        return result;
    }

    // Snow lying on whatever faces the sky: the first pixels under each upper edge, inside any dark outline. Only
    // within one frame, so that a sheet's rows do not take each other for sky.
    private static void Cap(Image picture, int depth, int cell = 0)
    {
        Image before = picture.Crop(0, 0, picture.Width, picture.Height);
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                if (before.Alpha(x, y) == 0 || (before.Alpha(x, y - 1) != 0 && (cell == 0 || y % cell != 0)))
                {
                    continue;
                }

                int at = y;
                if (Shade(before.Get(x, at)).Value < 0.14)
                {
                    at++;
                }

                for (int down = 0; down < depth && before.Alpha(x, at + down) != 0 && Shade(before.Get(x, at + down)).Value >= 0.14; down++)
                {
                    picture.Set(x, at + down, down < depth - 1 ? Snow[6] : Snow[4]);
                }
            }
        }
    }

    private static void Landscape()
    {
        // Each ridge of the mountains is one flat color, so a cap is the top of each color band, deeper at its peaks.
        Image mountains = Png.Read("Assets/Backgrounds/Mountains.png");
        Image snowy = Repaint(mountains, (_, _, pixel) => Mix(pixel, 0xFFB9C6DC, 0.22));
        for (int x = 0; x < mountains.Width; x++)
        {
            for (int y = 0; y < mountains.Height; y++)
            {
                if (mountains.Alpha(x, y) == 0 || (mountains.Alpha(x, y - 1) != 0 && mountains.Get(x, y - 1) == mountains.Get(x, y)))
                {
                    continue;
                }

                // Ragged by a fixed pattern, so that the snow line does not run dead level under the crest.
                int depth = 5 + ((x * 7 / 11) % 4) + ((x / 3) % 3);
                for (int down = 0; down < depth && y + down < mountains.Height && mountains.Get(x, y + down) == mountains.Get(x, y); down++)
                {
                    snowy.Set(x, y + down, Mix(snowy.Get(x, y + down), 0xFFFFFFFF, down < depth - 2 ? 0.7 : 0.4));
                }
            }
        }

        Png.Write("Assets/Backgrounds/SnowMountains.png", snowy);

        Image far = Png.Read("Assets/Backgrounds/ForestFar.png");
        Image paled = Repaint(far, (x, y, _) => far.Alpha(x, y - 1) == 0 || far.Alpha(x, y - 2) == 0 ? 0xFFC9D7E8 : 0xFF6F85A6);
        Png.Write("Assets/Backgrounds/SnowForestFar.png", paled);

        Image near = Png.Read("Assets/Backgrounds/ForestNear.png");
        Png.Write("Assets/Backgrounds/SnowForestNear.png", Repaint(near, (_, _, pixel) => Frosted(pixel)));
    }

    // Green leaves and needles with snow on their lit sides; what is not green only turns cold.
    private static uint Frosted(uint pixel, double from = 0.17)
    {
        (double hue, double saturation, double value) = Shade(pixel);
        if (hue > from && hue < 0.52 && saturation > 0.2)
        {
            return value > 0.5 ? Snow[6] : value > 0.42 ? Snow[5] : value > 0.34 ? Snow[3] : value > 0.22 ? 0xFF2F4A66 : value > 0.14 ? 0xFF203452 : 0xFF121E36;
        }

        return Mix(pixel, 0xFF6F7FA8, value > 0.12 ? 0.3 : 0);
    }

    public static uint Mix(uint from, uint to, double share)
    {
        uint Channel(int shift) => (uint)Math.Round((((from >> shift) & 0xFF) * (1 - share)) + (((to >> shift) & 0xFF) * share)) << shift;
        return 0xFF000000 | Channel(16) | Channel(8) | Channel(0);
    }

    // The same atlas as the grass, with snow for turf and the soil beneath frozen hard.
    private static void Ground()
    {
        Image turf = Png.Read("Assets/Terrain/Terrain.png");
        Image frozen = Repaint(turf, (_, y, pixel) =>
        {
            (double hue, double saturation, double value) = Shade(pixel);
            if (y < 32 && hue is > 0.17 and < 0.5 && saturation > 0.3)
            {
                return value > 0.8 ? Snow[6] : value > 0.62 ? Snow[5] : value > 0.45 ? Snow[4] : Snow[3];
            }

            // The planks stay wood, a little bleached.
            if (y >= 128)
            {
                return Mix(pixel, 0xFF8C9AB8, value > 0.14 ? 0.22 : 0);
            }

            return value < 0.07 ? Line : Mix(pixel, value > 0.3 ? 0xFF9FB4D8 : 0xFF2A3050, y < 32 && value > 0.3 ? 0.7 : 0.55);
        });

        // Snow lies along the tops of the planks.
        for (int x = 0; x < 96; x++)
        {
            for (int y = 128; y < 160; y++)
            {
                if (frozen.Alpha(x, y) != 0)
                {
                    for (int down = 1; down <= 3; down++)
                    {
                        frozen.Set(x, y + down, down < 3 ? Snow[6] : Snow[4]);
                    }

                    break;
                }
            }
        }

        Png.Write("Assets/Terrain/Snow.png", frozen);
    }

    private static void Growth()
    {
        Image pine = Repaint(Png.Read("Assets/Props/Pine.png"), (_, _, pixel) => Frosted(pixel));
        Png.Write("Assets/Props/SnowPine.png", pine);
        foreach ((string from, string to) in new[] { ("Bush", "SnowBush"), ("TallGrass", "SnowGrass") })
        {
            // Dry blades are yellower than leaves, so they count from nearer yellow.
            Image picture = Repaint(Png.Read($"Assets/Props/{from}.png"), (_, _, pixel) => Frosted(pixel, 0.09));
            Cap(picture, 2);
            Png.Write($"Assets/Props/{to}.png", picture);
        }

        foreach ((string from, string to, int depth) in new[] { ("DeadTree", "SnowDeadTree", 2), ("Rock", "SnowRock", 4), ("RockPile", "SnowRockPile", 4), ("Signpost", "SnowSignpost", 3) })
        {
            // Moss freezes over; wood and stone only turn cold.
            Image picture = Repaint(Png.Read($"Assets/Props/{from}.png"), (_, _, pixel) =>
            {
                (double hue, double saturation, double value) = Shade(pixel);
                return hue is > 0.13 and < 0.45 && saturation > 0.3 && value > 0.14 ? Step(Snow, value * 0.85) : Mix(pixel, 0xFF7482A6, value > 0.14 ? 0.28 : 0);
            });
            Cap(picture, depth);
            Png.Write($"Assets/Props/{to}.png", picture);
        }

        // Frostbloom is redleaf's shape in the colors of snow.
        Image leaf = Png.Read("Assets/Props/Redleaf.png");
        Png.Write("Assets/Props/Frostbloom.png", Repaint(leaf, (_, _, pixel) =>
        {
            (double hue, double saturation, double value) = Shade(pixel);
            return value < 0.12 ? Line
                : hue is > 0.17 and < 0.5 ? Step(Slate, value)
                : value > 0.75 ? Snow[6] : value > 0.55 ? Snow[5] : value > 0.4 ? Snow[4] : Glacier[3];
        }));
    }

    // The dire wolf with its saddle taken off and its coat turned silver. Rows are standing, walking, leaping, being
    // hurt then dying, and running.
    private static void Wolf()
    {
        Image mount = Png.Read("Assets/Mounts/Wolf.png");
        Image bare = new(mount.Width, mount.Height);
        for (int row = 0; row < 4; row++)
        {
            for (int column = 0; column < 6; column++)
            {
                bare.Paste(Unsaddle(mount.Crop(column * 128, row * 96, 128, 96)), column * 128, row * 96);
            }
        }

        Image white = Repaint(bare, (_, _, pixel) =>
        {
            (double hue, double saturation, double value) = Shade(pixel);

            // A fur a good deal paler than the mount's, still shaded.
            return value < 0.12 ? Line : Step(Silver, Math.Min((value * 1.1) + 0.02, 0.99));
        });
        Image Frame(int column, int row) => white.Crop(column * 128, row * 96, 128, 96);
        Image sheet = new(128 * 6, 96 * 5);
        foreach ((int row, int source) in new[] { (0, 0), (1, 1), (2, 3), (4, 2) })
        {
            sheet.Paste(white.Crop(0, source * 96, 128 * 6, 96), 0, row * 96);
        }

        // Hurt it flinches back into its crouch; dying it sinks flat and the snow takes it.
        Image Shift(Image cell, int dx)
        {
            Image moved = new(128, 96);
            for (int y = 0; y < 96; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    if (x - dx is >= 0 and < 128 && cell.Alpha(x - dx, y) != 0)
                    {
                        moved.Set(x, y, cell.Get(x - dx, y));
                    }
                }
            }

            return moved;
        }

        Image[] fall = [Shift(Frame(4, 3), -3), Frame(0, 3), Shift(Frame(4, 3), -4), Shift(Frame(0, 3), -2), Slump(Shift(Frame(0, 3), -3), 5), Slump(Shift(Frame(0, 3), -3), 11)];
        for (int column = 0; column < 6; column++)
        {
            sheet.Paste(fall[column], column * 128, 3 * 96);
        }

        Png.Write("Assets/Enemies/FrostWolf.png", sheet);
    }

    // Takes rows out of a figure, evenly, and lets what is above them down: a body settling.
    private static Image Slump(Image cell, int rows)
    {
        int top = Enumerable.Range(0, cell.Height).First(y => Enumerable.Range(0, cell.Width).Any(x => cell.Alpha(x, y) != 0));
        int tall = cell.Height - top;
        HashSet<int> gone = [.. Enumerable.Range(0, rows).Select(i => top + 2 + (i * (tall - 4) / rows))];
        Image result = new(cell.Width, cell.Height);
        int at = cell.Height - 1;
        for (int y = cell.Height - 1; y >= top; y--)
        {
            if (!gone.Contains(y))
            {
                for (int x = 0; x < cell.Width; x++)
                {
                    result.Set(x, at, cell.Get(x, y));
                }

                at--;
            }
        }

        return result;
    }

    // The saddle, its cloth and the straps are the only strong purple. What stood above the line of the back goes, and
    // the rest is covered with fur taken from the haunch, laid along that line so that its grain runs on.
    private static Image Unsaddle(Image cell)
    {
        bool Purple(int x, int y)
        {
            if (cell.Alpha(x, y) == 0)
            {
                return false;
            }

            (double hue, double saturation, double value) = Shade(cell.Get(x, y));
            return hue is > 0.74 and < 0.93 && saturation > 0.3 && value is > 0.18 and < 0.66;
        }

        List<(int X, int Y)> found = [.. from y in Enumerable.Range(0, 96) from x in Enumerable.Range(0, 128) where Purple(x, y) select (x, y)];
        if (found.Count < 20)
        {
            return cell;
        }

        // Strays aside: the saddle is what lies near the middle of the purple.
        int middleX = found.Select(p => p.X).Order().ElementAt(found.Count / 2);
        int middleY = found.Select(p => p.Y).Order().ElementAt(found.Count / 2);
        List<(int X, int Y)> saddle = [.. found.Where(p => Math.Abs(p.X - middleX) <= 12 && Math.Abs(p.Y - middleY) <= 13)];
        HashSet<(int X, int Y)> covered = [.. from p in saddle from dx in Enumerable.Range(-3, 7) from dy in Enumerable.Range(-3, 7) select (p.X + dx, p.Y + dy)];
        int left = covered.Min(p => p.X);
        int right = covered.Max(p => p.X);

        int Top(int x)
        {
            int y = 0;
            while (y < 95 && cell.Alpha(x, y) == 0)
            {
                y++;
            }

            return y;
        }

        int Bounce(int value, int span) => span - Math.Abs((value % (2 * span)) - span);

        int leftTop = Top(left - 1);
        int rightTop = Top(right + 1);
        Image result = cell.Crop(0, 0, 128, 96);
        for (int x = left; x <= right; x++)
        {
            double along = (x - left + 1.0) / (right - left + 2);

            // Slightly sunk in the middle, and tufted, so that the line of the back is fur and not a rule.
            int back = (int)Math.Round(leftTop + ((rightTop - leftTop) * along) + (Math.Sin(along * Math.PI) * 1.5));
            back += (x % 5) switch { 0 => -1, 3 => 1, _ => 0 };
            for (int y = 0; y < 96; y++)
            {
                if (y < back)
                {
                    if (y < middleY)
                    {
                        result.Set(x, y, 0);
                    }

                    continue;
                }

                bool gap = y < middleY && y < Top(x);
                if (!covered.Contains((x, y)) && !gap)
                {
                    continue;
                }

                // The silhouette under the saddle, the belly's edge, stays as it was.
                if (cell.Alpha(x, y) == 0 && !gap)
                {
                    continue;
                }

                // The column sampled drifts with depth, so that the fur lies aslant and does not streak.
                int from = left - 1 - Bounce(x - left + ((y - back) * 3 / 4), 7);
                int sample = Math.Min(Top(from) + 2 + Bounce(y - back, 11), 95);
                // Pale highlights are left out, which repeated across the back would stripe it.
                uint fur = cell.Alpha(from, sample) != 0 && !Purple(from, sample) && Shade(cell.Get(from, sample)).Value is > 0.12 and < 0.6
                    ? cell.Get(from, sample)
                    : 0xFF574754;
                result.Set(x, y, y == back ? 0xFF110316 : fur);
            }
        }

        // The straps across the chest and belly take the color of the fur beside them.
        foreach ((int x, int y) in found.Where(p => (p.X < left || p.X > right) && p.Y > middleY - 6))
        {
            List<uint> beside =
            [
                .. from dy in Enumerable.Range(-3, 7)
                   from dx in Enumerable.Range(-3, 7)
                   where cell.Alpha(x + dx, y + dy) != 0 && !Purple(x + dx, y + dy) && Shade(cell.Get(x + dx, y + dy)).Value > 0.2
                   select cell.Get(x + dx, y + dy),
            ];
            if (beside.Count > 0)
            {
                result.Set(x, y, beside.OrderBy(c => Shade(c).Value).ElementAt(beside.Count / 2));
            }
        }

        return result;
    }

    // The brute grown white in the cold: snow-pale skin, leathers stiff with blue frost, and its bone and iron turned to ice.
    private static void Troll()
    {
        Image brute = Png.Read("Assets/Enemies/Brute.png");
        Png.Write("Assets/Enemies/Troll.png", Repaint(brute, (_, _, pixel) =>
        {
            (double hue, double saturation, double value) = Shade(pixel);
            return value < 0.1 ? Line
                : hue is > 0.105 and < 0.2 && saturation > 0.43 ? Step(Snow, Math.Min(value + 0.24, 0.99))
                : hue is > 0.06 and < 0.2 && value > 0.62 ? Step(Glacier, Math.Min(value + 0.16, 0.99))
                : Step(Glacier, value * 0.9);
        }));
    }

    // The miner in furs: a blue coat, a white beard and a white fur cap, the lantern still alight.
    private static void Guide()
    {
        Image miner = Png.Read("Assets/Characters/Miner.png");
        int head = Enumerable.Range(0, miner.Height).First(y => Enumerable.Range(0, 64).Any(x => miner.Alpha(x, y) != 0));
        Png.Write("Assets/Characters/Guide.png", Repaint(miner, (x, y, pixel) =>
        {
            (double hue, double saturation, double value) = Shade(pixel);
            if (value < 0.1)
            {
                return pixel;
            }

            // Skin and the lantern's light are the brightest warm things on them.
            if (value > 0.85 && saturation > 0.55)
            {
                return pixel;
            }

            if (y < head + 7 && saturation > 0.4)
            {
                return Step(Snow, Math.Min(value + 0.3, 0.99));
            }

            if (hue is > 0.07 and < 0.13 && saturation is > 0.3 and < 0.55 && value > 0.72 && y < head + 18)
            {
                return Step(Snow, Math.Min(value + 0.08, 0.99));
            }

            return y < head + 17 && saturation < 0.6 && value > 0.72 ? pixel : Step(Glacier, value);
        }));
    }

    // A round little thing of hoarfrost with two horns of ice. Rows are standing, scuttling, throwing, and being hurt
    // then melting to a heap.
    private static void Imp()
    {
        Image sheet = new(48 * 6, 48 * 4);
        int[] breath = [0, 0, 0, 1, 1, 1];
        for (int column = 0; column < 6; column++)
        {
            sheet.Paste(Sprite(0, breath[column], 0, 0, 0, (7, -5), false, false), column * 48, 0);
            int stride = column switch { 0 => 3, 1 => 2, 2 => 0, 3 => -3, 4 => -2, _ => 0 };
            sheet.Paste(Sprite(1, column is 1 or 4 ? -1 : 0, stride, column is 2 ? 2 : 0, column is 5 ? 2 : 0, (7, -5), false, false), column * 48, 48);
        }

        // Drawing back, drawing further, at the top of the swing, letting fly, following through, settling.
        ((int X, int Y) Hand, int Lean, bool Ball, int Crouch)[] throwing =
        [
            ((-9, -14), -1, true, 1), ((-11, -19), -2, true, 2), ((-8, -25), -2, true, 1), ((11, -17), 2, false, 0), ((12, -8), 2, false, 1), ((8, -9), 0, false, 0),
        ];
        for (int column = 0; column < 6; column++)
        {
            ((int X, int Y) hand, int lean, bool ball, int crouch) = throwing[column];
            sheet.Paste(Sprite(2, crouch, 0, 0, 0, hand, ball, false, lean), column * 48, 96);
        }

        sheet.Paste(Sprite(3, 1, 0, 0, 0, (-8, -12), false, true, -2), 0, 144);
        sheet.Paste(Sprite(3, 3, 0, 0, 0, (-9, -8), false, true, -3), 48, 144);
        for (int column = 2; column < 6; column++)
        {
            sheet.Paste(Heap(column - 2), column * 48, 144);
        }

        Png.Write("Assets/Enemies/Imp.png", sheet);
    }

    private static Image Sprite(int row, int sink, int stride, int leftUp, int rightUp, (int X, int Y) hand, bool ball, bool shut, int lean = 0)
    {
        Image cell = new(48, 48);
        int centre = 24;

        // The far foot and a stub of tail behind the body, the near foot in front of it.
        Blob(cell, centre - 5 - stride, 44 - leftUp, 4, 3, Glacier[1], Glacier[2]);
        Blob(cell, centre - 10 + lean, 36 + sink, 3, 3, Glacier[3], Glacier[4]);
        Blob(cell, centre + lean, 33 + sink, 9, 10 - (sink / 2), Glacier[3], Glacier[4]);
        Blob(cell, centre + 3 + lean, 35 + sink, 5, 6 - (sink / 2), Snow[4], Snow[5]);
        Blob(cell, centre + 4 + stride, 44 - rightUp, 4, 3, Glacier[2], Glacier[3]);

        // The head, with horns of ice behind it and a ruff of fur at the back.
        int headX = centre + 1 + lean;
        int headY = 21 + sink;
        Horn(cell, headX - 7, headY - 5, -1);
        Horn(cell, headX + 4, headY - 7, 1);
        Tuft(cell, headX - 9, headY - 1);
        Tuft(cell, headX - 8, headY + 4);
        Blob(cell, headX, headY, 9, 8, Glacier[4], Glacier[5]);
        foreach (int x in new[] { headX + 1, headX + 6 })
        {
            if (shut)
            {
                cell.Set(x, headY, Line);
                cell.Set(x + 1, headY, Line);
            }
            else
            {
                for (int y = -1; y <= 1; y++)
                {
                    cell.Set(x, headY + y, Line);
                    cell.Set(x + 1, headY + y, Line);
                }

                cell.Set(x, headY - 1, Snow[6]);
                cell.Set(x - 1, headY - 3, Glacier[1]);
                cell.Set(x, headY - 3, Glacier[1]);
                cell.Set(x + 1, headY - 2, Glacier[1]);
            }
        }

        // A little grin with one fang, wide open as it throws.
        for (int x = headX + 2; x <= headX + 7; x++)
        {
            cell.Set(x, headY + 4, Line);
        }

        cell.Set(headX + 6, headY + 5, Snow[6]);
        if (row == 2)
        {
            cell.Set(headX + 3, headY + 5, Line);
            cell.Set(headX + 4, headY + 5, Line);
            cell.Set(headX + 5, headY + 5, Line);
        }

        // The throwing arm, from the shoulder to wherever the hand is.
        (int X, int Y) shoulder = (centre + lean + (hand.X < 0 ? -5 : 1), 31 + sink);
        (int X, int Y) end = (centre + lean + hand.X, 40 + hand.Y + sink);
        Image arm = new(48, 48);
        for (int i = 0; i <= 12; i++)
        {
            int x = (int)Math.Round(shoulder.X + ((end.X - shoulder.X) * i / 12.0));
            int y = (int)Math.Round(shoulder.Y + ((end.Y - shoulder.Y) * i / 12.0));
            Dot(arm, x, y, 3, Glacier[4]);
        }

        Dot(arm, end.X, end.Y, 4, Glacier[5]);
        Drop(cell, arm);
        if (ball)
        {
            Blob(cell, end.X + 1, end.Y - 3, 4, 4, Snow[5], Snow[6]);
        }

        return cell;
    }

    private static void Tuft(Image cell, int x, int y)
    {
        Image tuft = new(cell.Width, cell.Height);
        foreach ((int dx, int dy) in new[] { (0, 0), (1, 0), (2, 0), (1, 1), (2, 1), (2, -1) })
        {
            tuft.Set(x + dx, y + dy, Glacier[3]);
        }

        Drop(cell, tuft);
    }

    private static Image Heap(int stage)
    {
        Image cell = new(48, 48);
        int wide = 11 + (stage * 2);
        int high = 9 - (stage * 2);
        Blob(cell, 24, 47 - high, wide, high, stage < 2 ? Glacier[4] : Snow[4], stage < 2 ? Glacier[5] : Snow[5]);
        if (stage < 2)
        {
            Horn(cell, 17 - stage, 47 - (high * 2) + 2, -1);
            Horn(cell, 28 + stage, 47 - (high * 2) + 2, 1);
        }

        // Nothing below the ground.
        return cell;
    }

    private static void Horn(Image cell, int x, int y, int way)
    {
        Image horn = new(48, 48);
        for (int i = 0; i < 6; i++)
        {
            int across = x + (way * (i / 2));
            for (int w = 0; w < 3 - (i / 2); w++)
            {
                horn.Set(across + w, y - i, i > 3 ? Glacier[6] : Glacier[4]);
            }
        }

        Drop(cell, horn);
    }

    private static void Dot(Image layer, int x, int y, int size, uint color)
    {
        for (int dy = 0; dy < size; dy++)
        {
            for (int dx = 0; dx < size; dx++)
            {
                int px = x - (size / 2) + dx;
                int py = y - (size / 2) + dy;
                if (px >= 1 && py >= 1 && px < layer.Width - 1 && py < layer.Height - 1)
                {
                    layer.Set(px, py, color);
                }
            }
        }
    }

    // A rounded shape lit from above and ahead, outlined, laid over what is there.
    private static void Blob(Image cell, int middleX, int middleY, int radiusX, int radiusY, uint body, uint light)
    {
        Image layer = new(cell.Width, cell.Height);
        for (int y = -radiusY; y <= radiusY; y++)
        {
            for (int x = -radiusX; x <= radiusX; x++)
            {
                double across = x / (radiusX + 0.35);
                double down = y / (radiusY + 0.35);
                int px = middleX + x;
                int py = middleY + y;
                if ((across * across) + (down * down) > 1 || px < 1 || py < 1 || px >= cell.Width - 1 || py >= cell.Height)
                {
                    continue;
                }

                bool lit = ((across - 0.3) * (across - 0.3)) + ((down + 0.35) * (down + 0.35)) < 0.36;
                bool dim = down > 0.5 || across < -0.72;
                layer.Set(px, py, lit ? light : dim ? Mix(body, Snow[2], 0.45) : body);
            }
        }

        Drop(cell, layer);
    }

    private static void Drop(Image target, Image layer)
    {
        for (int y = 0; y < target.Height; y++)
        {
            for (int x = 0; x < target.Width; x++)
            {
                if (layer.Alpha(x, y) != 0)
                {
                    target.Set(x, y, layer.Get(x, y));
                }
                else if (layer.Alpha(x - 1, y) != 0 || layer.Alpha(x + 1, y) != 0 || layer.Alpha(x, y - 1) != 0 || layer.Alpha(x, y + 1) != 0)
                {
                    target.Set(x, y, Line);
                }
            }
        }
    }

    // A strip of ice that repeats every 32 pixels, to lie over the top of the snow.
    private static void Ice()
    {
        Image strip = new(32, 8);
        for (int x = 0; x < 32; x++)
        {
            strip.Set(x, 0, 0xFF2E5A86);
            strip.Set(x, 1, (x % 32) is >= 3 and <= 9 or >= 22 and <= 24 ? 0xFFF4FDFF : 0xFFBDE9F6);
            for (int y = 2; y < 7; y++)
            {
                // Glints running aslant through it.
                bool glint = (x + (y * 2)) % 32 is 14 or 15 || ((x + (y * 2)) % 32 == 27 && y < 5);
                strip.Set(x, y, glint ? 0xFFD8F6FC : y < 4 ? 0xFF79C2DC : 0xFF4E96BE);
            }

            strip.Set(x, 7, 0xFF2E5A86);
        }

        Png.Write("Assets/Terrain/Ice.png", strip);
    }

    // A rotten ledge, 64 by 20: sound, and cracked through. Its walking surface is two pixels down.
    private static void Ledge()
    {
        Image sheet = new(64 * 2, 20);
        for (int frame = 0; frame < 2; frame++)
        {
            Image layer = new(64, 20);
            int[] hang = [0, 1, 4, 7, 3, 1, 0, 0, 2, 5, 2, 0, 0, 1, 6, 9, 4, 1, 0, 0, 3, 1, 0, 0, 1, 4, 6, 2, 0, 0, 2, 3];
            for (int x = 1; x < 63; x++)
            {
                int under = 9 + hang[x % 32];
                for (int y = 1; y < under && y < 19; y++)
                {
                    // Rounded at its two ends.
                    if ((x is 1 or 62) && (y is 1 or > 7))
                    {
                        continue;
                    }

                    uint color = y < 3 ? Snow[6] : y == 3 ? Snow[4] : y < 6 ? Glacier[5] : y < 8 ? Glacier[4] : Glacier[3];
                    if (y is >= 4 and <= 6 && (x + y) % 17 is 0 or 1)
                    {
                        color = Glacier[6];
                    }

                    layer.Set(x, y, color);
                }
            }

            Image cell = new(64, 20);
            Drop(cell, layer);
            if (frame == 1)
            {
                foreach ((int X, int Y, int Way) crack in new[] { (14, 1, 1), (33, 1, -1), (49, 1, 1) })
                {
                    int x = crack.X;
                    for (int y = crack.Y; y < 10; y++)
                    {
                        cell.Set(x, y, Glacier[1]);
                        if (y % 3 == 1)
                        {
                            x += crack.Way;
                            cell.Set(x, y, Glacier[1]);
                        }
                        else if (y % 4 == 3)
                        {
                            x -= crack.Way;
                        }
                    }
                }
            }

            sheet.Paste(cell, frame * 64, 0);
        }

        Png.Write("Assets/Props/Ledge.png", sheet);
    }
}

// The Mirefen: the mountains, forests, ground and growing things gone to marsh, and the drowned (the skeleton gone
// green and hung with weed) and Sedge (Gran under a reed hat) made from art already here, and the toads, reeds, bog,
// marsh gas and the newer icons drawn from scratch.
internal static class Fen
{
    private static readonly uint Line = 0xFF0C100B;

    // Darkest to lightest: moss, leaves and the toads' hides.
    private static readonly uint[] Moss = [0xFF0C100B, 0xFF1C2616, 0xFF2D3C1E, 0xFF435527, 0xFF5E7032, 0xFF808F40, 0xFFADB65C];

    // Peat and rotting wood.
    private static readonly uint[] Peat = [0xFF0C0A09, 0xFF191410, 0xFF271F17, 0xFF372C1F, 0xFF4A3D2A, 0xFF645439, 0xFF857253];

    // The pale of what has been long under water.
    private static readonly uint[] Pallid = [0xFF08100F, 0xFF182624, 0xFF2C423C, 0xFF486357, 0xFF6A8873, 0xFF93AE91, 0xFFC0D2B2];

    public static void Make()
    {
        Ground();
        Growth();
        Landscape();
        Bog();
        Gas();
        Toads.Make("Assets/Enemies/Toad.png", 192, 64, Toads.Mire);
        Toads.Make("Assets/Enemies/Gulper.png", 320, 128, Toads.Gulper);
        Drowned();
        Sedge();
        Icons("Assets/Items/Icons.png");
    }

    private static void Landscape()
    {
        Image mountains = Png.Read("Assets/Backgrounds/Mountains.png");
        Png.Write("Assets/Backgrounds/FenMountains.png", Frost.Repaint(mountains, (_, _, pixel) => Frost.Mix(pixel, 0xFF6C7A5A, 0.55)));

        // The far trees stand low, so that more of the murk behind them shows.
        Image far = Png.Read("Assets/Backgrounds/ForestFar.png");
        Image low = new(far.Width, far.Height);
        for (int y = 40; y < far.Height; y++)
        {
            for (int x = 0; x < far.Width; x++)
            {
                if (far.Alpha(x, y - 40) != 0)
                {
                    low.Set(x, y, Frost.Mix(far.Get(x, y - 40), 0xFF56604A, 0.6));
                }
            }
        }

        Png.Write("Assets/Backgrounds/FenForestFar.png", low);
        Png.Write("Assets/Backgrounds/FenForestNear.png", Drowning());
    }

    // The nearer wood is long dead: bare trunks hung with moss stand out of a bank of scrub and reed, with mist lying
    // among them. It meets itself at the sides.
    private static Image Drowning()
    {
        Image near = Png.Read("Assets/Backgrounds/ForestNear.png");
        Image tree = Png.Read("Assets/Props/FenDeadTree.png");
        Image reeds = Png.Read("Assets/Props/Reeds.png");
        Image scene = new(near.Width, near.Height);
        void Stand(Image picture, int left, int foot, bool turned, uint dark, uint light)
        {
            for (int y = 0; y < picture.Height; y++)
            {
                for (int x = 0; x < picture.Width; x++)
                {
                    int sx = turned ? picture.Width - 1 - x : x;
                    int py = foot - picture.Height + y;
                    if (picture.Alpha(sx, y) != 0 && py >= 0 && py < scene.Height)
                    {
                        scene.Set((left + x + scene.Width) % scene.Width, py, Frost.Shade(picture.Get(sx, y)).Value > 0.3 ? light : dark);
                    }
                }
            }
        }

        // Those further back are paler.
        foreach ((int x, int foot, bool turned) in new[] { (60, 126, true), (250, 116, false), (430, 130, false), (610, 118, true), (790, 128, false), (930, 114, true) })
        {
            Stand(tree, x, foot, turned, 0xFF3C4A3A, 0xFF465542);
        }

        Mist(scene, 88, 124);
        foreach ((int x, int foot, bool turned) in new[] { (-30, 140, false), (150, 150, true), (345, 134, true), (520, 148, false), (700, 138, false), (860, 152, true) })
        {
            Stand(tree, x, foot, turned, 0xFF232E24, 0xFF2E3A2B);
        }

        // The scrub is the foot of the green wood, drawn up to where it shows over the ground, with a ragged top.
        for (int x = 0; x < near.Width; x++)
        {
            int top = 130 + (int)Math.Round((4 * Math.Sin(x * Math.Tau * 23 / near.Width)) + (2 * Math.Sin(x * Math.Tau * 71 / near.Width)));
            for (int y = top; y < near.Height; y++)
            {
                int from = Math.Min(y + 40, near.Height - 1 - ((near.Height - 1 - y) % 24));
                double value = Frost.Shade(near.Get(x, from)).Value;
                scene.Set(x, y, value > 0.36 ? 0xFF34432C : value > 0.24 ? 0xFF27342A : 0xFF1B2620);
            }
        }

        for (int i = 0; i < 17; i++)
        {
            Stand(reeds, (i * 61) + ((i * i * 7) % 23), 148 + ((i * 5) % 14), i % 2 == 0, 0xFF1B2620, 0xFF3F4E2E);
        }

        return scene;
    }

    // Thin bands of mist, which thicken what lies behind them and show faintly where nothing does.
    private static void Mist(Image scene, int top, int bottom)
    {
        for (int y = top; y < bottom; y++)
        {
            for (int x = 0; x < scene.Width; x++)
            {
                double drift = Math.Sin(x * Math.Tau * 3 / scene.Width) * 5;
                double band = Math.Sin((y + drift) / 4.0);
                if (band < 0.55)
                {
                    continue;
                }

                scene.Set(x, y, scene.Alpha(x, y) != 0 ? Frost.Mix(scene.Get(x, y), 0xFF9AAB8C, 0.35) : 0x389AAB8Cu);
            }
        }
    }

    // The same atlas as the grass, with moss for turf over black peat.
    private static void Ground()
    {
        Image turf = Png.Read("Assets/Terrain/Terrain.png");
        Png.Write("Assets/Terrain/Mire.png", Frost.Repaint(turf, (_, y, pixel) =>
        {
            (double hue, double saturation, double value) = Frost.Shade(pixel);
            if (y < 32 && hue is > 0.17 and < 0.5 && saturation > 0.3)
            {
                return value > 0.8 ? Moss[6] : value > 0.62 ? Moss[5] : value > 0.45 ? Moss[4] : Moss[3];
            }

            // The planks of the walkways have greened.
            if (y >= 128)
            {
                return Frost.Mix(pixel, 0xFF4D5A38, value > 0.14 ? 0.4 : 0);
            }

            return value < 0.07 ? Line : Frost.Mix(pixel, 0xFF12150E, 0.38);
        }));
    }

    private static void Growth()
    {
        foreach ((string from, string to) in new[] { ("DeadTree", "FenDeadTree"), ("Rock", "FenRock"), ("RockPile", "FenRockPile"), ("Signpost", "FenSignpost") })
        {
            Image picture = Frost.Repaint(Png.Read($"Assets/Props/{from}.png"), (_, _, pixel) =>
            {
                (double _, double _, double value) = Frost.Shade(pixel);
                return value < 0.1 ? Line : Frost.Mix(pixel, 0xFF3B4430, 0.42);
            });
            Hang(picture);
            Png.Write($"Assets/Props/{to}.png", picture);
        }

        foreach ((string from, string to) in new[] { ("Bush", "FenBush"), ("TallGrass", "FenGrass") })
        {
            Png.Write($"Assets/Props/{to}.png", Frost.Repaint(Png.Read($"Assets/Props/{from}.png"), (_, _, pixel) =>
            {
                (double _, double _, double value) = Frost.Shade(pixel);
                return value < 0.12 ? Line : Frost.Mix(Frost.Step(Moss, value), pixel, 0.25);
            }));
        }

        // Mirebloom is moonflower's shape gone the sickly yellow of a will-o'-the-wisp.
        Png.Write("Assets/Props/Mirebloom.png", Frost.Repaint(Png.Read("Assets/Props/Moonflower.png"), (_, _, pixel) =>
        {
            (double hue, double _, double value) = Frost.Shade(pixel);
            return value < 0.12 ? Line
                : hue is > 0.17 and < 0.45 ? Frost.Step(Moss, value)
                : value > 0.95 ? 0xFFFFF29A : value > 0.7 ? 0xFFE6C830 : value > 0.5 ? 0xFFB4901C : 0xFF745812;
        }));

        Reeds();
    }

    // Moss trails from the undersides of whatever has stood here long.
    private static void Hang(Image picture)
    {
        Image before = picture.Crop(0, 0, picture.Width, picture.Height);
        for (int x = 2; x < picture.Width - 2; x += 5)
        {
            for (int y = 1; y < picture.Height - 12; y++)
            {
                if (before.Alpha(x, y) == 0 || before.Alpha(x, y + 1) != 0)
                {
                    continue;
                }

                int length = 3 + ((x * 7 + y * 3) % 7);
                for (int down = 1; down <= length && before.Alpha(x, y + down) == 0; down++)
                {
                    picture.Set(x, y + down, down < length / 2 ? Moss[3] : Moss[4]);
                }

                break;
            }
        }
    }

    // Cattails, 48 by 48.
    private static void Reeds()
    {
        Image reeds = new(48, 48);
        (int Foot, int Height, int Lean, bool Head)[] stalks =
        [
            (6, 22, -3, false), (10, 36, -2, true), (14, 28, 1, false), (17, 44, -1, true), (22, 31, 3, false), (25, 40, 2, true),
            (29, 24, -4, false), (32, 34, 1, true), (36, 27, 4, false), (40, 20, 2, false), (20, 18, -5, false), (34, 15, 5, false),
        ];
        foreach ((int foot, int height, int lean, bool head) in stalks)
        {
            Image layer = new(48, 48);
            for (int up = 0; up < height; up++)
            {
                double along = up / (double)height;
                int x = foot + (int)Math.Round(lean * along * along);
                layer.Set(x, 47 - up, up < height / 3 ? Moss[3] : up < height * 2 / 3 ? Moss[4] : Moss[5]);
            }

            if (head)
            {
                int top = 47 - height;
                int x = foot + lean;
                for (int y = 0; y < 9; y++)
                {
                    layer.Set(x - 1, top + y + 1, y is 0 or 8 ? Peat[3] : Peat[4]);
                    layer.Set(x, top + y + 1, y < 3 ? Peat[6] : Peat[5]);
                }

                layer.Set(x, top, Moss[6]);
                layer.Set(x, top - 1, Moss[6]);
            }

            Over(reeds, layer);
        }

        Png.Write("Assets/Props/Reeds.png", reeds);
    }

    // Lays a layer over a picture with a dark edge round it, the bottom edge left to the ground.
    private static void Over(Image target, Image layer)
    {
        for (int y = 0; y < target.Height; y++)
        {
            for (int x = 0; x < target.Width; x++)
            {
                if (layer.Alpha(x, y) != 0)
                {
                    target.Set(x, y, layer.Get(x, y));
                }
                else if (layer.Alpha(x - 1, y) != 0 || layer.Alpha(x + 1, y) != 0 || layer.Alpha(x, y - 1) != 0 || layer.Alpha(x, y + 1) != 0)
                {
                    target.Set(x, y, Line);
                }
            }
        }
    }

    // A strip of black water that repeats every 32 pixels, to lie over the ground and the ankles of whoever wades it:
    // four frames of 10 rows, in which scum drifts and a bubble swells and bursts.
    private static void Bog()
    {
        Image strip = new(32, 40);
        for (int frame = 0; frame < 4; frame++)
        {
            int top = frame * 10;
            for (int x = 0; x < 32; x++)
            {
                int shifted = (x + (frame * 2)) % 32;
                strip.Set(x, top + 2, shifted is >= 4 and <= 11 or >= 20 and <= 23 ? Moss[6] : Moss[5]);
                strip.Set(x, top + 3, shifted is >= 6 and <= 9 ? Moss[5] : shifted is >= 17 and <= 27 ? Moss[4] : Moss[3]);
                for (int y = 4; y < 10; y++)
                {
                    bool glint = (x + (y * 5) + frame) % 32 is 0 or 1 && y < 8;
                    strip.Set(x, top + y, glint ? Moss[4] : y < 6 ? 0xFF33441C : y < 8 ? 0xFF243214 : Line);
                }
            }

            // Duckweed adrift on it, and a lily pad.
            foreach ((int x, int y) in new[] { (1, 2), (2, 2), (8, 1), (9, 1), (19, 2), (26, 1), (27, 1), (28, 2) })
            {
                strip.Set((x + (frame / 2)) % 32, top + y, y == 1 ? Moss[6] : Moss[5]);
            }

            for (int x = 21; x <= 26; x++)
            {
                strip.Set(x, top + 2, x is 23 ? Moss[2] : Moss[4]);
                strip.Set(x, top + 1, x is > 21 and < 26 && x != 23 ? Moss[5] : strip.Get(x, top + 1));
            }

            // The bubble, at one place in the strip.
            (int X, int Y, uint Color)[] bubble = frame switch
            {
                0 => [(14, 2, Pallid[5])],
                1 => [(13, 2, Pallid[5]), (14, 1, Pallid[6]), (15, 2, Pallid[4])],
                2 => [(13, 1, Pallid[5]), (14, 0, Pallid[6]), (15, 0, Pallid[6]), (16, 1, Pallid[4]), (13, 2, Pallid[4]), (16, 2, Pallid[4])],
                _ => [(12, 0, Pallid[6]), (17, 0, Pallid[5]), (15, 1, Pallid[5])],
            };
            foreach ((int x, int y, uint color) in bubble)
            {
                strip.Set(x, top + y, color);
            }
        }

        Png.Write("Assets/Terrain/Bog.png", strip);
    }

    // The vent, 24 by 10, and the cloud over it: four frames of 48 by 40 that roll round.
    private static void Gas()
    {
        Image vent = new(24, 10);
        for (int x = 1; x < 23; x++)
        {
            int high = (int)Math.Round(6 * Math.Sqrt(Math.Max(1 - Math.Pow((x - 11.5) / 11.0, 2), 0)));
            for (int y = 9; y >= 9 - high; y--)
            {
                vent.Set(x, y, y == 9 - high ? Line : x is >= 9 and <= 14 && y <= 6 ? 0xFF050605 : x < 11 ? Peat[3] : Peat[4]);
            }
        }

        foreach (int x in new[] { 9, 11, 13, 14 })
        {
            vent.Set(x, 3, x == 11 ? Moss[6] : Moss[5]);
        }

        Png.Write("Assets/Props/GasVent.png", vent);

        Image cloud = new(48 * 4, 40);
        (double X, double Y, double R)[] puffs = [(24, 30, 9), (15, 25, 8), (33, 24, 9), (22, 18, 10), (31, 13, 7), (14, 13, 6), (24, 7, 6), (38, 31, 6), (10, 32, 6)];
        for (int frame = 0; frame < 4; frame++)
        {
            for (int y = 0; y < 40; y++)
            {
                for (int x = 0; x < 48; x++)
                {
                    int inside = 0;
                    bool rim = false;
                    for (int i = 0; i < puffs.Length; i++)
                    {
                        double turn = ((frame / 4.0) + (i * 0.31)) * Math.Tau;
                        double px = puffs[i].X + (Math.Cos(turn) * 1.6);
                        double py = puffs[i].Y + (Math.Sin(turn) * 1.4);
                        double distance = Math.Sqrt(Math.Pow(x - px, 2) + Math.Pow(y - py, 2));
                        if (distance <= puffs[i].R)
                        {
                            inside++;
                            rim |= distance > puffs[i].R - 1.2 && y < py - 1;
                        }
                    }

                    if (inside == 0)
                    {
                        continue;
                    }

                    // Thin, so that whoever stands in it still shows.
                    uint color = inside > 2 ? 0xB0A8CA40u : rim ? 0xB8E2F87Au : inside > 1 ? 0x90909F34u : 0x70788E30u;
                    cloud.Set((frame * 48) + x, y, color);
                }
            }
        }

        Png.Write("Assets/Effects/Gas.png", cloud);
    }

    // Skeletons that went into the mire: bone gone the pale green of drowned flesh, leather to black weed, with
    // strands of it trailing from skull and shoulders. Rows are those of the skeleton, and a fifth: lying under the
    // surface (columns 0 and 1) and coming up out of it.
    private static void Drowned()
    {
        Image skeleton = Png.Read("Assets/Enemies/Skeleton.png");
        Image green = Frost.Repaint(skeleton, (_, _, pixel) =>
        {
            (double _, double saturation, double value) = Frost.Shade(pixel);
            return value < 0.1 ? Line
                : value > 0.45 && saturation < 0.45 ? Frost.Step(Pallid, value + 0.04)
                : saturation >= 0.4 ? Frost.Step(Moss, value * 0.95)
                : Frost.Step(Pallid, value * 0.8);
        });
        Image sheet = new(96 * 6, 80 * 5);
        for (int row = 0; row < 4; row++)
        {
            for (int column = 0; column < 6; column++)
            {
                Image cell = green.Crop(column * 96, row * 80, 96, 80);

                // The last frames lie flat, where weed has nothing to hang from.
                if (row < 3 || column < 3)
                {
                    Weeds(cell);
                }

                sheet.Paste(cell, column * 96, row * 80);
            }
        }

        Image standing = green.Crop(0, 0, 96, 80);
        Weeds(standing);
        int head = Enumerable.Range(0, 80).First(y => Enumerable.Range(0, 96).Any(x => standing.Alpha(x, y) != 0));
        int[] shown = [14, 15, 22, 31, 40, 47];
        for (int column = 0; column < 6; column++)
        {
            Image cell = new(96, 80);
            for (int down = 0; down < shown[column] && head + down < 80; down++)
            {
                for (int x = 0; x < 96; x++)
                {
                    if (standing.Alpha(x, head + down) != 0)
                    {
                        cell.Set(x, 80 - shown[column] + down, standing.Get(x, head + down));
                    }
                }
            }

            Ripple(cell, column);
            sheet.Paste(cell, column * 96, 80 * 4);
        }

        Png.Write("Assets/Enemies/Drowned.png", sheet);
    }

    private static void Weeds(Image cell)
    {
        int top = Enumerable.Range(0, cell.Height).First(y => Enumerable.Range(0, cell.Width).Any(x => cell.Alpha(x, y) != 0));
        List<int> crown = [.. Enumerable.Range(0, cell.Width).Where(x => cell.Alpha(x, top) != 0 || cell.Alpha(x, top + 1) != 0)];
        int middle = (crown[0] + crown[^1]) / 2;
        foreach ((int dx, int from, int length) in new[] { (-6, 3, 13), (-4, 1, 8), (-9, 13, 10), (-11, 15, 6), (2, 0, 4) })
        {
            int x = middle + dx;
            if (x < 1 || x >= cell.Width - 1)
            {
                continue;
            }

            for (int i = 0; i < length && top + from + i < cell.Height - 2; i++)
            {
                cell.Set(x - (i % 6 >= 3 ? 1 : 0), top + from + i, i % 4 == 0 ? Moss[5] : Moss[3]);
            }
        }
    }

    private static void Ripple(Image cell, int stage)
    {
        int half = stage < 2 ? 13 + (stage * 2) : 18 - stage;
        for (int x = -half; x <= half; x++)
        {
            int px = 48 + x;
            bool broken = (x + (stage * 3) + 40) % 7 == 0;
            cell.Set(px, 79, Math.Abs(x) >= half - 1 ? Line : Pallid[2]);
            if (!broken)
            {
                cell.Set(px, 78, Math.Abs(x) >= half - 2 ? Pallid[3] : Pallid[4]);
            }
        }
    }

    // Gran's figure in a green shawl and a brown skirt, under a broad hat of plaited reed.
    private static void Sedge()
    {
        Image gran = Png.Read("Assets/Characters/Grandmother.png");
        Image recolored = Frost.Repaint(gran, (_, _, pixel) =>
        {
            (double hue, double saturation, double value) = Frost.Shade(pixel);
            return value < 0.1 ? pixel
                : hue is > 0.9 or < 0.012 && saturation > 0.4 ? Frost.Step(Moss, value * 1.05)
                : hue is > 0.72 and <= 0.9 && saturation > 0.25 ? Frost.Step(Peat, value * 1.05)
                : pixel;
        });
        Image sheet = new(gran.Width, gran.Height);
        sheet.Paste(recolored, 0, 0);
        for (int column = 0; column < gran.Width / 64; column++)
        {
            int left = column * 64;
            int top = Enumerable.Range(0, 64).First(y => Enumerable.Range(0, 64).Any(x => gran.Alpha(left + x, y) != 0));
            List<int> crown = [.. Enumerable.Range(0, 64).Where(x => Enumerable.Range(top, 8).Any(y => gran.Alpha(left + x, y) != 0))];
            int middle = (crown[0] + crown[^1] + 1) / 2;
            Image hat = new(64, 64);
            (int Down, int Half)[] rows = [(0, 1), (1, 3), (2, 4), (3, 6), (4, 7), (5, 9), (6, 11), (7, 12)];
            foreach ((int down, int half) in rows)
            {
                for (int x = -half; x <= half; x++)
                {
                    uint straw = down == 7 ? Peat[4] : (x + (down * 2) + 40) % 5 == 0 ? Peat[5] : x > half / 3 ? 0xFFD9C078 : 0xFFAE9250;
                    hat.Set(middle + x, top - 2 + down, straw);
                }
            }

            Image cell = sheet.Crop(left, 0, 64, 64);
            Over(cell, hat);
            sheet.Paste(cell, left, 0);
        }

        Png.Write("Assets/Characters/Sedge.png", sheet);
    }

    // Mirebloom, toad skin, the wading draught, the mud eel and the Heron Plume go after the icons already there.
    private static void Icons(string path)
    {
        Image old = Png.Read(path);
        Image sheet = new(57 * 18, 18);
        sheet.Paste(old.Crop(0, 0, 52 * 18, 18), 0, 0);
        Dictionary<char, uint> colors = new()
        {
            ['#'] = Line, ['g'] = Moss[4], ['G'] = Moss[5], ['d'] = Moss[2], ['y'] = 0xFFE6E45A, ['Y'] = 0xFFFBFFD0, ['o'] = 0xFFB9A62C,
            ['t'] = 0xFFC2AE6E, ['c'] = 0xFF8A5A2E, ['k'] = 0xFFB9D6DE, ['w'] = 0xFFF4FFFF, ['b'] = Peat[4], ['B'] = Peat[5], ['n'] = Peat[6],
            ['s'] = 0xFF5D6F86, ['S'] = 0xFF8FA4BC, ['p'] = 0xFFC9D8E6, ['r'] = 0xFFB8452E,
        };
        string[][] icons =
        [
            [
                "..................",
                "..................",
                ".......####.......",
                "......#yYYy#......",
                "...###oyYYyo###...",
                "..#yYy#oyyo#yYy#..",
                "..#oyyo#oo#oyyo#..",
                "...#oo#.##.#oo#...",
                "....##.#g#..##....",
                ".......#g#........",
                "..##...#g#...##...",
                ".#GG#..#g#..#GG#..",
                ".#dgG#.#g#.#Ggd#..",
                "..#dgG##g##Ggd#...",
                "...##dgggggd##....",
                ".....##dgd##......",
                ".......###........",
                "..................",
            ],
            [
                "..................",
                "..................",
                "...###......###...",
                "..#gGG#....#GGg#..",
                "..#ggGG####GGgg#..",
                "...#gGGGGGGGGg#...",
                "...#gGdGGGGdGg#...",
                "....#gGGGGGGg#....",
                "....#gGGdGGGg#....",
                "....#ggGGGGgg#....",
                "...#ggdGGGGdgg#...",
                "..#gGg#gGGg#gGg#..",
                "..#gg#.#gg#.#gg#..",
                "..###..#dd#..###..",
                "........##........",
                "..................",
                "..................",
                "..................",
            ],
            [
                "..................",
                "......######......",
                "......#cccc#......",
                ".......#kk#.......",
                ".......#kk#.......",
                "......#kwwk#......",
                ".....#kwkkkk#.....",
                "....#kwggggkk#....",
                "...#kwGGGGGGgk#...",
                "...#kgGwGGGGgk#...",
                "...#kgGGGGyGgk#...",
                "...#kgGyGGGGgk#...",
                "...#kdgGGGGgdk#...",
                "....#kddggddk#....",
                ".....#kkkkkk#.....",
                "......######......",
                "..................",
                "..................",
            ],
            [
                "..................",
                "..................",
                "..........####....",
                "........##nnBB#...",
                ".......#nnBwBBb#..",
                "......#nBB##Bbb#..",
                "......#BBb#.###...",
                "......#nBBb#......",
                ".......#nBBb#.....",
                "........#nBBb#....",
                ".........#nBBb#...",
                "....###...#BBb#...",
                "...#nBB####BBb#...",
                "..#nB#BBBBBbbb#...",
                "..#B#.#bbbbb##....",
                "...#...#####......",
                "..................",
                "..................",
            ],
            [
                "..............##..",
                "............##pp#.",
                "..........##ppSp#.",
                ".........#ppSSsp#.",
                "........#pSSpSs#..",
                ".......#pSSpSss#..",
                "......#pSSpSss#...",
                "......#SSpSss#....",
                ".....#SSpSss#.....",
                ".....#SpSss#......",
                "....#SpSs##.......",
                "....#rr##.........",
                "...#rr#...........",
                "...#c#............",
                "..#c#.............",
                "..##..............",
                "..................",
                "..................",
            ],
        ];
        for (int i = 0; i < icons.Length; i++)
        {
            for (int y = 0; y < 18; y++)
            {
                for (int x = 0; x < 18; x++)
                {
                    if (colors.TryGetValue(icons[i][y][x], out uint color))
                    {
                        sheet.Set(((52 + i) * 18) + x, y, color);
                    }
                }
            }
        }

        Png.Write(path, sheet);
    }
}

// The toads, drawn from scratch at their own sizes. Rows are sitting, hopping, lashing out with the tongue, being
// hurt then rolling over dead, and for the big one a fifth: rearing up and coming down on its belly.
internal static class Toads
{
    public static readonly Hide Mire = new(
        1,
        0xFF2E3D1B, 0xFF55702A, 0xFF87A23C, 0xFF6C8233,
        0xFFB7A262, 0xFFE0D098,
        82,
        false);

    // Old and enormous: the colour of the bottom of a pond, with moss and reeds growing on its back.
    public static readonly Hide Gulper = new(
        2,
        0xFF26261C, 0xFF454A2C, 0xFF6C7040, 0xFF8A5A66,
        0xFF9C8A58, 0xFFCDBA84,
        124,
        true);

    private static readonly uint Line = 0xFF0C100B;

    private static readonly uint Tongue = 0xFFC8486A;

    private static readonly uint TongueLight = 0xFFEC7E98;

    public static void Make(string path, int width, int height, Hide hide)
    {
        int rows = hide.Overgrown ? 5 : 4;
        Image sheet = new(width * 6, height * rows);
        void Place(int column, int row, Pose pose)
        {
            Image cell = new(width, height);
            Draw(cell, hide, pose);
            sheet.Paste(cell, column * width, row * height);
        }

        // Sitting: the throat swells and falls, and once it blinks.
        int[] throat = [0, 1, 2, 2, 1, 0];
        for (int column = 0; column < 6; column++)
        {
            Place(column, 0, new Pose { Throat = throat[column], Shut = column == 4 });
        }

        // Hopping: crouch, push off, through the air twice, land, settle. It travels in the second to fourth.
        Pose[] hop =
        [
            new() { Squash = 2 },
            new() { Lift = 4, Reach = 1, Tilt = 2 },
            new() { Lift = 9, Reach = 2, Tilt = 1 },
            new() { Lift = 6, Reach = 1, Tilt = -2 },
            new() { Squash = 3 },
            new() { Squash = 1 },
        ];
        for (int column = 0; column < 6; column++)
        {
            Place(column, 1, hop[column]);
        }

        // The throat fills as it takes aim, then the tongue is out and in again.
        Pose[] lash =
        [
            new() { Throat = 3, Tilt = 1 },
            new() { Throat = 4, Tilt = 2, Squash = 1 },
            new() { Throat = 5, Tilt = 3, Squash = 1 },
            new() { Open = true, Tongue = hide.Lash, Tilt = -1 },
            new() { Open = true, Tongue = hide.Lash / 2 },
            new() { Throat = 1 },
        ];
        for (int column = 0; column < 6; column++)
        {
            Place(column, 2, lash[column]);
        }

        Place(0, 3, new Pose { Shut = true, Tilt = 3, Squash = 2 });
        Place(1, 3, new Pose { Shut = true, Tilt = -2, Squash = 3, Open = true });
        Place(2, 3, new Pose { Shut = true, Tilt = 4, Squash = 1, Lift = 3 });
        Place(3, 3, new Pose { Belly = 1 });
        Place(4, 3, new Pose { Belly = 2 });
        Place(5, 3, new Pose { Belly = 3 });

        if (rows == 5)
        {
            Pose[] slam =
            [
                new() { Tilt = 5, Throat = 2 },
                new() { Tilt = 6, Lift = 14, Reach = 1, Throat = 3 },
                new() { Tilt = 3, Lift = 30, Reach = 2, Throat = 3 },
                new() { Squash = 6, Open = true },
                new() { Squash = 4 },
                new() { Squash = 1 },
            ];
            for (int column = 0; column < 6; column++)
            {
                Place(column, 4, slam[column]);
            }
        }

        Png.Write(path, sheet);
    }

    // Facing right, its feet on the bottom row and its middle in the middle of the cell.
    private static void Draw(Image cell, Hide hide, Pose pose)
    {
        int s = hide.Size;
        int middle = cell.Width / 2;
        int floor = cell.Height - 1;
        if (pose.Belly > 0)
        {
            Upturned(cell, hide, pose.Belly);
            return;
        }

        int lift = pose.Lift;
        int squash = pose.Squash * (s == 1 ? 1 : 2);
        int bodyY = floor - (13 * s) - lift + (squash / 2);
        int headY = bodyY - (5 * s) - pose.Tilt + (squash / 2);
        int headX = middle + (8 * s);

        // The far legs, behind everything.
        Leg(cell, hide, middle - (7 * s), bodyY + (3 * s), floor - lift, pose.Reach, true, true);
        Arm(cell, hide, middle + (6 * s), bodyY + (4 * s), floor - lift, pose.Reach, true);

        // Body, rising to the shoulders.
        Blob(cell, middle - (3 * s), bodyY + (squash / 3), (15 * s) + (squash / 2), (10 * s) - (squash / 2), hide.Skin, hide.Light, hide.Dark);
        Blob(cell, middle + (4 * s), bodyY - (2 * s) - (pose.Tilt / 2) + (squash / 2), 11 * s, (9 * s) - (squash / 2), hide.Skin, hide.Light, hide.Dark);

        // The far eye stands up behind the head.
        Eye(cell, hide, headX - (3 * s), headY - (6 * s), pose.Shut, true);
        Blob(cell, headX, headY, 10 * s, (7 * s) - (squash / 3), hide.Skin, hide.Light, hide.Dark);

        // The pale underside of chin and chest, and the throat when it fills.
        Blob(cell, middle + (7 * s), bodyY + (4 * s), 8 * s, Math.Max((5 * s) - (squash / 2), 2), hide.Belly, hide.BellyLight, hide.Belly);
        if (pose.Throat > 0)
        {
            Blob(cell, headX + (2 * s), headY + (6 * s), (4 + pose.Throat) * s, (2 + (pose.Throat * 2 / 3)) * s, hide.Belly, hide.BellyLight, hide.Belly);
        }

        // Warts down the back.
        foreach ((int dx, int dy) in new[] { (-13, -2), (-9, -6), (-5, -3), (-1, -7), (-11, 3), (-3, 2), (3, -8) })
        {
            int x = middle + (dx * s);
            int y = bodyY + (dy * s) + (squash / 2);
            for (int i = 0; i < s; i++)
            {
                cell.Set(x + i, y, hide.Wart);
                cell.Set(x + i + 1, y, hide.Wart);
                cell.Set(x + i + 1, y + 1, hide.Dark);
                y--;
            }
        }

        if (hide.Overgrown)
        {
            Growth(cell, middle, bodyY + (squash / 2));
        }

        // The mouth: a long dark line, or a gape.
        int mouthY = headY + (2 * s);
        if (pose.Open)
        {
            Blob(cell, headX + (5 * s), mouthY + s, 5 * s, 3 * s, 0xFF5A1626, 0xFF7C2438, 0xFF3A0C18);
        }
        else
        {
            for (int x = headX - (4 * s); x <= headX + (9 * s); x++)
            {
                int y = mouthY + (x < headX - (2 * s) ? -s : 0) + (x > headX + (7 * s) ? -1 : 0);
                cell.Set(x, y, Line);
                if (s > 1)
                {
                    cell.Set(x, y + 1, Line);
                }
            }
        }

        cell.Set(headX + (8 * s), headY - (2 * s), Line);
        Eye(cell, hide, headX + (2 * s), headY - (6 * s), pose.Shut, false);

        // The near legs, in front.
        Leg(cell, hide, middle - (8 * s), bodyY + (4 * s), floor - lift, pose.Reach, false, false);
        Arm(cell, hide, middle + (9 * s), bodyY + (5 * s), floor - lift, pose.Reach, false);

        if (pose.Tongue > 0)
        {
            Lick(cell, s, headX + (6 * s), mouthY + s, middle + pose.Tongue, floor - (13 * s));
        }
    }

    private static void Eye(Image cell, Hide hide, int x, int y, bool shut, bool far)
    {
        int s = hide.Size;
        Blob(cell, x, y, 4 * s, 4 * s, far ? hide.Dark : hide.Skin, far ? hide.Skin : hide.Light, hide.Dark);
        if (far)
        {
            return;
        }

        if (shut)
        {
            for (int dx = -2 * s; dx <= 2 * s; dx++)
            {
                cell.Set(x + dx, y, Line);
            }

            return;
        }

        for (int dy = -2 * s; dy <= 2 * s; dy++)
        {
            for (int dx = -2 * s; dx <= 2 * s; dx++)
            {
                if ((dx * dx) + (dy * dy) <= (4 * s * s) + s)
                {
                    cell.Set(x + dx + s, y + dy, dy < 0 ? 0xFFFFE066 : 0xFFE8A81C);
                }
            }
        }

        // A level slit of a pupil.
        for (int dx = -s; dx <= s; dx++)
        {
            for (int dy = 0; dy < s; dy++)
            {
                cell.Set(x + dx + s, y + dy, Line);
            }
        }

        cell.Set(x + s + s, y - s, 0xFFFFFFFF);
    }

    // A hind leg: the folded thigh and the long foot along the ground, or stretched out behind in a leap.
    private static void Leg(Image cell, Hide hide, int x, int y, int floor, int reach, bool far, bool behind)
    {
        int s = hide.Size;
        uint skin = far ? hide.Dark : hide.Skin;
        uint light = far ? hide.Skin : hide.Light;
        int shift = behind ? 4 * s : 0;
        Image layer = new(cell.Width, cell.Height);
        if (reach == 0)
        {
            Blob(cell, x + shift, y, 7 * s, 6 * s, skin, light, hide.Dark);
            Stroke(layer, x + shift - (4 * s), y + (4 * s), x + shift - (6 * s), floor - s, 3 * s, skin);
            Stroke(layer, x + shift - (6 * s), floor - s, x + shift + (6 * s), floor - s, 3 * s, skin);
        }
        else
        {
            Blob(cell, x + shift, y + s, 5 * s, 4 * s, skin, light, hide.Dark);
            int kneeX = x + shift - (7 * reach * s);
            int kneeY = y + (4 * s);
            Stroke(layer, x + shift - (2 * s), y + (2 * s), kneeX, kneeY, 4 * s, skin);
            Stroke(layer, kneeX, kneeY, kneeX - (4 * reach * s), Math.Min(kneeY + (7 * s), floor), 3 * s, skin);
            Stroke(layer, kneeX - (4 * reach * s), Math.Min(kneeY + (7 * s), floor), kneeX - (9 * reach * s), Math.Min(kneeY + (8 * s), floor), 2 * s, skin);
        }

        Over(cell, layer);
    }

    private static void Arm(Image cell, Hide hide, int x, int y, int floor, int reach, bool far)
    {
        int s = hide.Size;
        uint skin = far ? hide.Dark : hide.Light;
        int shift = far ? 5 * s : 0;
        Image layer = new(cell.Width, cell.Height);
        int footX = x + shift + (reach * 4 * s);
        int footY = reach == 0 ? floor - s : Math.Min(y + (7 * s), floor - s);
        Stroke(layer, x + shift, y, footX + s, footY, 3 * s, skin);
        Stroke(layer, footX, footY, footX + (5 * s), footY, 2 * s, skin);
        Over(cell, layer);
    }

    private static void Lick(Image cell, int s, int fromX, int fromY, int toX, int toY)
    {
        Image layer = new(cell.Width, cell.Height);
        int steps = Math.Max(toX - fromX, 1);
        for (int i = 0; i <= steps; i++)
        {
            double along = i / (double)steps;
            int x = fromX + i;
            int y = (int)Math.Round(fromY + ((toY - fromY) * along) + (Math.Sin(along * Math.PI) * 3 * s));
            for (int t = 0; t < 2 + s; t++)
            {
                layer.Set(x, y + t - s, t == 0 ? TongueLight : Tongue);
            }
        }

        // The sticky bulb at its end.
        Blob(layer, toX - s, toY, 3 * s, 2 * s + 1, Tongue, TongueLight, 0xFF8E2A48);
        Over(cell, layer);
    }

    // Moss over the shoulders, reeds standing up from it, and an old fish spear it never managed to shed.
    private static void Growth(Image cell, int middle, int bodyY)
    {
        Image layer = new(cell.Width, cell.Height);
        foreach ((int x, int height, int lean) in new[] { (-24, 16, -4), (-19, 24, -2), (-14, 13, 1), (-8, 20, 3), (-29, 9, -5) })
        {
            Stroke(layer, middle + x, bodyY - 14, middle + x + lean, bodyY - 14 - height, 2, 0xFF7C8C3A);
            if (height > 15)
            {
                Stroke(layer, middle + x + lean, bodyY - 14 - height, middle + x + lean, bodyY - 9 - height, 4, 0xFF7A5A32);
            }
        }

        Stroke(layer, middle - 30, bodyY - 6, middle - 46, bodyY - 28, 2, 0xFF9A7A4A);
        Over(cell, layer);
        for (int x = -28; x <= -2; x++)
        {
            int depth = 2 + ((x * x * 3) % 5);
            int y = 0;
            while (y < cell.Height - 1 && cell.Alpha(middle + x, y + 20) == 0)
            {
                y++;
            }

            for (int down = 0; down < depth; down++)
            {
                int at = bodyY - 17 + down + (Math.Abs(x + 12) * Math.Abs(x + 12) / 40);
                if (cell.Alpha(middle + x, at) != 0)
                {
                    cell.Set(middle + x, at, down == 0 ? 0xFF8FA444 : 0xFF556B2A);
                }
            }
        }
    }

    // Rolled onto its back, legs in the air, sinking flatter.
    private static void Upturned(Image cell, Hide hide, int stage)
    {
        int s = hide.Size;
        int middle = cell.Width / 2;
        int floor = cell.Height - 1;
        int tall = (11 - (stage * 2)) * s;
        int wide = (15 + stage) * s;
        int centre = floor - tall;
        Image legs = new(cell.Width, cell.Height);
        int kick = stage == 1 ? 3 * s : 0;
        Stroke(legs, middle - (10 * s), centre - (2 * s), middle - (16 * s), centre - (9 * s) + (stage * 2 * s), 3 * s, hide.Dark);
        Stroke(legs, middle - (16 * s), centre - (9 * s) + (stage * 2 * s), middle - (11 * s) + kick, centre - (14 * s) + (stage * 4 * s), 2 * s, hide.Dark);
        Stroke(legs, middle + (6 * s), centre - (3 * s), middle + (10 * s), centre - (11 * s) + (stage * 3 * s), 3 * s, hide.Skin);
        Stroke(legs, middle - (3 * s), centre - (3 * s), middle - (5 * s) - kick, centre - (12 * s) + (stage * 3 * s), 3 * s, hide.Skin);
        Over(cell, legs);
        Blob(cell, middle - (2 * s), floor - (tall / 2) - s, wide, (tall / 2) + (2 * s), hide.Skin, hide.Light, hide.Dark);
        Blob(cell, middle - s, floor - tall + s, wide - (3 * s), Math.Max((tall / 2) - s, 2), hide.Belly, hide.BellyLight, hide.Belly);
        Blob(cell, middle + (13 * s), floor - (4 * s), 7 * s, 4 * s, hide.Skin, hide.Light, hide.Dark);
        foreach (int dx in new[] { -1, 0, 1 })
        {
            cell.Set(middle + (15 * s) + dx, floor - (5 * s) + dx, Line);
            cell.Set(middle + (15 * s) - dx, floor - (5 * s) + dx, Line);
        }
    }

    private static void Stroke(Image layer, int fromX, int fromY, int toX, int toY, int size, uint color)
    {
        int steps = Math.Max(Math.Max(Math.Abs(toX - fromX), Math.Abs(toY - fromY)), 1);
        for (int i = 0; i <= steps; i++)
        {
            int x = (int)Math.Round(fromX + ((toX - fromX) * i / (double)steps)) - (size / 2);
            int y = (int)Math.Round(fromY + ((toY - fromY) * i / (double)steps)) - (size / 2);
            for (int dy = 0; dy < size; dy++)
            {
                for (int dx = 0; dx < size; dx++)
                {
                    if (x + dx >= 1 && y + dy >= 1 && x + dx < layer.Width - 1 && y + dy < layer.Height)
                    {
                        layer.Set(x + dx, y + dy, color);
                    }
                }
            }
        }
    }

    private static void Over(Image target, Image layer)
    {
        for (int y = 0; y < target.Height; y++)
        {
            for (int x = 0; x < target.Width; x++)
            {
                if (layer.Alpha(x, y) != 0)
                {
                    target.Set(x, y, layer.Get(x, y));
                }
                else if (layer.Alpha(x - 1, y) != 0 || layer.Alpha(x + 1, y) != 0 || layer.Alpha(x, y - 1) != 0 || layer.Alpha(x, y + 1) != 0)
                {
                    target.Set(x, y, Line);
                }
            }
        }
    }

    // A rounded shape lit from above and ahead, outlined, laid over what is there.
    private static void Blob(Image cell, int middleX, int middleY, int radiusX, int radiusY, uint body, uint light, uint dim)
    {
        Image layer = new(cell.Width, cell.Height);
        for (int y = -radiusY; y <= radiusY; y++)
        {
            for (int x = -radiusX; x <= radiusX; x++)
            {
                double across = x / (radiusX + 0.35);
                double down = y / (radiusY + 0.35);
                int px = middleX + x;
                int py = middleY + y;
                if ((across * across) + (down * down) > 1 || px < 1 || py < 1 || px >= cell.Width - 1 || py >= cell.Height)
                {
                    continue;
                }

                bool lit = ((across - 0.25) * (across - 0.25)) + ((down + 0.45) * (down + 0.45)) < 0.22;
                bool shade = down > 0.45 || across < -0.72;
                layer.Set(px, py, lit ? light : shade ? dim : body);
            }
        }

        Over(cell, layer);
    }

    internal sealed record Hide(int Size, uint Dark, uint Skin, uint Light, uint Wart, uint Belly, uint BellyLight, int Lash, bool Overgrown);

    private sealed record Pose
    {
        public int Throat { get; init; }

        public int Squash { get; init; }

        public int Lift { get; init; }

        public int Reach { get; init; }

        public int Tilt { get; init; }

        public int Tongue { get; init; }

        public int Belly { get; init; }

        public bool Shut { get; init; }

        public bool Open { get; init; }
    }
}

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

// The Windspire: its brick and the wall behind it, the works in it, its goblins and their brass master, and the
// one who watches the door.
internal static class Spire
{
    private static readonly uint Line = 0xFF0F0B12;

    // Darkest to lightest: the tower's stone, its iron, its brass and goblin skin.
    private static readonly uint[] Stone = [0xFF0F0B12, 0xFF1F1925, 0xFF342B3A, 0xFF4B3F4F, 0xFF655667, 0xFF857483, 0xFFAC99A0];

    private static readonly uint[] Iron = [0xFF0F0B12, 0xFF22232C, 0xFF363945, 0xFF4E5361, 0xFF6B7282, 0xFF8F98A8, 0xFFC1C9D4];

    private static readonly uint[] Brass = [0xFF170D06, 0xFF38220C, 0xFF5C3B12, 0xFF855A18, 0xFFB07E22, 0xFFD6A834, 0xFFF6D66E];

    private static readonly uint[] Wood = [0xFF130C09, 0xFF2A1B12, 0xFF42291A, 0xFF5E3C24, 0xFF7C5230, 0xFF9C6C40, 0xFFBE8C56];

    private static readonly uint[] Goblin = [0xFF0B120A, 0xFF1E3016, 0xFF32501F, 0xFF4A742A, 0xFF659638, 0xFF8BB84C, 0xFFC2DC7C];

    public static void Make()
    {
        Brickwork();
        Wall();
        Works();
        Entrances();
        Sapper();
        Warden();
        Ansel();
        Icons("Assets/Items/Icons.png");
    }

    private static void Fill(Image picture, int left, int top, int width, int height, uint color)
    {
        for (int y = Math.Max(top, 0); y < Math.Min(top + height, picture.Height); y++)
        {
            for (int x = Math.Max(left, 0); x < Math.Min(left + width, picture.Width); x++)
            {
                picture.Set(x, y, color);
            }
        }
    }

    // A raised piece: outlined, lit along its top and left, shaded along its foot and right.
    private static void Slab(Image picture, int left, int top, int width, int height, uint[] ramp, int tone = 3)
    {
        Fill(picture, left, top, width, height, ramp[0]);
        Fill(picture, left + 1, top + 1, width - 2, height - 2, ramp[tone]);
        Fill(picture, left + 1, top + 1, width - 2, 1, ramp[tone + 2]);
        Fill(picture, left + 1, top + 1, 1, height - 2, ramp[tone + 1]);
        Fill(picture, left + 1, top + height - 2, width - 2, 1, ramp[tone - 1]);
        Fill(picture, left + width - 2, top + 2, 1, height - 3, ramp[tone - 1]);
    }

    private static int Noise(int x, int y)
        => (int)((uint)((x * 73856093) ^ (y * 19349663)) % 97);

    // Bricks sixteen by eight, every other course set over by half. Anything may be asked of it, so that it tiles.
    private static uint Brick(int x, int y, int tile, uint[] ramp, int tone)
    {
        int course = y / 8;
        int along = (x + (course % 2 * 8)) % tile;
        if (y % 8 == 7 || along % 16 == 15)
        {
            return ramp[tone - 2];
        }

        int own = Noise(along / 16, course + 3);
        int shade = tone + (own % 5 == 0 ? 1 : own % 7 == 0 ? -1 : 0);
        return y % 8 == 0 ? ramp[shade + 1] : Noise(x, y) < 4 ? ramp[shade - 1] : ramp[shade];
    }

    // Four ways of each: the thickness of a floor, its top to walk on, its underside and the face of a wall. The
    // planks of the fifth row are those of the village. The tops are not in the first row, which levels take for turf
    // that things sink a little into.
    private static void Brickwork()
    {
        Image tiles = new(128, 160);
        for (int row = 0; row < 4; row++)
        {
            for (int column = 0; column < 4; column++)
            {
                int left = column * 32;
                int top = row * 32;
                for (int y = 0; y < 32; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        tiles.Set(left + x, top + y, Brick(x + left, y, 32, Stone, 3));
                    }
                }

                // A crack here and a tuft of moss there tell one from another.
                for (int i = 0; i < column * 3; i++)
                {
                    tiles.Set(left + 6 + (column * 4) + (i / 2), top + 9 + i, Stone[1]);
                }

                if (row == 1)
                {
                    Slab(tiles, left, top, 16, 8, Stone, 4);
                    Slab(tiles, left + 16, top, 16, 8, Stone, 4);
                    Fill(tiles, left, top, 32, 1, Stone[6]);
                    if (column == 2)
                    {
                        foreach ((int x, int length) in new[] { (3, 3), (4, 5), (5, 4), (6, 2), (22, 2), (23, 3) })
                        {
                            Fill(tiles, left + x, top + 1, 1, length, length > 3 ? Goblin[2] : Goblin[3]);
                        }
                    }
                }
                else if (row == 2)
                {
                    Slab(tiles, left, top + 25, 16, 7, Stone, 2);
                    Slab(tiles, left + 16, top + 25, 16, 7, Stone, 2);
                    Fill(tiles, left, top + 31, 32, 1, Line);
                }
                else if (row == 3)
                {
                    Fill(tiles, left, top, 1, 32, Line);
                    Fill(tiles, left + 31, top, 1, 32, Line);
                    Fill(tiles, left + 1, top, 1, 32, Stone[4]);
                }
            }
        }

        tiles.Paste(Png.Read("Assets/Terrain/Terrain.png").Crop(0, 128, 96, 32), 0, 128);
        Png.Write("Assets/Terrain/Brick.png", tiles);
    }

    // The far side of the tower: the same bricks in deep shadow, with a slit to the evening sky.
    private static void Wall()
    {
        uint[] shadow = [0xFF0E0B13, 0xFF14101B, 0xFF1A1522, 0xFF211B2A, 0xFF292232, 0xFF332A3D, 0xFF3F354A];
        Image wall = new(192, 192);
        for (int y = 0; y < 192; y++)
        {
            for (int x = 0; x < 192; x++)
            {
                wall.Set(x, y, Brick(x, y, 192, shadow, 3));
            }
        }

        // The slit, in a surround of squared stone.
        Slab(wall, 90, 50, 14, 52, shadow, 4);
        Fill(wall, 94, 54, 6, 44, Line);
        for (int y = 55; y < 97; y++)
        {
            Fill(wall, 95, y, 4, 1, y < 68 ? 0xFF4A4A7C : y < 80 ? 0xFF74639A : y < 90 ? 0xFFB07A92 : 0xFFE29C7C);
        }

        wall.Set(96, 59, 0xFFF2F0FF);
        wall.Set(97, 71, 0xFFC8C4F0);
        Slab(wall, 88, 100, 18, 5, shadow, 4);

        // A great wheel of the old works, half lost in the dark.
        for (int y = -22; y <= 22; y++)
        {
            for (int x = -22; x <= 22; x++)
            {
                double far = Math.Sqrt((x * x) + (y * y));
                bool tooth = far is > 18 and <= 22 && Math.Cos(Math.Atan2(y, x) * 12) > 0.2;
                bool rim = far is > 13 and <= 18;
                bool spoke = far <= 13 && (Math.Abs(x) < 2 || Math.Abs(y) < 2);
                bool hub = far <= 5;
                if (tooth || rim || spoke || hub)
                {
                    wall.Set(24 + x, 150 + y, far is > 16.8 and <= 18 && y < 0 ? 0xFF3A2D28u : hub && far < 2 ? Line : 0xFF2A2025u);
                }
            }
        }

        Png.Write("Assets/Backgrounds/SpireWall.png", wall);
    }

    private static void Works()
    {
        // A portcullis: three bars banded together, spiked at the foot.
        Image gate = new(16, 160);
        foreach (int x in new[] { 0, 6, 12 })
        {
            Slab(gate, x, 0, 4, 156, Iron, 3);
            Fill(gate, x + 1, 156, 2, 2, Iron[2]);
            gate.Set(x + 1, 158, Iron[0]);
            gate.Set(x + 2, 158, Iron[0]);
        }

        for (int y = 6; y < 150; y += 24)
        {
            Slab(gate, 0, y, 16, 5, Iron, 3);
            gate.Set(2, y + 2, Brass[5]);
            gate.Set(8, y + 2, Brass[5]);
            gate.Set(14, y + 2, Brass[5]);
        }

        Png.Write("Assets/Props/Gate.png", gate);

        // A lever on its iron foot, thrown one way and then the other.
        Image lever = new(32, 24);
        foreach ((int frame, int lean) in new[] { (0, -1), (1, 1) })
        {
            int left = frame * 16;
            for (int i = 0; i <= 12; i++)
            {
                int x = left + 7 + (lean * (int)Math.Round(i * 5 / 12.0));
                Fill(lever, x - 1, 18 - i, 4, 1, Iron[0]);
                Fill(lever, x, 18 - i, 2, 1, Iron[5]);
            }

            Slab(lever, left + 5 + (lean * 5), 2, 6, 6, Brass, 4);
            Slab(lever, left + 2, 17, 12, 7, Iron, 3);
            lever.Set(left + 4, 20, Brass[5]);
            lever.Set(left + 11, 20, Brass[5]);
        }

        Png.Write("Assets/Props/Lever.png", lever);

        // A plate in the floor, standing proud and then borne down.
        Image plate = new(64, 8);
        Slab(plate, 2, 3, 28, 5, Brass, 3);
        Slab(plate, 0, 6, 32, 2, Iron, 2);
        Slab(plate, 34, 5, 28, 3, Brass, 2);
        Slab(plate, 32, 6, 32, 2, Iron, 2);
        Png.Write("Assets/Props/Plate.png", plate);

        // A block of dressed stone, bound at its corners with brass, small enough to be shoved.
        Image block = new(32, 32);
        Slab(block, 0, 0, 32, 32, Stone, 4);
        Slab(block, 5, 5, 22, 22, Stone, 3);
        foreach ((int x, int y) in new[] { (1, 1), (24, 1), (1, 24), (24, 24) })
        {
            Slab(block, x, y, 7, 7, Brass, 3);
        }

        // Two arrows, which say it can go either way.
        for (int i = 0; i < 4; i++)
        {
            Fill(block, 9 + i, 16 - i, 1, (i * 2) + 1, Stone[6]);
            Fill(block, 22 - i, 16 - i, 1, (i * 2) + 1, Stone[6]);
        }

        Fill(block, 13, 15, 6, 3, Stone[6]);
        Png.Write("Assets/Props/Block.png", block);

        Image lift = new(96, 10);
        for (int x = 0; x < 96; x += 16)
        {
            Slab(lift, x, 0, 16, 7, Wood, 3);
        }

        Slab(lift, 0, 6, 96, 4, Iron, 2);
        foreach (int x in new[] { 7, 46, 85 })
        {
            Slab(lift, x, 0, 4, 10, Iron, 3);
        }

        Png.Write("Assets/Props/Lift.png", lift);
        Chime();
        Gears();
    }

    // A bell in its frame: at rest, then swung to either side.
    private static void Chime()
    {
        Image sheet = new(96, 44);
        foreach ((int frame, int swing) in new[] { (0, 0), (1, -3), (2, 3) })
        {
            int left = frame * 32;
            Slab(sheet, left + 1, 3, 5, 41, Wood, 3);
            Slab(sheet, left + 26, 3, 5, 41, Wood, 3);
            Slab(sheet, left, 0, 32, 6, Wood, 3);
            Slab(sheet, left + 14, 5, 4, 4, Iron, 3);

            // The bell widens downward, and swings more the lower it goes.
            for (int row = 0; row < 18; row++)
            {
                int wide = row < 3 ? 6 + (row * 2) : row < 13 ? 12 : 14 + ((row - 13) / 2 * 2);
                int middle = left + 16 + (int)Math.Round(swing * (row + 4) / 21.0);
                int y = 8 + row;
                Fill(sheet, middle - (wide / 2) - 1, y, wide + 2, 1, Brass[0]);
                for (int x = 0; x < wide; x++)
                {
                    double across = (double)x / wide;
                    sheet.Set(middle - (wide / 2) + x, y, row == 13 ? Brass[2] : across < 0.2 ? Brass[3] : across < 0.42 ? Brass[6] : across < 0.7 ? Brass[4] : Brass[3]);
                }
            }

            int mouth = left + 16 + swing;
            Fill(sheet, mouth - 9, 26, 18, 1, Brass[0]);
            Slab(sheet, mouth - 2 + (swing / 2), 26, 4, 4, Iron, 3);
        }

        Png.Write("Assets/Props/Chime.png", sheet);
    }

    // A heap of wheels fallen out of the works.
    private static void Gears()
    {
        Image heap = new(26, 18);
        void Wheel(int middleX, int middleY, int radius, int tone)
        {
            for (int y = -radius - 2; y <= radius + 2; y++)
            {
                for (int x = -radius - 2; x <= radius + 2; x++)
                {
                    int px = middleX + x;
                    int py = middleY + y;
                    double far = Math.Sqrt((x * x) + (y * y));
                    double edge = Math.Cos(Math.Atan2(y, x) * 8) > 0.3 ? radius + 1.6 : radius;
                    if (px < 0 || py < 0 || px >= heap.Width || py >= heap.Height || far > edge + 0.8)
                    {
                        continue;
                    }

                    heap.Set(px, py, far > edge - 0.2 ? Brass[0] : far < 1.6 ? Brass[0] : y < -x / 2 ? Brass[tone + 1] : Brass[tone - 1]);
                }
            }
        }

        Wheel(7, 10, 5, 3);
        Wheel(18, 11, 4, 4);
        Wheel(13, 6, 4, 5);
        Png.Write("Assets/Props/Gears.png", heap);
    }

    // The tower as it is seen from the village, the door out of it from within and the rope down from its top.
    private static void Entrances()
    {
        Image tower = new(96, 232);
        for (int y = 52; y < 232; y++)
        {
            for (int x = 8; x < 88; x++)
            {
                uint brick = Brick(x, y, 96, Stone, 3);

                // Rounded by the light, which falls from the left.
                tower.Set(x, y, x < 20 ? Frost.Mix(brick, Stone[6], 0.18) : x > 68 ? Frost.Mix(brick, Line, 0.35) : brick);
            }
        }

        Fill(tower, 7, 52, 1, 180, Line);
        Fill(tower, 88, 52, 1, 180, Line);

        // The parapet, and a steep roof the color of slate at dusk.
        Slab(tower, 2, 46, 92, 9, Stone, 4);
        foreach (int x in new[] { 2, 16, 30, 43, 57, 71, 85 })
        {
            Slab(tower, x, 38, 9, 9, Stone, 4);
        }

        uint[] roof = [0xFF140D1E, 0xFF2A1C42, 0xFF3E2A62, 0xFF553A86];
        for (int y = 0; y < 38; y++)
        {
            int wide = 3 + (y * 70 / 38);
            int left = 48 - (wide / 2);
            Fill(tower, left, y, wide, 1, y % 6 == 5 ? roof[1] : roof[2]);
            Fill(tower, left + 1, y, Math.Max(wide / 5, 0), 1, roof[3]);
            tower.Set(left, y, roof[0]);
            tower.Set(left + wide - 1, y, roof[0]);
        }

        // A bell in the belfry, and slits below it.
        Slab(tower, 34, 62, 28, 34, Stone, 4);
        Fill(tower, 38, 66, 20, 28, Line);
        for (int row = 0; row < 14; row++)
        {
            int wide = row < 3 ? 4 + (row * 2) : row < 11 ? 10 : 12 + ((row - 11) * 2);
            Fill(tower, 48 - (wide / 2), 72 + row, wide, 1, Brass[3]);
            Fill(tower, 48 - (wide / 2) + 2, 72 + row, 2, 1, Brass[5]);
        }

        foreach (int top in new[] { 112, 146 })
        {
            Slab(tower, 43, top, 10, 22, Stone, 4);
            Fill(tower, 46, top + 3, 4, 16, Line);
        }

        Arch(tower, 32, 184);
        Png.Write("Assets/Props/SpireTower.png", tower);

        Image door = new(36, 50);
        Arch(door, 2, 2);
        Png.Write("Assets/Props/SpireDoor.png", door);

        // A knotted rope, long enough to run up out of sight.
        Image rope = new(8, 192);
        for (int y = 0; y < 192; y++)
        {
            bool knot = y % 32 is >= 26 and < 31;
            int left = knot ? 1 : 2;
            int wide = knot ? 6 : 4;
            Fill(rope, left, y, wide, 1, Wood[0]);
            Fill(rope, left + 1, y, wide - 2, 1, (y / 2) % 2 == 0 ? Wood[5] : Wood[3]);
        }

        Png.Write("Assets/Props/Rope.png", rope);
    }

    // A round-headed doorway thirty-two pixels wide and forty-eight tall, with planks in it.
    private static void Arch(Image picture, int left, int top)
    {
        // The crown of the arch's stonework rises two pixels above the doorway.
        for (int y = -2; y < 48; y++)
        {
            for (int x = -2; x < 34; x++)
            {
                double far = Math.Sqrt(Math.Pow(x - 15.5, 2) + Math.Pow(Math.Min(y - 16, 0), 2));
                int px = left + x;
                if (far > 18 || px < 0 || px >= picture.Width)
                {
                    continue;
                }

                picture.Set(px, top + y, far > 17 ? Line : far > 13 ? (y % 9 == 8 ? Stone[2] : Stone[5]) : far > 12 ? Line : x % 6 == 3 ? Wood[1] : Wood[3]);
            }
        }

        Fill(picture, left + 4, top + 20, 23, 3, Iron[2]);
        Fill(picture, left + 4, top + 38, 23, 3, Iron[2]);
        Slab(picture, left + 21, top + 28, 4, 4, Brass, 3);
    }

    // A goblin: the snow imp's shape in green skin and a leather jerkin, with a lit bomb where the snowball was and
    // a smear of soot where it melted.
    private static void Sapper()
    {
        Image imp = Png.Read("Assets/Enemies/Imp.png");
        (int Column, int X, int Y)[] held = [(0, 15, 24), (1, 12, 20), (2, 15, 13)];
        Image sheet = Frost.Repaint(imp, (x, y, pixel) =>
        {
            (double hue, double saturation, double value) = Frost.Shade(pixel);
            bool spent = y >= 144 && x >= 192;
            foreach ((int column, int middleX, int middleY) in held)
            {
                double far = Math.Sqrt(Math.Pow(x - ((column * 48) + middleX), 2) + Math.Pow(y - (96 + middleY), 2));
                if (far <= 4.6)
                {
                    int across = x - ((column * 48) + middleX);
                    int down = y - (96 + middleY);
                    return value < 0.2 || far > 3.9 ? Line : across is -2 or -1 && down is -2 or -1 ? Iron[5] : across + down > 2 ? Iron[1] : Iron[2];
                }
            }

            if (value < 0.15)
            {
                return Goblin[0];
            }

            if (spent)
            {
                return value > 0.9 ? Iron[3] : value > 0.7 ? Iron[2] : Iron[1];
            }

            // Eyes and the fang stay white.
            if (value > 0.97 && saturation < 0.12)
            {
                return pixel;
            }

            return hue > 0.575 && saturation < 0.4 && value > 0.7 ? Frost.Step(Wood, value - 0.08) : Frost.Step(Goblin, value);
        });

        // A spark on each bomb's fuse.
        foreach ((int column, int middleX, int middleY) in held)
        {
            int x = (column * 48) + middleX;
            int y = 96 + middleY;
            sheet.Set(x + 1, y - 5, Wood[5]);
            sheet.Set(x + 2, y - 6, 0xFFFFE268);
            sheet.Set(x + 3, y - 7, 0xFFFF8A26);
            sheet.Set(x + 1, y - 7, 0xFFFF8A26);
        }

        Png.Write("Assets/Enemies/Sapper.png", sheet);
    }

    // The golem's shape cast in brass, its moss turned to verdigris and a fire where its cold light was.
    private static void Warden()
    {
        Image golem = Png.Read("Assets/Enemies/Golem.png");
        Png.Write("Assets/Enemies/Warden.png", Frost.Repaint(golem, (_, _, pixel) =>
        {
            (double hue, double saturation, double value) = Frost.Shade(pixel);
            if (hue is > 0.42 and < 0.55 && saturation > 0.45)
            {
                return value > 0.75 ? 0xFFFFB04A : value > 0.45 ? 0xFFE0481E : 0xFF8A2414;
            }

            if (hue is > 0.2 and < 0.35 && saturation > 0.35)
            {
                return value > 0.52 ? 0xFF63B49A : 0xFF3E7E72;
            }

            return value < 0.12 ? Brass[0] : Frost.Step(Brass, Math.Min(value * 1.12, 0.99));
        }));
    }

    // The watchwarden: the miner in a faded blue coat, grey of beard.
    private static void Ansel()
    {
        Image miner = Png.Read("Assets/Characters/Miner.png");
        uint[] coat = [0xFF0C0B14, 0xFF1A1B30, 0xFF262C4C, 0xFF36416A, 0xFF4A5A8A, 0xFF6C80AC, 0xFF9CAED0];
        int head = Enumerable.Range(0, miner.Height).First(y => Enumerable.Range(0, 64).Any(x => miner.Alpha(x, y) != 0));
        Png.Write("Assets/Characters/Ansel.png", Frost.Repaint(miner, (x, y, pixel) =>
        {
            (double hue, double saturation, double value) = Frost.Shade(pixel);
            if (value < 0.1 || (value > 0.85 && saturation > 0.55))
            {
                return pixel;
            }

            if (hue is > 0.07 and < 0.13 && saturation is > 0.3 and < 0.55 && value > 0.72 && y < head + 18)
            {
                return Frost.Step(Iron, Math.Min(value + 0.05, 0.99));
            }

            return y < head + 17 && saturation < 0.6 && value > 0.72 ? pixel : Frost.Step(coat, Math.Min(value + 0.06, 0.99));
        }));
    }

    private static void Icons(string path)
    {
        Image old = Png.Read(path);
        Image sheet = new(59 * 18, 18);
        sheet.Paste(old.Crop(0, 0, 57 * 18, 18), 0, 0);
        Dictionary<char, uint> colors = new()
        {
            ['#'] = Line, ['d'] = Brass[2], ['b'] = Brass[4], ['B'] = Brass[5], ['Y'] = Brass[6],
            ['s'] = 0xFF3E6EA8, ['S'] = 0xFF6AA6D8, ['p'] = 0xFFB4E0F4, ['w'] = 0xFFF6FCFF, ['q'] = 0xFFD8C8A0,
        };
        string[][] icons =
        [
            [
                "..................",
                ".......####.......",
                "...##..#YB#..##...",
                "..#YB###BB###Bb#..",
                "..#BBYBBBBBBbbb#..",
                "...#YBBbbbbbbb#...",
                "..##BBb####bbd##..",
                ".#YBBb#....#bbbd#.",
                ".#BBBb#....#bbdd#.",
                "..##Bbb####bbd##..",
                "...#bbbbbbbbbd#...",
                "..#bbbbbbbbdddd#..",
                "..#bd###bd###dd#..",
                "...##..#bd#..##...",
                ".......####.......",
                "..................",
                "..................",
                "..................",
            ],
            [
                "..................",
                "............####..",
                "..........##wwp#..",
                ".........#wwppS#..",
                "........#wppqSS#..",
                ".......#wppqSSs#..",
                "......#wppqSSs#...",
                ".....#wppqpSs##...",
                ".....#ppqppSs#....",
                "....#ppqpSSs#.....",
                "....#pqpSSs##.....",
                "....#qpSSs#.......",
                "...#qSss##........",
                "...#q###..........",
                "..#q#.............",
                "..#q#.............",
                "..##..............",
                "..................",
            ],
        ];
        for (int i = 0; i < icons.Length; i++)
        {
            for (int y = 0; y < 18; y++)
            {
                for (int x = 0; x < 18; x++)
                {
                    if (colors.TryGetValue(icons[i][y][x], out uint color))
                    {
                        sheet.Set(((57 + i) * 18) + x, y, color);
                    }
                }
            }
        }

        Png.Write(path, sheet);
    }
}

// The Ashlands: the mountains, forests, ground and growing things burnt over, lava, the cinder hound (the frost wolf
// gone to coals), the pyre imp (the snow imp reddened), the Slag Colossus (the golem of black rock with fire in its
// joints) and Orla (the baker gone sooty) made from art already here, and the flame vent and its fire, the wayside
// shrine and the newer icons drawn from scratch.
internal static class Ash
{
    private static readonly uint Line = 0xFF0E090B;

    // Darkest to lightest: burnt rock and wood, drifted ash, and what still glows.
    private static readonly uint[] Basalt = [0xFF0E090B, 0xFF1A1316, 0xFF271D20, 0xFF372A2C, 0xFF4A3A3A, 0xFF63504C, 0xFF856E66];

    private static readonly uint[] Cinders = [0xFF161214, 0xFF2E282A, 0xFF474042, 0xFF625A5A, 0xFF827876, 0xFFA69C96, 0xFFCAC0B6];

    private static readonly uint[] Glow = [0xFF2A0C08, 0xFF5C160C, 0xFF9A2A0E, 0xFFD24A12, 0xFFF4781C, 0xFFFFB438, 0xFFFFE890];

    public static void Make()
    {
        Ground();
        Lava();
        Growth();
        Landscape();
        Hound();
        Imp();
        Colossus();
        Orla();
        Vent();
        Eruption();
        Shrine();
        Icons("Assets/Items/Icons.png");
    }

    // The same atlas as the grass, with drifted ash for turf over black rock.
    private static void Ground()
    {
        Image turf = Png.Read("Assets/Terrain/Terrain.png");
        Png.Write("Assets/Terrain/Ash.png", Frost.Repaint(turf, (x, y, pixel) =>
        {
            (double hue, double saturation, double value) = Frost.Shade(pixel);
            if (y < 32 && hue is > 0.17 and < 0.5 && saturation > 0.3)
            {
                // A coal still alight here and there.
                if (((x * 7) + (y * 13)) % 41 == 0)
                {
                    return Glow[4];
                }

                return value > 0.8 ? Cinders[5] : value > 0.62 ? Cinders[4] : value > 0.45 ? Cinders[3] : Cinders[2];
            }

            // The planks are charred.
            if (y >= 128)
            {
                return Frost.Mix(pixel, 0xFF1C1214, value > 0.14 ? 0.55 : 0);
            }

            return value < 0.07 ? Line : Frost.Mix(pixel, value > 0.3 ? 0xFF54343A : 0xFF120C10, 0.6);
        }));
    }

    private static void Lava()
    {
        Image water = Png.Read("Assets/Terrain/Water.png");
        Png.Write("Assets/Terrain/Lava.png", Frost.Repaint(water, (_, _, pixel) =>
        {
            double value = Frost.Shade(pixel).Value;
            return value > 0.85 ? Glow[6] : value > 0.7 ? Glow[5] : value > 0.55 ? Glow[4] : value > 0.4 ? Glow[3] : value > 0.25 ? Glow[2] : Glow[1];
        }));
    }

    private static uint Charred(uint pixel)
    {
        double value = Frost.Shade(pixel).Value;
        return value < 0.1 ? Line : Frost.Step(Basalt, value);
    }

    private static void Growth()
    {
        foreach ((string from, string to) in new[] { ("DeadTree", "AshDeadTree"), ("Rock", "AshRock"), ("RockPile", "AshRockPile"), ("Signpost", "AshSignpost") })
        {
            Image picture = Frost.Repaint(Png.Read($"Assets/Props/{from}.png"), (_, _, pixel) => Charred(pixel));
            Settle(picture);
            Png.Write($"Assets/Props/{to}.png", picture);
        }

        Image grass = Png.Read("Assets/Props/TallGrass.png");
        Png.Write("Assets/Props/AshGrass.png", Frost.Repaint(grass, (_, y, pixel) =>
        {
            double value = Frost.Shade(pixel).Value;
            return value < 0.12 ? Line : y < grass.Height / 3 && value > 0.5 ? Glow[3] : Frost.Mix(Frost.Step(Cinders, value), 0xFF4A2C1E, 0.35);
        }));

        // Emberbloom is moonflower's shape gone the color of a banked fire.
        Png.Write("Assets/Props/Emberbloom.png", Frost.Repaint(Png.Read("Assets/Props/Moonflower.png"), (_, _, pixel) =>
        {
            (double hue, double _, double value) = Frost.Shade(pixel);
            return value < 0.12 ? Line
                : hue is > 0.17 and < 0.45 ? Frost.Step(Basalt, value)
                : value > 0.95 ? Glow[5] : value > 0.7 ? Glow[4] : value > 0.5 ? Glow[3] : Glow[1];
        }));

        // The ore of the iron vein gone to black glass.
        uint[] glass = [0xFF0A0710, 0xFF161020, 0xFF241A36, 0xFF362850, 0xFF53406E, 0xFF8A74AA, 0xFFE0D2F4];
        Png.Write("Assets/Props/ObsidianVein.png", Frost.Repaint(Png.Read("Assets/Props/IronVein.png"), (_, _, pixel) =>
        {
            (double _, double saturation, double value) = Frost.Shade(pixel);
            return value < 0.1 ? Line : saturation > 0.3 ? Frost.Step(glass, Math.Min(value + 0.15, 1)) : Frost.Step(Basalt, value);
        }));
    }

    // Ash lies on whatever faces the sky: the first pixel under each upper edge, inside any dark outline.
    private static void Settle(Image picture)
    {
        Image before = picture.Crop(0, 0, picture.Width, picture.Height);
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                if (before.Alpha(x, y) != 0 && before.Alpha(x, y - 1) == 0)
                {
                    int at = before.Get(x, y) == Line ? y + 1 : y;
                    if (before.Alpha(x, at) != 0 && before.Get(x, at) != Line)
                    {
                        picture.Set(x, at, Cinders[4]);
                    }
                }
            }
        }
    }

    private static void Landscape()
    {
        Image mountains = Png.Read("Assets/Backgrounds/Mountains.png");
        Image burnt = Frost.Repaint(mountains, (_, _, pixel) => Frost.Mix(pixel, 0xFF5A3438, 0.66));
        Volcano(burnt, 536, 26, 190);
        Png.Write("Assets/Backgrounds/AshMountains.png", burnt);

        Image far = Png.Read("Assets/Backgrounds/ForestFar.png");
        Image low = new(far.Width, far.Height);
        for (int y = 34; y < far.Height; y++)
        {
            for (int x = 0; x < far.Width; x++)
            {
                if (far.Alpha(x, y - 34) != 0)
                {
                    low.Set(x, y, Frost.Mix(far.Get(x, y - 34), 0xFF3C2428, 0.75));
                }
            }
        }

        Png.Write("Assets/Backgrounds/AshForestFar.png", low);
        Png.Write("Assets/Backgrounds/AshForestNear.png", Burnt());
        Smoke("Assets/Backgrounds/Sky.png", "Assets/Backgrounds/AshSky.png");
        Smoke("Assets/Backgrounds/Clouds.png", "Assets/Backgrounds/AshClouds.png");
    }

    // The blue sky gone to smoke: each shade keeps its lightness and takes the color of ash lit from below.
    private static void Smoke(string from, string to)
    {
        uint[] smoke = [0xFF2A2028, 0xFF46303A, 0xFF6A4348, 0xFF945A52, 0xFFBC7A62, 0xFFDCA484];
        Png.Write(to, Frost.Repaint(Png.Read(from), (_, _, pixel) =>
        {
            double light = ((0.3 * (pixel & 255)) + (0.59 * ((pixel >> 8) & 255)) + (0.11 * ((pixel >> 16) & 255))) / 255;
            double along = Math.Clamp((light - 0.3) / 0.55, 0, 1) * (smoke.Length - 1);
            int below = Math.Min((int)along, smoke.Length - 2);
            return Frost.Mix(smoke[below], smoke[below + 1], along - below);
        }));
    }

    // A cone that stands over the other peaks, with fire at its lip and running down it.
    private static void Volcano(Image scene, int middle, int top, int foot)
    {
        for (int y = top; y < scene.Height; y++)
        {
            int half = 14 + (int)((y - top) * 0.82) + (int)Math.Round((2 * Math.Sin(y / 5.0)) + Math.Sin(y / 2.3));
            for (int x = middle - half; x <= middle + half; x++)
            {
                if (y >= foot && scene.Alpha((x + scene.Width) % scene.Width, y) != 0)
                {
                    continue;
                }

                uint rock = x < middle - (half / 5) ? 0xFF4A2C32 : x < middle + (half / 2) ? 0xFF3A222A : 0xFF2C1A22;
                scene.Set((x + scene.Width) % scene.Width, y, rock);
            }
        }

        for (int x = middle - 12; x <= middle + 12; x++)
        {
            scene.Set(x, top, Glow[5]);
            scene.Set(x, top + 1, Glow[4]);
            scene.Set(x, top + 2, Glow[2]);
        }

        foreach ((int start, int length, int lean) in new[] { (-7, 66, -1), (3, 104, 1), (9, 38, 1) })
        {
            for (int step = 0; step < length; step++)
            {
                int x = middle + start + (lean * step / 3) + (int)Math.Round(2 * Math.Sin(step / 7.0));
                scene.Set(x, top + 2 + step, step < length / 2 ? Glow[4] : Glow[2]);
                scene.Set(x + 1, top + 2 + step, step < length / 2 ? Glow[3] : Glow[1]);
            }
        }
    }

    // The nearer wood has burnt: bare black trunks stand out of a bank of clinker with coals still in it. It meets
    // itself at the sides.
    private static Image Burnt()
    {
        Image near = Png.Read("Assets/Backgrounds/ForestNear.png");
        Image tree = Png.Read("Assets/Props/DeadTree.png");
        Image rocks = Png.Read("Assets/Props/RockPile.png");
        Image scene = new(near.Width, near.Height);
        void Stand(Image picture, int left, int foot, bool turned, uint dark, uint light)
        {
            for (int y = 0; y < picture.Height; y++)
            {
                for (int x = 0; x < picture.Width; x++)
                {
                    int sx = turned ? picture.Width - 1 - x : x;
                    int py = foot - picture.Height + y;
                    if (picture.Alpha(sx, y) != 0 && py >= 0 && py < scene.Height)
                    {
                        scene.Set((left + x + scene.Width) % scene.Width, py, Frost.Shade(picture.Get(sx, y)).Value > 0.3 ? light : dark);
                    }
                }
            }
        }

        // Those further back are paler.
        foreach ((int x, int foot, bool turned) in new[] { (40, 128, false), (230, 118, true), (410, 132, true), (580, 120, false), (770, 126, true), (940, 116, false) })
        {
            Stand(tree, x, foot, turned, 0xFF382428, 0xFF422A2C);
        }

        foreach ((int x, int foot, bool turned) in new[] { (-20, 142, true), (140, 152, false), (330, 136, false), (500, 150, true), (680, 140, true), (850, 154, false) })
        {
            Stand(tree, x, foot, turned, 0xFF1E1216, 0xFF281A1C);
        }

        for (int x = 0; x < near.Width; x++)
        {
            int top = 134 + (int)Math.Round((5 * Math.Sin(x * Math.Tau * 17 / near.Width)) + (3 * Math.Sin(x * Math.Tau * 53 / near.Width)));
            for (int y = top; y < near.Height; y++)
            {
                int from = Math.Min(y + 40, near.Height - 1 - ((near.Height - 1 - y) % 24));
                double value = Frost.Shade(near.Get(x, from)).Value;
                bool coal = y > top + 3 && ((x * 31) + (y * 57)) % 251 == 0;
                scene.Set(x, y, coal ? Glow[3] : value > 0.36 ? 0xFF2E2022 : value > 0.24 ? 0xFF23181C : 0xFF191014);
            }
        }

        for (int i = 0; i < 11; i++)
        {
            Stand(rocks, (i * 94) + ((i * i * 11) % 37), 154 + ((i * 7) % 12), i % 2 == 0, 0xFF150D11, 0xFF2A1C1E);
        }

        return scene;
    }

    // The frost wolf with its silver burnt to charcoal, and what was white on it glowing.
    private static void Hound()
    {
        Png.Write("Assets/Enemies/CinderHound.png", Frost.Repaint(Png.Read("Assets/Enemies/FrostWolf.png"), (_, _, pixel) =>
        {
            double value = Frost.Shade(pixel).Value;
            return value < 0.14 ? Line
                : value > 0.88 ? Glow[5]
                : value > 0.74 ? Glow[4]
                : value > 0.62 ? 0xFF5A4640
                : value > 0.48 ? 0xFF44342F
                : value > 0.32 ? 0xFF302422
                : 0xFF1E1618;
        }));
    }

    // The snow imp reddened, its snowball a live coal and what is left of it a heap of ash.
    private static void Imp()
    {
        Png.Write("Assets/Enemies/PyreImp.png", Frost.Repaint(Png.Read("Assets/Enemies/Imp.png"), (x, y, pixel) =>
        {
            (double _, double saturation, double value) = Frost.Shade(pixel);
            if (value < 0.2)
            {
                return Line;
            }

            if (saturation < 0.12 && value > 0.8)
            {
                // The last frames of the bottom row are its remains.
                return y >= 144 && x >= 144 ? Cinders[4] : Glow[6];
            }

            if (saturation < 0.32 && value > 0.7)
            {
                return y >= 144 && x >= 144 ? Cinders[3] : Glow[5];
            }

            return value > 0.84 ? Glow[4] : value > 0.66 ? Glow[3] : value > 0.46 ? Glow[2] : Glow[1];
        }));
    }

    // The golem of black rock, its moss and heart turned to fire and the seams between its boulders running with it.
    private static void Colossus()
    {
        Image golem = Png.Read("Assets/Enemies/Golem.png");
        Image sheet = Frost.Repaint(golem, (x, y, pixel) =>
        {
            (double hue, double saturation, double value) = Frost.Shade(pixel);
            if (saturation > 0.3 && value > 0.4)
            {
                return hue is > 0.08 and < 0.2 ? Glow[6] : value > 0.7 ? Glow[5] : Glow[4];
            }

            // A dark line with rock on every side is a seam.
            if (value < 0.2)
            {
                bool inside = true;
                for (int dy = -2; dy <= 2 && inside; dy++)
                {
                    for (int dx = -2; dx <= 2 && inside; dx++)
                    {
                        inside = golem.Alpha(x + dx, y + dy) != 0;
                    }
                }

                return inside ? (y % 96 > 64 ? Glow[2] : Glow[3]) : Line;
            }

            return value > 0.62 ? Basalt[5] : value > 0.5 ? Basalt[4] : value > 0.38 ? Basalt[3] : value > 0.28 ? Basalt[2] : Basalt[1];
        });
        for (int row = 0; row < sheet.Height / 96; row++)
        {
            for (int column = 0; column < sheet.Width / 96; column++)
            {
                Spikes(golem, sheet, column * 96, row * 96);
            }
        }

        Png.Write("Assets/Enemies/Colossus.png", sheet);
    }

    // Shards of black glass standing off its shoulders, placed from its head so that a raised fist does not carry
    // them off. Once it has gone down they are lost in the rubble.
    private static void Spikes(Image golem, Image sheet, int left, int top)
    {
        List<(int X, int Y)> eyes = [];
        for (int y = 0; y < 96; y++)
        {
            for (int x = 0; x < 96; x++)
            {
                if (golem.Alpha(left + x, top + y) != 0 && Frost.Shade(golem.Get(left + x, top + y)) is (> 0.08 and < 0.2, > 0.3, > 0.4))
                {
                    eyes.Add((x, y));
                }
            }
        }

        // Flinching it shuts its eyes but is still upright, and they are placed from the crown of its head instead.
        int crown = Enumerable.Range(0, 96).FirstOrDefault(y => Enumerable.Range(0, 96).Any(x => golem.Alpha(left + x, top + y) != 0), 96);
        if (eyes.Count == 0 && crown > 34)
        {
            return;
        }

        int face = eyes.Count > 0 ? eyes.Max(eye => eye.X) : Enumerable.Range(0, 96).Last(x => golem.Alpha(left + x, top + crown + 4) != 0) - 4;
        int level = eyes.Count > 0 ? eyes.Min(eye => eye.Y) : crown + 9;
        foreach ((int back, int length) in new[] { (28, 9), (21, 15), (13, 11) })
        {
            int x = face - back;
            int root = Enumerable.Range(level + 3, 96 - level - 3).FirstOrDefault(y => x >= 0 && golem.Alpha(left + x, top + y) != 0, 96);
            if (root >= 96)
            {
                continue;
            }

            for (int step = 0; step < length + 3 && root + 2 - step >= 0; step++)
            {
                int y = root + 2 - step;
                int half = Math.Max((length + 2 - step) / 4, 0);
                int middle = x - (step / 3);
                sheet.Set(left + middle - half - 1, top + y, Line);
                sheet.Set(left + middle + half + 1, top + y, Line);
                for (int across = -half; across <= half; across++)
                {
                    sheet.Set(left + middle + across, top + y, across < 0 ? 0xFF53406E : across == 0 ? 0xFF362850 : 0xFF241A36);
                }
            }

            sheet.Set(left + x - ((length + 3) / 3), top + Math.Max(root - length - 1, 0), Line);
        }
    }

    // The baker gone sooty: a dark kerchief, a leather apron and a basket of coals.
    private static void Orla()
    {
        Image baker = Png.Read("Assets/Characters/Baker.png");
        Png.Write("Assets/Characters/Orla.png", Frost.Repaint(baker, (_, y, pixel) =>
        {
            (double hue, double saturation, double value) = Frost.Shade(pixel);
            if (value < 0.14)
            {
                return pixel;
            }

            // Kerchief above, apron below.
            if (saturation < 0.24 && value > 0.45)
            {
                return y % 64 < 30
                    ? (value > 0.75 ? 0xFFB8452E : value > 0.6 ? 0xFF96321E : 0xFF6E2418)
                    : (value > 0.75 ? 0xFF8A6A4E : value > 0.6 ? 0xFF6E523C : 0xFF503A2C);
            }

            // The dress.
            if (hue is > 0.16 and < 0.45)
            {
                return Frost.Step(Cinders, value);
            }

            // The loaves in the basket.
            if (hue is > 0.06 and < 0.13 && saturation > 0.5 && value > 0.4 && y % 64 is > 26 and < 46)
            {
                return value > 0.65 ? Glow[3] : 0xFF2A2022;
            }

            return Frost.Mix(pixel, 0xFF2A1A18, 0.12);
        }));
    }

    // A low ring of clinker round a throat with fire in it, 24 by 10.
    private static void Vent()
    {
        Image vent = new(24, 10);
        for (int y = 0; y < 10; y++)
        {
            int half = y < 2 ? 6 + y : Math.Min(7 + y, 11);
            for (int x = 12 - half; x < 12 + half; x++)
            {
                bool edge = y == 0 || x == 12 - half || x == 11 + half || y == 9;
                vent.Set(x, y, edge ? Line : x < 10 ? Basalt[4] : x < 17 ? Basalt[3] : Basalt[2]);
            }
        }

        for (int x = 7; x < 17; x++)
        {
            vent.Set(x, 1, x is 7 or 16 ? Glow[2] : Glow[4]);
            vent.Set(x, 2, x is < 9 or > 14 ? Glow[1] : Glow[5]);
            if (x is > 8 and < 15)
            {
                vent.Set(x, 3, Glow[2]);
            }
        }

        foreach ((int x, int y) in new[] { (4, 6), (5, 7), (18, 5), (19, 6), (11, 6) })
        {
            vent.Set(x, y, Glow[2]);
        }

        Png.Write("Assets/Props/FlameVent.png", vent);
    }

    // Six cells of 24 by 56, standing on the bottom edge: four of the column in full spate and two of it sputtering.
    private static void Eruption()
    {
        Image sheet = new(6 * 24, 56);
        for (int frame = 0; frame < 6; frame++)
        {
            int tall = frame < 4 ? 50 + ((frame * 3) % 5) : 9 + (3 * (frame - 4));
            int wide = frame < 4 ? 8 : 5;
            for (int up = 0; up < tall; up++)
            {
                double along = (double)up / tall;
                double sway = Math.Sin((up / 5.0) + (frame * 1.7)) * 2 * along;
                double half = wide * (1 - (along * along * 0.8)) + Math.Sin((up / 3.0) - (frame * 2.1));
                for (int x = 0; x < 24; x++)
                {
                    double off = Math.Abs(x - 11.5 - sway);
                    if (off > half || (along > 0.8 && ((x + up + frame) % 3) == 0))
                    {
                        continue;
                    }

                    double heat = (off / Math.Max(half, 1)) + (along * 0.6);
                    uint color = heat < 0.35 ? Glow[6] : heat < 0.65 ? Glow[5] : heat < 0.95 ? Glow[4] : heat < 1.2 ? Glow[3] : Glow[2];
                    sheet.Set((frame * 24) + x, 55 - up, color);
                }
            }

            // Sparks flung clear.
            for (int spark = 0; spark < (frame < 4 ? 5 : 2); spark++)
            {
                int x = 3 + (((spark * 7) + (frame * 5)) % 18);
                int up = Math.Min(tall - 4 + (((spark * 11) + (frame * 3)) % 9), 55);
                sheet.Set((frame * 24) + x, 55 - Math.Max(up, 3), Glow[5]);
            }
        }

        Png.Write("Assets/Effects/Eruption.png", sheet);
    }

    // A weathered stone with a bowl cut in its face, two cells of 24 by 44: quiet and kindled.
    private static void Shrine()
    {
        uint[] stone = [0xFF0F0E14, 0xFF26242E, 0xFF3C3A46, 0xFF565460, 0xFF74727C, 0xFF989690, 0xFFBEBCB0];
        Image sheet = new(48, 44);
        for (int frame = 0; frame < 2; frame++)
        {
            int left = frame * 24;
            void Block(int x, int y, int width, int height)
            {
                for (int down = 0; down < height; down++)
                {
                    for (int across = 0; across < width; across++)
                    {
                        bool edge = across == 0 || across == width - 1 || down == 0 || down == height - 1;
                        uint color = edge ? stone[0] : across < width / 3 ? stone[5] : across < (width * 2) / 3 ? stone[4] : stone[3];
                        sheet.Set(left + x + across, y + down, color);
                    }
                }
            }

            Block(2, 39, 20, 5);
            Block(5, 35, 14, 5);
            Block(7, 11, 10, 25);
            Block(5, 7, 14, 5);
            Block(8, 3, 8, 5);
            Block(10, 1, 4, 3);

            // The hollow, and what burns in it once it has been prayed at.
            for (int y = 18; y < 27; y++)
            {
                for (int x = 9; x < 15; x++)
                {
                    bool corner = y == 18 && (x == 9 || x == 14);
                    if (!corner)
                    {
                        sheet.Set(left + x, y, stone[1]);
                    }
                }
            }

            (int X, int Y, uint Quiet, uint Lit)[] flame =
            [
                (11, 25, stone[2], 0xFFFFE890), (12, 25, stone[2], 0xFFFFE890), (10, 25, stone[2], 0xFFF4781C), (13, 25, stone[2], 0xFFF4781C),
                (11, 24, stone[1], 0xFFFFE890), (12, 24, stone[1], 0xFFFFB438), (11, 23, stone[1], 0xFFFFB438), (12, 22, stone[1], 0xFFF4781C),
                (11, 22, stone[1], 0xFFFFB438), (11, 20, stone[1], 0xFFF4781C),
            ];
            foreach ((int x, int y, uint quiet, uint lit) in flame)
            {
                sheet.Set(left + x, y, frame == 1 ? lit : quiet);
            }

            // Moss on the shoulders and a few worn marks.
            foreach ((int x, int y) in new[] { (6, 8), (7, 8), (8, 8), (6, 9), (8, 12), (3, 40), (4, 40), (19, 40), (18, 36) })
            {
                sheet.Set(left + x, y, 0xFF5E7032);
            }

            foreach ((int x, int y) in new[] { (10, 15), (13, 15), (11, 30), (12, 31), (10, 32) })
            {
                sheet.Set(left + x, y, frame == 1 ? 0xFF8AD8D0 : stone[2]);
            }
        }

        Png.Write("Assets/Props/Shrine.png", sheet);
    }

    // Emberbloom, obsidian, the cinder pelt, the slag heart, the draught against fire and the Salamander Scale go after
    // the icons already there.
    private static void Icons(string path)
    {
        Image old = Png.Read(path);
        Image sheet = new(89 * 18, 18);
        sheet.Paste(old.Crop(0, 0, 83 * 18, 18), 0, 0);
        Dictionary<char, uint> colors = new()
        {
            ['#'] = Line, ['r'] = Glow[2], ['o'] = Glow[3], ['O'] = Glow[4], ['y'] = Glow[5], ['Y'] = Glow[6],
            ['d'] = Basalt[2], ['b'] = Basalt[4], ['B'] = Basalt[6], ['v'] = 0xFF362850, ['V'] = 0xFF53406E, ['p'] = 0xFFA890C8,
            ['w'] = 0xFFF4ECFF, ['k'] = 0xFFB9D6DE, ['c'] = 0xFF8A5A2E, ['g'] = Cinders[3], ['G'] = Cinders[5],
        };
        string[][] icons =
        [
            [
                "..................",
                ".......####.......",
                "......#OyyO#......",
                "...###oyYYyo###...",
                "..#OyO#oyyo#OyO#..",
                "..#oYyo#oo#oyYo#..",
                "...#oro#rr#oro#...",
                "....###.##.###....",
                ".......#bb#.......",
                "..##...#bd#...##..",
                ".#bB#..#bd#..#Bb#.",
                ".#dbB#.#bd#.#Bbd#.",
                "..#dbB##bd##Bbd#..",
                "...##ddbbbbdd##...",
                ".....##dddd##.....",
                ".......####.......",
                "..................",
                "..................",
            ],
            [
                "..................",
                ".........##.......",
                "........#pw#......",
                ".......#VpwV#.....",
                ".......#VpVv#.....",
                "......#VVpVvv#....",
                "...#..#VpVVvv#....",
                "..#p#.#VpVVvv#.#..",
                "..#Vp##pVVVvv##p#.",
                ".#VVpv#pVVvvv#Vpv#",
                ".#VpVvv#VVvv#VVvv#",
                ".#VVvvv#Vvvv#Vvvv#",
                "..#vvv#vvvvv#vvv#.",
                "...###########o#..",
                "..................",
                "..................",
                "..................",
                "..................",
            ],
            [
                "..................",
                "...##........##...",
                "..#bBb#....#bBb#..",
                "..#bbbb####bbbb#..",
                "...#bbbbbbbbbb#...",
                "...#dbbobbobbd#...",
                "....#bbbbbbbb#....",
                "....#bbboobbb#....",
                "....#dbbbbbbd#....",
                "....#bbobbobb#....",
                "...#bbbbbbbbbb#...",
                "..#bBb#dbbd#bBb#..",
                "..#dd#.#dd#.#dd#..",
                "..###..#oo#..###..",
                "........##........",
                "..................",
                "..................",
                "..................",
            ],
            [
                "..................",
                "..................",
                ".....######.......",
                "....#bBBbbb###....",
                "...#bBbbobbbbb#...",
                "..#bbbbooObbbbd#..",
                "..#bboOOyyobbdd#..",
                ".#bbbOyYYyOobdd#..",
                ".#bbooyYYyOoood#..",
                ".#dbbbOyyOObbdd#..",
                "..#dbbooOobbbd#...",
                "..#ddbbbobbddd#...",
                "...#dddbobddd#....",
                "....####d####.....",
                "........#.........",
                "..................",
                "..................",
                "..................",
            ],
            [
                "..................",
                "......######......",
                "......#cccc#......",
                ".......#kk#.......",
                ".......#kk#.......",
                "......#kwwk#......",
                ".....#kwkkkk#.....",
                "....#kwooookk#....",
                "...#kwOOOOOOok#...",
                "...#koOyOOOOok#...",
                "...#koOOOOYOok#...",
                "...#koOYOOOOok#...",
                "...#kroOOOOork#...",
                "....#krroorrk#....",
                ".....#kkkkkk#.....",
                "......######......",
                "..................",
                "..................",
            ],
            [
                "..................",
                "........##........",
                ".......#yy#.......",
                "......#yOOo#......",
                ".....#yOOOOo#.....",
                "....#yOOyyOOo#....",
                "...#yOOyOOyOOo#...",
                "...#OOyOOOOyOr#...",
                "...#OOOOyyOOOr#...",
                "...#oOOyOOyOor#...",
                "...#oOyOOOOyor#...",
                "....#oOOOOOor#....",
                ".....#oooorr#.....",
                "......#rrrr#......",
                ".......####.......",
                "..................",
                "..................",
                "..................",
            ],
        ];
        for (int i = 0; i < icons.Length; i++)
        {
            for (int y = 0; y < 18; y++)
            {
                for (int x = 0; x < 18; x++)
                {
                    if (colors.TryGetValue(icons[i][y][x], out uint color))
                    {
                        sheet.Set(((83 + i) * 18) + x, y, color);
                    }
                }
            }
        }

        Png.Write(path, sheet);
    }
}

// The Old Workings: the winch, the boon stone, the timbering, hanging lamp and rail drawn from scratch, Wenna (the
// baker under a miner's cap) made from art already here, and the star iron's and Foreman's Lamp's icons.
internal static class Workings
{
    private static readonly uint Line = 0xFF0F0B0C;

    // Darkest to lightest: old timber, rusted and bright iron, mine rock, brass and lamplight.
    private static readonly uint[] Timber = [0xFF0F0B0C, 0xFF241710, 0xFF3A2619, 0xFF533823, 0xFF704C2E, 0xFF8E643D, 0xFFAC8050];

    private static readonly uint[] Iron = [0xFF0F0B0C, 0xFF242229, 0xFF3A3944, 0xFF545462, 0xFF747688, 0xFF9CA0B2, 0xFFCDD2E0];

    private static readonly uint[] Slate = [0xFF0F0B0C, 0xFF22222A, 0xFF363843, 0xFF4C505C, 0xFF676C78, 0xFF868C96, 0xFFAEB2B8];

    private static readonly uint[] Brass = [0xFF170D06, 0xFF3C260C, 0xFF654212, 0xFF92621A, 0xFFBE8A24, 0xFFE4B438, 0xFFFFE27A];

    public static void Make()
    {
        Winch();
        Stone();
        Brace();
        Lamp();
        Rails();
        Wenna();
        Icons("Assets/Items/Icons.png");
    }

    // A length of squared timber lit from the left, outlined.
    private static void Beam(Image picture, int left, int top, int width, int height, bool upright)
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool edge = x == 0 || y == 0 || x == width - 1 || y == height - 1;
                int across = upright ? x : y;
                int thick = upright ? width : height;
                int tone = across <= thick / 3 ? 5 : across <= (thick * 2) / 3 ? 4 : 3;

                // The grain, broken along the length.
                int along = upright ? y : x;
                if (across == thick / 2 && (along / 5) % 3 == 1)
                {
                    tone = 2;
                }

                picture.Set(left + x, top + y, edge ? Line : Timber[tone]);
            }
        }
    }

    private static void Slant(Image picture, int x, int y, int towardX, int towardY, uint[] ramp)
    {
        int steps = Math.Max(Math.Abs(towardX - x), Math.Abs(towardY - y));
        for (int i = 0; i <= steps; i++)
        {
            int at = x + (int)Math.Round((towardX - x) * (double)i / steps);
            int down = y + (int)Math.Round((towardY - y) * (double)i / steps);
            picture.Set(at - 1, down, Line);
            picture.Set(at, down, ramp[5]);
            picture.Set(at + 1, down, ramp[3]);
            picture.Set(at + 2, down, Line);
        }
    }

    private static void Plate(Image picture, int x, int y)
    {
        for (int down = 0; down < 4; down++)
        {
            for (int across = 0; across < 4; across++)
            {
                bool corner = (across == 0 || across == 3) && (down == 0 || down == 3);
                if (!corner)
                {
                    picture.Set(x + across, y + down, down == 1 && across == 1 ? Iron[5] : Iron[2]);
                }
            }
        }
    }

    // A headframe of two braced legs with a wheel at its head, and the cage hanging by its rope at the foot, 48 by 80.
    private static void Winch()
    {
        Image winch = new(48, 80);
        Slant(winch, 10, 12, 3, 77, Timber);
        Slant(winch, 36, 12, 43, 77, Timber);
        Beam(winch, 4, 9, 40, 7, upright: false);
        Beam(winch, 0, 76, 8, 4, upright: false);
        Beam(winch, 40, 76, 8, 4, upright: false);
        Plate(winch, 8, 10);
        Plate(winch, 36, 10);

        // The wheel, with its spokes.
        for (int y = 0; y < 17; y++)
        {
            for (int x = 15; x < 32; x++)
            {
                double off = Math.Sqrt(((x - 23.5) * (x - 23.5)) + ((y - 8.5) * (y - 8.5)));
                if (off <= 8.5)
                {
                    bool rim = off > 5.5;
                    bool spoke = Math.Abs(x - 23.5) < 1 || Math.Abs(y - 8.5) < 1;
                    if (off > 7.5)
                    {
                        winch.Set(x, y, Line);
                    }
                    else if (rim)
                    {
                        winch.Set(x, y, x + y < 30 ? Iron[5] : Iron[3]);
                    }
                    else if (spoke)
                    {
                        winch.Set(x, y, Iron[2]);
                    }
                }
            }
        }

        // The ropes run down to the cage.
        for (int y = 9; y < 46; y++)
        {
            winch.Set(17, y, y % 3 == 0 ? Timber[4] : Timber[6]);
            winch.Set(30, y, y % 3 == 1 ? Timber[4] : Timber[6]);
        }

        Beam(winch, 11, 44, 26, 5, upright: false);
        foreach (int x in new[] { 12, 20, 25, 33 })
        {
            Beam(winch, x, 48, 3, 28, upright: true);
        }

        Beam(winch, 11, 62, 26, 4, upright: false);
        Beam(winch, 9, 75, 30, 5, upright: false);
        Plate(winch, 12, 45);
        Plate(winch, 32, 45);
        Png.Write("Assets/Props/Winch.png", winch);
    }

    // A leaning stone cut with a sign, two cells of 32 by 36: cold and kindled.
    private static void Stone()
    {
        Image sheet = new(64, 36);
        for (int frame = 0; frame < 2; frame++)
        {
            int left = frame * 32;
            for (int y = 1; y < 36; y++)
            {
                int half = y < 4 ? 4 + y : y < 30 ? 9 : 9 + ((y - 29) / 2);
                int lean = y < 14 ? 1 : 0;
                for (int x = 16 - half + lean; x < 16 + half + lean; x++)
                {
                    bool edge = y == 1 || y == 35 || x == 16 - half + lean || x == 15 + half + lean;
                    int tone = x < 12 ? 5 : x < 20 ? 4 : 3;
                    if (((x * 13) + (y * 7)) % 23 == 0)
                    {
                        tone--;
                    }

                    sheet.Set(left + x, y, edge ? Line : Slate[tone]);
                }
            }

            // A diamond with a stroke through it, and a speck above and below.
            uint lit = frame == 1 ? 0xFFFFD86A : Slate[1];
            uint rim = frame == 1 ? 0xFFE08A28 : Slate[2];
            for (int y = -7; y <= 7; y++)
            {
                for (int x = -5; x <= 5; x++)
                {
                    int off = Math.Abs(x) + Math.Abs(y);
                    if (off == 5 || (x == 0 && Math.Abs(y) <= 3))
                    {
                        sheet.Set(left + 16 + x, 18 + y, off == 5 ? rim : lit);
                    }
                }
            }

            foreach (int y in new[] { 8, 29 })
            {
                sheet.Set(left + 16, y, lit);
                sheet.Set(left + 17, y, rim);
            }

            foreach ((int x, int y) in new[] { (9, 32), (10, 32), (11, 33), (22, 31), (23, 31) })
            {
                sheet.Set(left + x, y, 0xFF3E5A40);
            }
        }

        Png.Write("Assets/Props/BoonStone.png", sheet);
    }

    // Two props and the cap they hold up, with a knee brace in each corner, 80 by 96.
    private static void Brace()
    {
        Image brace = new(80, 96);
        Beam(brace, 6, 6, 8, 90, upright: true);
        Beam(brace, 66, 6, 8, 90, upright: true);
        Slant(brace, 13, 30, 30, 11, Timber);
        Slant(brace, 65, 30, 48, 11, Timber);
        Beam(brace, 0, 0, 80, 10, upright: false);
        Plate(brace, 8, 3);
        Plate(brace, 68, 3);

        // Dimmed, to stand behind whoever walks past.
        for (int y = 0; y < brace.Height; y++)
        {
            for (int x = 0; x < brace.Width; x++)
            {
                if (brace.Alpha(x, y) != 0 && brace.Get(x, y) != Line)
                {
                    brace.Set(x, y, Frost.Mix(brace.Get(x, y), 0xFF100C14, 0.28));
                }
            }
        }

        Png.Write("Assets/Props/MineBrace.png", brace);
    }

    // A lantern on its chain, 16 by 56, hung from the top.
    private static void Lamp()
    {
        Image lamp = new(16, 56);
        for (int y = 0; y < 40; y++)
        {
            lamp.Set(y % 4 < 2 ? 7 : 8, y, y % 4 is 0 or 2 ? Iron[4] : Iron[2]);
        }

        for (int y = 40; y < 56; y++)
        {
            int half = y < 42 ? 3 : y < 44 ? 6 : y < 53 ? 5 : 6;
            for (int x = 8 - half; x < 8 + half; x++)
            {
                bool edge = y == 40 || y == 55 || x == 8 - half || x == 7 + half;
                bool glass = y is >= 44 and < 53 && x != 5 && x != 10;
                uint color = edge ? Line
                    : glass ? (Math.Abs(x - 7.5) + Math.Abs(y - 49) < 3 ? 0xFFFFF2B0 : y < 47 ? 0xFFE08A28 : 0xFFFFC44A)
                    : x < 8 ? Brass[4] : Brass[2];
                lamp.Set(x, y, color);
            }
        }

        Png.Write("Assets/Props/MineLamp.png", lamp);
    }

    // A length of rail on its sleepers, 32 by 6, which joins up with itself.
    private static void Rails()
    {
        Image rails = new(32, 6);
        for (int x = 0; x < 32; x++)
        {
            rails.Set(x, 1, Iron[5]);
            rails.Set(x, 2, Iron[2]);
            if (x % 11 is >= 2 and <= 6)
            {
                rails.Set(x, 3, Timber[4]);
                rails.Set(x, 4, Timber[2]);
                rails.Set(x, 5, Line);
            }
        }

        Png.Write("Assets/Props/Rails.png", rails);
    }

    // The baker under a miner's cap with its candle, in slate and leather, with a basket of ore.
    private static void Wenna()
    {
        Image baker = Png.Read("Assets/Characters/Baker.png");
        Image wenna = Frost.Repaint(baker, (_, y, pixel) =>
        {
            (double hue, double saturation, double value) = Frost.Shade(pixel);
            if (value < 0.14)
            {
                return pixel;
            }

            // The cap above, a leather apron below.
            if (saturation < 0.24 && value > 0.45)
            {
                return y % 64 < 30
                    ? (value > 0.75 ? Brass[5] : value > 0.6 ? Brass[4] : Brass[2])
                    : (value > 0.75 ? Timber[6] : value > 0.6 ? Timber[5] : Timber[3]);
            }

            // The dress.
            if (hue is > 0.16 and < 0.45)
            {
                return Frost.Step(Slate, value + 0.1);
            }

            // The loaves in the basket.
            if (hue is > 0.06 and < 0.13 && saturation > 0.5 && value > 0.4 && y % 64 is > 26 and < 46)
            {
                return value > 0.65 ? Iron[5] : Iron[3];
            }

            return pixel;
        });

        // A candle burns at the front of each cap.
        int frame = 64;
        for (int left = 0; left < wenna.Width; left += frame)
        {
            (int X, int Y)? brow = null;
            for (int y = 0; y < 30 && brow is null; y++)
            {
                for (int x = frame - 1; x >= 0; x--)
                {
                    if (wenna.Get(left + x, y) == Brass[5])
                    {
                        brow = (x, y);
                        break;
                    }
                }
            }

            if (brow is (int atX, int atY))
            {
                int x = left + atX + 2;
                int y = atY + 1;
                foreach ((int dx, int dy, uint color) in new[] { (0, 2, Line), (1, 2, Line), (0, 1, 0xFFFFFFF0), (0, 0, 0xFFFFD86A), (0, -1, 0xFFE08A28), (1, 1, Line), (1, 0, Line) })
                {
                    wenna.Set(x + dx, y + dy, color);
                }
            }
        }

        Png.Write("Assets/Characters/Wenna.png", wenna);
    }

    // Star iron and the Foreman's Lamp go after the icons already there.
    private static void Icons(string path)
    {
        Image old = Png.Read(path);
        Image sheet = new(91 * 18, 18);
        sheet.Paste(old.Crop(0, 0, 89 * 18, 18), 0, 0);
        Dictionary<char, uint> colors = new()
        {
            ['#'] = Line, ['d'] = 0xFF2C3454, ['b'] = 0xFF4C5C8C, ['B'] = 0xFF8098C4, ['w'] = 0xFFEAF4FF,
            ['r'] = Brass[2], ['o'] = Brass[4], ['O'] = Brass[5], ['y'] = 0xFFFFC44A, ['Y'] = 0xFFFFF2B0,
        };
        string[][] icons =
        [
            [
                "..................",
                "..................",
                "........w.........",
                ".......###........",
                ".....##BwB#.......",
                "....#BBwwwB##.....",
                "...#bBBBwBBbb#....",
                "..#bbbBBBBbbbb#...",
                "..#bBwbbbbbbdb##..",
                ".#bbwwwbbbbdddbb#.",
                ".#dbbwbbbBbbddbb#.",
                ".#ddbbbbBwBbbddd#.",
                "..#dddbbbBbbddd#..",
                "...##dddddddd##...",
                ".....########.....",
                "..................",
                "..................",
                "..................",
            ],
            [
                "......######......",
                ".....#r....r#.....",
                "....#r......r#....",
                "....##########....",
                "...#OOOOooooor#...",
                "....##########....",
                "....#r#yyyy#r#....",
                "....#r#yYYy#r#....",
                "....#r#YYYY#r#....",
                "....#r#yYYy#r#....",
                "....#r#yyyy#r#....",
                "....##########....",
                "...#OOOOooooor#...",
                "...#orrrrrrrrr#...",
                "....##########....",
                "..................",
                "..................",
                "..................",
            ],
        ];
        for (int i = 0; i < icons.Length; i++)
        {
            for (int y = 0; y < 18; y++)
            {
                for (int x = 0; x < 18; x++)
                {
                    if (colors.TryGetValue(icons[i][y][x], out uint color))
                    {
                        sheet.Set(((89 + i) * 18) + x, y, color);
                    }
                }
            }
        }

        Png.Write(path, sheet);
    }
}

/// <summary>The four factions' people, banners and charms, and the great bell's silent shape.</summary>
internal static class Factions
{
    private static readonly uint Line = 0xFF0F0B0C;

    private static readonly uint[] Stone = [0xFF0F0B0C, 0xFF22222A, 0xFF363843, 0xFF4C505C, 0xFF676C78, 0xFF868C96, 0xFFAEB2B8];

    private static readonly uint[] Brass = [0xFF170D06, 0xFF3C260C, 0xFF654212, 0xFF92621A, 0xFFBE8A24, 0xFFE4B438, 0xFFFFE27A];

    private static readonly uint[] Timber = [0xFF0F0B0C, 0xFF241710, 0xFF3A2619, 0xFF533823, 0xFF704C2E, 0xFF8E643D, 0xFFAC8050];

    public static void Make()
    {
        // Who wears what: the source sheet, the hue of the cloth, how strongly it is colored and how bright.
        Garb("Guard", "Marr", 0.60, 0.50, 1.15);
        Garb("PitMaster", "Dobb", 0.60, 0.45, 1.0);
        Garb("Bard", "Pip", 0.115, 0.80, 1.0);
        Garb("Grandmother", "Thatch", 0.105, 0.70, 1.05);
        Garb("Orla", "Vael", 0.985, 0.85, 0.8);
        Garb("Baker", "Ash", 0.02, 0.55, 0.95);
        Garb("Wizard", "Neris", 0.77, 0.50, 1.1);
        Garb("Ansel", "Osk", 0.0, 0.05, 1.1);
        Garb("Wenna", "Tamsin", 0.47, 0.55, 0.9);
        Garb("Wizard", "Hollow", 0.80, 0.45, 0.45);
        Garb("Grandmother", "Sigrun", 0.54, 0.40, 1.10);
        Garb("Guard", "Ulf", 0.07, 0.45, 0.90);
        Garb("Wenna", "Maren", 0.50, 0.50, 1.05);
        Garb("Sedge", "Pell", 0.34, 0.50, 0.90);
        Garb("Baker", "Orsolya", 0.48, 0.60, 1.00);
        Garb("Orla", "Kest", 0.52, 0.55, 0.90);
        foreach ((string name, double hue, double saturation) in new[] { ("Wardens", 0.60, 0.62), ("League", 0.115, 0.78), ("Covenant", 0.0, 0.85), ("Circle", 0.77, 0.55) })
        {
            Banner(name, hue, saturation);
        }

        Cairn();
        Vesper();
        Lighthouse();
        Lodges();
        Icons("Assets/Items/Icons.png");
    }

    private static uint FromHsv(double hue, double saturation, double value)
    {
        double chroma = value * saturation;
        double sector = (hue % 1 + 1) % 1 * 6;
        double second = chroma * (1 - Math.Abs((sector % 2) - 1));
        (double red, double green, double blue) = (int)sector switch
        {
            0 => (chroma, second, 0.0),
            1 => (second, chroma, 0.0),
            2 => (0.0, chroma, second),
            3 => (0.0, second, chroma),
            4 => (second, 0.0, chroma),
            _ => (chroma, 0.0, second),
        };
        double floor = value - chroma;
        return 0xFF000000 | ((uint)Math.Round((red + floor) * 255) << 16) | ((uint)Math.Round((green + floor) * 255) << 8) | (uint)Math.Round((blue + floor) * 255);
    }

    // Everything that is cloth, as against skin, hair, leather and the dark outline, takes the faction's hue.
    private static void Garb(string source, string name, double hue, double saturation, double gain)
    {
        Image sheet = Png.Read($"Assets/Characters/{source}.png");
        Image result = Frost.Repaint(sheet, (_, _, pixel) =>
        {
            (double h, double s, double v) = Frost.Shade(pixel);
            bool skin = h is > 0.02 and < 0.13 && s is > 0.18 and < 0.7 && v > 0.5;
            bool leather = h is > 0.02 and < 0.13 && s > 0.3 && v < 0.5;
            if (v < 0.16 || skin || leather)
            {
                return pixel;
            }

            if (s < 0.18 && v < 0.3)
            {
                return pixel;
            }

            return FromHsv(hue, Math.Clamp(Math.Max(s, 0.3) * saturation / 0.5, 0.04, 0.9), Math.Clamp(v * gain, 0, 1));
        });
        Png.Write($"Assets/Characters/{name}.png", result);
    }

    private static void Banner(string name, double hue, double saturation)
    {
        Image source = Png.Read("Assets/Props/Banner.png");
        Image result = Frost.Repaint(source, (_, _, pixel) =>
        {
            (double h, double s, double v) = Frost.Shade(pixel);
            return s > 0.45 && (h < 0.06 || h > 0.9) ? FromHsv(hue, saturation, v) : pixel;
        });
        Png.Write($"Assets/Props/Banner{name}.png", result);
    }

    // The cottage roofed in snow for the Icefall's longhouse, and in dark slate for the Glasslands' glassworks.
    private static void Lodges()
    {
        Image source = Png.Read("Assets/Props/Cottage.png");
        foreach ((string name, Func<double, uint> roof) in new (string, Func<double, uint>)[]
        {
            ("Longhouse", v => FromHsv(0.58, 0.10, Math.Clamp(0.55 + ((v - 0.35) * 0.9), 0, 0.97))),
            ("Glassworks", v => FromHsv(0.50, 0.42, Math.Clamp(v * 0.62, 0, 1))),
        })
        {
            Image result = Frost.Repaint(source, (_, _, pixel) =>
            {
                (double h, double s, double v) = Frost.Shade(pixel);
                return h is > 0.03 and < 0.18 && s > 0.5 && y < 76 && v > 0.3 ? roof(v) : pixel;
            });
            Png.Write($"Assets/Props/{name}.png", result);
        }
    }

    // The Windspire's tower whitewashed, with a red cap and a lamp where its bell hung.
    private static void Lighthouse()
    {
        Image source = Png.Read("Assets/Props/SpireTower.png");
        Image result = Frost.Repaint(source, (x, y, pixel) =>
        {
            (double h, double s, double v) = Frost.Shade(pixel);
            bool window = x is >= 36 and <= 59 && y is >= 66 and <= 93;
            if (window)
            {
                return v < 0.3 ? 0xFFFFE9A0 : v < 0.55 ? 0xFFFFC85A : 0xFFFFF6D0;
            }

            if (h is > 0.68 and < 0.85 && s > 0.35 && y < 40)
            {
                return FromHsv(0.01, 0.72, Math.Clamp(v * 1.25, 0, 1));
            }

            if (s < 0.3 && v > 0.12 && y > 45)
            {
                return FromHsv(0.09, 0.10, Math.Clamp((v * 1.15) + 0.4, 0, 0.95));
            }

            return pixel;
        });
        Png.Write("Assets/Props/Lighthouse.png", result);
    }

    // A heap of stones, laid where something was put to rest.
    private static void Cairn()
    {
        Image picture = new(26, 22);
        Slab(picture, 0, 12, 13, 21, 3);
        Slab(picture, 12, 11, 25, 21, 4);
        Slab(picture, 4, 6, 19, 13, 4);
        Slab(picture, 8, 1, 16, 7, 5);
        Png.Write("Assets/Props/Cairn.png", picture);
    }

    private static void Slab(Image picture, int left, int top, int right, int bottom, int tone)
    {
        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
            {
                bool corner = (x == left || x == right) && (y == top || y == bottom);
                if (corner)
                {
                    continue;
                }

                bool edge = x == left || x == right || y == top || y == bottom
                    || ((x == left + 1 || x == right - 1) && (y == top + 1 || y == bottom - 1) && right - left > 8);
                int shade = tone + (y <= top + 2 ? 1 : 0) - (y >= bottom - 2 ? 1 : 0) - (x >= right - 2 ? 1 : 0) + (x <= left + 2 ? 1 : 0);
                picture.Set(x, y, edge ? Line : Stone[Math.Clamp(shade, 1, 6)]);
            }
        }
    }

    // Vesper hangs from its yoke with nothing in it: the tongue is gone, and a crack runs up from the lip.
    private static void Vesper()
    {
        Image picture = new(72, 96);
        for (int x = 8; x < 64; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                picture.Set(x, y, y == 0 || y == 7 || x == 8 || x == 63 ? Line : Timber[y < 3 ? 5 : y < 5 ? 4 : 3]);
            }
        }

        picture.Set(34, 8, Line);
        picture.Set(37, 8, Line);
        for (int y = 8; y < 14; y++)
        {
            for (int x = 34; x < 38; x++)
            {
                picture.Set(x, y, x is 34 or 37 ? Line : Stone[y % 2 == 0 ? 4 : 3]);
            }
        }

        for (int y = 12; y < 84; y++)
        {
            double half = y <= 76 ? 9 + (18 * Math.Pow((y - 12) / 64.0, 2.2)) : 27 + ((y - 76) * 0.45);
            for (int x = 0; x < 72; x++)
            {
                double across = (x - 35.5) / half;
                if (Math.Abs(across) > 1)
                {
                    continue;
                }

                bool edge = Math.Abs(across) > 0.9 || y == 83 || y == 12;
                int tone = across < -0.55 ? 6 : across < -0.1 ? 5 : across < 0.4 ? 4 : across < 0.75 ? 3 : 2;
                if (y is 46 or 47 or 76 or 77)
                {
                    tone = Math.Max(tone - 2, 1);
                }

                if (y > 77)
                {
                    tone = Math.Max(tone - 1, 1);
                }

                picture.Set(x, y, edge ? Line : Brass[tone]);
            }
        }

        for (int y = 83; y > 48; y--)
        {
            int x = 46 + (((y / 3) % 2 == 0) ? 0 : 1) + ((y - 48) / 14);
            picture.Set(x, y, Brass[0]);
            if (y < 80 && y > 52)
            {
                picture.Set(x + 1, y, Brass[2]);
            }
        }

        for (int y = 84; y < 91; y++)
        {
            for (int x = 6; x < 66; x++)
            {
                double d = (Math.Pow((x - 35.5) / 29.5, 2)) + Math.Pow((y - 84) / 6.0, 2);
                if (d <= 1)
                {
                    picture.Set(x, y, d > 0.8 ? Line : Brass[1]);
                }
            }
        }

        Png.Write("Assets/Props/Vesper.png", picture);
    }

    // The four charms go after the icons already there.
    private static void Icons(string path)
    {
        Image old = Png.Read(path);
        Image sheet = new(95 * 18, 18);
        sheet.Paste(old.Crop(0, 0, 91 * 18, 18), 0, 0);
        Dictionary<char, uint> colors = new()
        {
            ['#'] = Line, ['d'] = 0xFF1C2848, ['b'] = 0xFF4561A6, ['B'] = 0xFF94AEE2, ['w'] = 0xFFEAF4FF,
            ['r'] = Brass[2], ['o'] = Brass[4], ['O'] = Brass[5], ['y'] = 0xFFFFC44A, ['Y'] = 0xFFFFF2B0,
            ['e'] = 0xFF6A1010, ['E'] = 0xFFC8321C, ['f'] = 0xFFFF7A28, ['F'] = 0xFFFFD060,
            ['p'] = 0xFF42296C, ['P'] = 0xFF7E58B8, ['q'] = 0xFFD0B4F0, ['g'] = 0xFF9CA0B2,
        };
        string[][] icons =
        [
            [
                "..................",
                "....##########....",
                "...#bbbbbbbbbb#...",
                "..#bBBBBwwBBBBb#..",
                "..#bBdbbwwbbdBb#..",
                "..#bBdbbwwbbdBb#..",
                "..#bBdwwwwwwdBb#..",
                "..#bBdwwwwwwdBb#..",
                "..#bBdbbwwbbdBb#..",
                "..#bBdbbwwbbdBb#..",
                "...#bBdbwwbdBb#...",
                "...#bbBdwwdBbb#...",
                "....#bbBddBbb#....",
                ".....#bbbBbb#.....",
                "......#bbbb#......",
                ".......####.......",
                "..................",
                "..................",
            ],
            [
                ".......####.......",
                "......#OooO#......",
                ".......####.......",
                "......#r##r#......",
                ".....#r#yy#r#.....",
                ".....#r#YY#r#.....",
                ".....#r#yy#r#.....",
                ".....#r#YY#r#.....",
                ".....#r#yy#r#.....",
                "......#r##r#......",
                ".....#OOOOOOo#....",
                ".....#orrrrro#....",
                "......######......",
                "..................",
                "..................",
                "..................",
                "..................",
                "..................",
            ],
            [
                "..................",
                "........F.........",
                ".......fF.........",
                "......fFF#........",
                "......fFfF#.......",
                ".....#EfFfE#......",
                "....#EEfFffE#.....",
                "....#EEEffEEe#....",
                "...#eEEEEEEEee#...",
                "...#eEEEEEEEee#...",
                "....#eEEEEEee#....",
                ".....##eeeee##....",
                ".......#####......",
                "..................",
                "..................",
                "..................",
                "..................",
                "..................",
            ],
            [
                "..................",
                ".....########.....",
                "....#OOOOOOOO#....",
                "...#OPPPPPPPPO#...",
                "..#OPqqqPPPPPpO#..",
                "..#OPqwwPPPPPpO#..",
                "..#OPqwPPPPPPpO#..",
                "..#OPPPPPPPPppO#..",
                "..#OPPPPPPPpppO#..",
                "...#OPPPPPppoO#...",
                "....#oooOOoo#.....",
                ".....########.....",
                ".......#oo#.......",
                ".......#oO#.......",
                "........#o#.......",
                ".........##.......",
                "..................",
                "..................",
            ],
        ];
        for (int i = 0; i < icons.Length; i++)
        {
            for (int y = 0; y < 18; y++)
            {
                for (int x = 0; x < 18; x++)
                {
                    if (colors.TryGetValue(icons[i][y][x], out uint color))
                    {
                        sheet.Set(((91 + i) * 18) + x, y, color);
                    }
                }
            }
        }

        Png.Write(path, sheet);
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

internal static class Valor
{
    // The champion's crest, after the Windspire's icons in the sheet.
    public static void Make()
    {
        string path = "Assets/Items/Icons.png";
        Image old = Png.Read(path);
        Image sheet = new(60 * 18, 18);
        sheet.Paste(old.Crop(0, 0, 59 * 18, 18), 0, 0);
        Dictionary<char, uint> colors = new()
        {
            ['#'] = 0xFF0F0B12, ['d'] = 0xFF855A18, ['g'] = 0xFFD6A834, ['Y'] = 0xFFF6D66E,
            ['r'] = 0xFF7C1C26, ['R'] = 0xFFB4303A, ['P'] = 0xFFE0585A, ['w'] = 0xFFFFF6D8,
        };
        string[] crest =
        [
            "..................",
            "..##....##....##..",
            "..#Y#..#YY#..#Y#..",
            "..#gY##gYYg##Yg#..",
            "..#ggggggggggggd..",
            "..#dddddddddddd#..",
            "..##############..",
            "..#YPPRRYYRRRRg#..",
            "..#gPRRYwYgRRrd#..",
            "..#gRRRRYgRRrrd#..",
            "...#gRRRRRRrrd#...",
            "...#gRRRRRrrrd#...",
            "....#gRRRrrrd#....",
            ".....#gRrrrd#.....",
            "......#grrd#......",
            ".......#gd#.......",
            "........##........",
            "..................",
        ];
        for (int y = 0; y < 18; y++)
        {
            for (int x = 0; x < 18; x++)
            {
                if (colors.TryGetValue(crest[y][x], out uint color))
                {
                    sheet.Set((59 * 18) + x, y, color);
                }
            }
        }

        Png.Write(path, sheet);
    }
}

internal static class Armory
{
    // Weapons, outfits, hats and shields, after the champion's crest in the sheet, in the order they were added.
    public static void Make()
    {
        string path = "Assets/Items/Icons.png";
        Image old = Png.Read(path);
        Image sheet = new(83 * 18, 18);
        sheet.Paste(old.Crop(0, 0, 60 * 18, 18), 0, 0);
        Dictionary<char, uint> colors = new()
        {
            ['#'] = 0xFF0F0B12, ['w'] = 0xFFF4F8FC, ['s'] = 0xFFBCC8D6, ['t'] = 0xFF7C8A9E, ['k'] = 0xFF4C5668,
            ['o'] = 0xFFB07A44, ['n'] = 0xFF7A4C2A, ['Y'] = 0xFFF6D66E, ['g'] = 0xFFD6A834, ['d'] = 0xFF855A18,
            ['P'] = 0xFFE0585A, ['R'] = 0xFFB4303A, ['r'] = 0xFF7C1C26, ['C'] = 0xFFA8E4F4, ['B'] = 0xFF6AA6D8,
            ['b'] = 0xFF3E6EA8, ['u'] = 0xFF274470, ['L'] = 0xFF8CBF5A, ['G'] = 0xFF558A3C, ['e'] = 0xFF30542A,
            ['q'] = 0xFFEADDB4, ['Q'] = 0xFFC8B078, ['x'] = 0xFFA652D2, ['y'] = 0xFF6E2C9C, ['z'] = 0xFF421866,
        };
        string[][] icons =
        [
            // Longsword
            [
                "..................",
                "..............###.",
                ".............#wws#",
                "............#wwst#",
                "...........#wwst#.",
                "..........#wwst#..",
                ".........#wwst#...",
                "........#wwst#....",
                "...##..#wwst#.....",
                "..#gY##wwst#......",
                "...#gYwwst#.......",
                "....#gYst#........",
                ".....#gY#.........",
                "....#on#gY#.......",
                "...#on#.#gd#......",
                "..#Yg#...##.......",
                "..#gd#............",
                "...##.............",
            ],
            // Battle axe
            [
                "..................",
                "......###...##....",
                ".....#wss#.#on#...",
                "....#wssst#on#....",
                "...#wsssstton#....",
                "...#wssstton#.....",
                "...#wsttkon#......",
                "....###konkk#.....",
                "......#on#ktk#....",
                "......#on#.##.....",
                ".....#on#.........",
                "....#on#..........",
                "....#on#..........",
                "...#on#...........",
                "..#gd#............",
                "..#dd#............",
                "...##.............",
                "..................",
            ],
            // Spear
            [
                "..............###.",
                ".............#wws#",
                "............#wwst#",
                "...........#wwst#.",
                "...........#wst#..",
                "..........#ktt#...",
                ".........#PRk#....",
                "........#onRr#....",
                ".......#on#.##....",
                "......#on#........",
                ".....#on#.........",
                "....#on#..........",
                "...#on#...........",
                "..#on#............",
                ".#on#.............",
                "#gd#..............",
                ".##...............",
                "..................",
            ],
            // War hammer
            [
                ".........#........",
                "........#w#.......",
                ".......#www#.#....",
                "......#wwwtt#o#...",
                ".......#wtsstn#...",
                "........#ssstt#...",
                ".........#sttkk#..",
                "........#ontkkkk#.",
                ".......#on##kkk#..",
                "......#on#..#k#...",
                ".....#on#....#....",
                "....#on#..........",
                "...#on#...........",
                "..#on#............",
                ".#gg#.............",
                ".#dd#.............",
                "..##..............",
                "..................",
            ],
            // Crystal staff
            [
                "..................",
                "............##....",
                "...........#Cw#...",
                "..........#CwCB#..",
                ".........#gCCBb#g#",
                ".........#gBBbb#g#",
                "..........#gbbgg#.",
                "...........#ggd#..",
                "..........#ond#...",
                ".........#on###...",
                "........#on#......",
                ".......#on#.......",
                "......#on#........",
                ".....#on#.........",
                "....#on#..........",
                "...#on#...........",
                "..#gd#............",
                "...##.............",
            ],
            // Dagger
            [
                "..................",
                "..................",
                "..................",
                "............###...",
                "...........#wws#..",
                "..........#wwst#..",
                ".........#wwst#...",
                "........#wwst#....",
                ".....##.#wst#.....",
                ".....#g##st#......",
                "......#gYt#.......",
                ".......#gY#.......",
                "......#on#g#......",
                ".....#on#.##......",
                "....#gd#..........",
                ".....##...........",
                "..................",
                "..................",
            ],
            // Hunting bow
            [
                "..................",
                "...####...........",
                "...#qoon##........",
                "....#q#oon#.......",
                ".....#q##oon#.....",
                "......#q..#on#....",
                ".......#q..#on#...",
                "........#q..#on#..",
                ".........#q.#gd#..",
                "..........#q#gd#..",
                "...........#qon#..",
                "............#on#..",
                "............#on#..",
                ".............#on#.",
                ".............#on#.",
                "..............##..",
                "..................",
                "..................",
            ],
            // Tunic
            [
                "..................",
                "..................",
                ".....###..###.....",
                "...##qqq##qqq##...",
                "..#qqqqqqqqqqqq#..",
                ".#qqqqqqQQqqqqqq#.",
                ".#qqQ#qqqqqq#Qqq#.",
                "..###.#qqqQ#.###..",
                "......#qqqQ#......",
                "......#nnnn#......",
                "......#qqqQ#......",
                ".....#qqqqQQ#.....",
                ".....#qqqqQQ#.....",
                ".....#qqqQQQ#.....",
                "......######......",
                "..................",
                "..................",
                "..................",
            ],
            // Plate armor
            [
                "..................",
                "..................",
                "....###....###....",
                "...#wss####sst#...",
                "..#wsstksskkstt#..",
                "..#sttkwssskttk#..",
                "...##kwssssstk#...",
                ".....#wssRsst#....",
                ".....#wsRRRtt#....",
                ".....#sssRsttk....",
                "......#sssttk#....",
                "......#gggddd#....",
                ".....#wss##stt#...",
                ".....#stk##kkk#...",
                "......##....##....",
                "..................",
                "..................",
                "..................",
            ],
            // Mage's robe
            [
                "..................",
                "......#####.......",
                ".....#BbbbB#......",
                "....#Bb###bb#.....",
                "...#BBbbgbbbbu#...",
                "..#BBbbbgbbbbbu#..",
                "..#Bbb#bgbb#bbu#..",
                "..#gg#.#gb#.#gg#..",
                "...##.#YggY#.##...",
                "......#Bgbu#......",
                ".....#BBgbbu#.....",
                ".....#Bbgbbu#.....",
                "....#BBbgbbuu#....",
                "....#Bbbgbbuu#....",
                "....#gggggggd#....",
                ".....########.....",
                "..................",
                "..................",
            ],
            // Dress
            [
                "..................",
                "......##..##......",
                ".....#qq##qq#.....",
                "....#qqqqqqqq#....",
                "...#qq#RqqR#qq#...",
                "...#q#.#RR#.#q#...",
                "....#..#gg#..#....",
                ".......#RR#.......",
                "......#PRRr#......",
                "......#PRRr#......",
                ".....#PRRRrr#.....",
                "....#PPRRRrr#.....",
                "....#PRRRRRrr#....",
                "...#PPRRRRRrrr#...",
                "...#qqqqqqqQQQ#...",
                "....##########....",
                "..................",
                "..................",
            ],
            // Wizard hat
            [
                "..................",
                "...........##.....",
                "..........#yy#....",
                ".........#xy##....",
                "........#xxz#.....",
                "........#xyz#.....",
                ".......#xxyyz#....",
                ".......#xYyyz#....",
                "......#xxyyyzz#...",
                "......#xyyyyzz#...",
                ".....#gggggggdd#..",
                "..###xxyyyyyyz###.",
                ".#xxxyyyyyyyyyyzz#",
                "..#zzzzzzzzzzzzz#.",
                "...#############..",
                "..................",
                "..................",
                "..................",
            ],
            // Helmet
            [
                "..................",
                "........###.......",
                ".....###PPR##.....",
                "....#PPRRRRrr#....",
                "...#PR###rrr##....",
                "...##wsss##r#.....",
                "...#wwssstt#......",
                "..#wwsssssttk#....",
                "..#wsssssstttk#...",
                "..#gggggggggdd#...",
                "..#ss#######tk#...",
                "..#sst#...#ttk#...",
                "..#stt#...#tkk#...",
                "..#ttk#...#kkk#...",
                "...###.....###....",
                "..................",
                "..................",
                "..................",
            ],
            // Straw hat
            [
                "..................",
                "..................",
                "..................",
                "..................",
                "......######......",
                ".....#YqYYgg#.....",
                "....#YqYYgYgg#....",
                "....#YYYgYggd#....",
                "....#RRRRRRrr#....",
                "..##RRRRRRRRrr##..",
                ".#YqYYgYYgYggggd#.",
                "#YYgYYYgYYgYgggdd#",
                ".#dddgdddgdddddd#.",
                "..##############..",
                "..................",
                "..................",
                "..................",
                "..................",
            ],
            // Feather cap
            [
                "..................",
                "...##.............",
                "..#Pw#............",
                "..#RPw#...........",
                "...#RPw#..........",
                "....#RP##.####....",
                ".....#R#G#LGGG#...",
                "......#LLLGGGGG#..",
                ".....#LLGGGGGGGe#.",
                "....#LLGGGGGGGee#.",
                "...#nnnnnnnnnnnn#.",
                "..#LGGGGGGGGGeeee#",
                ".#LGGeeeeee######.",
                "..######..........",
                "..................",
                "..................",
                "..................",
                "..................",
            ],
            // Crown
            [
                "..................",
                "..................",
                "..................",
                "..##....##....##..",
                "..#Y#..#YY#..#Y#..",
                "..#Yg#.#Yg#.#Yg#..",
                "..#Ygg##gg##ggd#..",
                "..#Yggggggggggd#..",
                "..#Ygggggggggdd#..",
                "..#ggRgggBgggRd#..",
                "..#gRrRgBbBgRrd#..",
                "..#ddddddddddddd#.",
                "..##############..",
                "..................",
                "..................",
                "..................",
                "..................",
                "..................",
            ],
            // Bandana
            [
                "..................",
                "..................",
                "..................",
                "......######......",
                "....##PPPRRR##....",
                "...#PPRRRRRRRr#...",
                "..#PPRqRRRRqRRr#..",
                "..#PRRRRqRRRRrr#..",
                "..#rrrrrrrrrrrr##.",
                "...###########rRr#",
                "............#Rr##.",
                "...........#Rr#r#.",
                "...........#r#Rr#.",
                "............#.##..",
                "..................",
                "..................",
                "..................",
                "..................",
            ],
            // Greatsword
            [
                "...............##.",
                "..............#ww#",
                ".............#wwt#",
                "............#wwtt#",
                "...........#wwtt#.",
                "..........#wwtt#..",
                ".........#wwtt#...",
                "..##....#wwtt#....",
                ".#gY#..#wwtt#.....",
                ".#dgY##wwtt#......",
                "..##gYwwtt#.......",
                "....#gYtt#........",
                "....#ngY#.........",
                "...#on#gY#........",
                "..#on#.#gY#.......",
                ".#on#...#gd#......",
                "#Yg#.....##.......",
                "#gd#..............",
            ],
            // Great axe
            [
                "..................",
                "......##.....#....",
                ".....#ws#...#s#...",
                "....#wsst#.#on#...",
                "...#wssstt#on#....",
                "...#wsssttkn#.....",
                "...#wsstkkk##.....",
                "....##tkokkst#....",
                "......#kkkssst#...",
                "......#onkssstt#..",
                ".....#on##sssttk#.",
                "....#on#..#sttk#..",
                "...#on#....#tk#...",
                "..#on#......##....",
                ".#on#.............",
                "#sk#..............",
                ".##...............",
                "..................",
            ],
            // Halberd
            [
                "...............##.",
                "..............#ws#",
                ".............#wst#",
                "........##..#wst#.",
                ".......#ws##kst#..",
                ".......#wsskkk##..",
                "......#wsstkokt#..",
                "......#wsttok##t#.",
                ".......###on#..##.",
                "........#PRn#.....",
                ".......#onr#......",
                "......#on##.......",
                ".....#on#.........",
                "....#on#..........",
                "...#on#...........",
                "..#on#............",
                ".#sk#.............",
                "..##..............",
            ],
            // Buckler
            [
                "..................",
                "..................",
                "......######......",
                "....##wsssst##....",
                "...#wsoonnnnkk#...",
                "..#wsoonoonnonk#..",
                "..#soonwwsonnnk#..",
                ".#wsoowwsttonnkk#.",
                ".#soonwsttkonnnk#.",
                ".#soonsttkkonnnk#.",
                ".#tsoonkkkonnnkk#.",
                "..#tonnoonnnnnk#..",
                "..#ttnnoonnnnkk#..",
                "...#ktnnnnnnkk#...",
                "....##tkkkkk##....",
                "......######......",
                "..................",
                "..................",
            ],
            // Kite shield
            [
                "..................",
                "...############...",
                "..#wssssssssstt#..",
                "..#sPPPPYgRRRrk#..",
                "..#sPPPPYgRRRrk#..",
                "..#sYYYYYggggdk#..",
                "..#sggggYgddddk#..",
                "..#sRRRRYgrrrrk#..",
                "..#sRRRRYgrrrrk#..",
                "...#sRRRYgrrrk#...",
                "...#sRRRYgrrrk#...",
                "....#sRRYgrrk#....",
                "....#tsRYgrkk#....",
                ".....#tsYgkk#.....",
                "......#tsdk#......",
                ".......#tk#.......",
                "........##........",
                "..................",
            ],
            // Tower shield
            [
                "....##########....",
                "...#wsssssssst#...",
                "..#wsBBBBbbbbkk#..",
                "..#sBBBBBbbbbuk#..",
                "..#swwsssttttkk#..",
                "..#sBBBBBbbbbuk#..",
                "..#sBBB#YY#bbuk#..",
                "..#sBB#YYgg#buk#..",
                "..#sBB#Yggd#buk#..",
                "..#sBB#ggdd#buk#..",
                "..#sBBB#dd#bbuk#..",
                "..#swwsssttttkk#..",
                "..#sBBBBbbbbuuk#..",
                "..#sBBBbbbbuuuk#..",
                "..#tsbbbbuuuukk#..",
                "...#ttkkkkkkkk#...",
                "....##########....",
                "..................",
            ],
        ];
        for (int i = 0; i < icons.Length; i++)
        {
            for (int y = 0; y < 18; y++)
            {
                for (int x = 0; x < 18; x++)
                {
                    if (colors.TryGetValue(icons[i][y][x], out uint color))
                    {
                        sheet.Set(((60 + i) * 18) + x, y, color);
                    }
                }
            }
        }

        Png.Write(path, sheet);
    }
}
