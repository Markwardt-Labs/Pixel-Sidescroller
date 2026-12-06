namespace Markwardt.PixelSidescroller;

/// <summary>A location: its terrain and scenery, its doors and characters, and where the player comes back after falling.</summary>
internal sealed partial class Level : Node2D
{
    private List<Glow>? glows;
    /// <summary>Gets or sets the level's size in pixels.</summary>
    [Export]
    public Vector2I Size { get; set; }

    /// <summary>Gets or sets whether the sky and landscape show behind the level.</summary>
    [Export]
    public bool Outdoors { get; set; }

    /// <summary>Gets or sets whether enemies live here, so that nothing is restored on arriving.</summary>
    [Export]
    public bool Hostile { get; set; }

    /// <summary>Gets or sets whether it is cold enough here to tell on whoever is away from a fire.</summary>
    [Export]
    public bool Cold { get; set; }

    /// <summary>Gets or sets whether it lies in the mire, which shows in the landscape behind it.</summary>
    [Export]
    public bool Marsh { get; set; }

    /// <summary>Gets or sets whether it is burnt country, which shows in the sky, the landscape and what falls.</summary>
    [Export]
    public bool Ash { get; set; }

    /// <summary>Gets or sets whether it is built in floors one over another, so that a checkpoint counts only from its own.</summary>
    [Export]
    public bool Storeyed { get; set; }

    /// <summary>Gets or sets how a generated wilderness changes along its length; null for a level of one country.</summary>
    public Transition? Transition { get; set; }

    /// <summary>Gets the levers here.</summary>
    public IEnumerable<Lever> Levers => GetNodeOrNull("Levers")?.GetChildren().OfType<Lever>() ?? [];

    /// <summary>Gets the pressure plates here.</summary>
    public IEnumerable<PressurePlate> Plates => GetNodeOrNull("Plates")?.GetChildren().OfType<PressurePlate>() ?? [];

    /// <summary>Gets the bells here.</summary>
    public IEnumerable<Chime> Chimes => GetNodeOrNull("Chimes")?.GetChildren().OfType<Chime>() ?? [];

    /// <summary>Gets the portcullises here.</summary>
    public IEnumerable<Gate> Gates => GetNodeOrNull("Gates")?.GetChildren().OfType<Gate>() ?? [];

    /// <summary>Gets the blocks that can be pushed about here.</summary>
    public IEnumerable<Block> Blocks => GetNodeOrNull("Blocks")?.GetChildren().OfType<Block>() ?? [];

    /// <summary>Gets the hanging platforms here.</summary>
    public IEnumerable<Lift> Lifts => GetNodeOrNull("Lifts")?.GetChildren().OfType<Lift>() ?? [];

    /// <summary>Gets the columns of rising air here.</summary>
    public IEnumerable<Updraft> Updrafts => GetNodeOrNull("Updrafts")?.GetChildren().OfType<Updraft>() ?? [];

    /// <summary>Gets the lever the player is close enough to work.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The lever, or null when there is none.</returns>
    public Lever? LeverAt(Vector2 feet) => Levers.FirstOrDefault(lever => lever.Reaches(feet));

    /// <summary>
    /// Gets whether something is being worked: by a lever of it thrown over, by every plate of it being weighed down at
    /// once, or by a bell of it still sounding.
    /// </summary>
    /// <param name="link">What is asked about.</param>
    /// <returns>Whether it is raised.</returns>
    public bool Powered(string link)
    {
        if (link.Length == 0)
        {
            return false;
        }

        List<PressurePlate> plates = [.. Plates.Where(plate => plate.Link == link)];
        return Levers.Any(lever => lever.Link == link && lever.Thrown)
            || (plates.Count > 0 && plates.All(plate => plate.Pressed))
            || Chimes.Any(chime => chime.Link == link && chime.Ringing);
    }

    /// <summary>Gets the enemies and practice targets placed here.</summary>
    public IEnumerable<Enemy> Enemies => GetNodeOrNull("Enemies")?.GetChildren().OfType<Enemy>() ?? [];

    /// <summary>Gets how many chambers are sealed here.</summary>
    public int Chambers => Enemies.Select(enemy => enemy.Chamber).DefaultIfEmpty(0).Max();

    /// <summary>Gets whether a chamber's company is out and at least one of it still up.</summary>
    /// <param name="chamber">The chamber, from 1.</param>
    /// <returns>Whether it is still held.</returns>
    public bool Held(int chamber)
        => Enemies.Any(enemy => enemy.Chamber == chamber && !enemy.Sleeping && enemy.Brain?.Alive == true);

    /// <summary>Gets whether a chamber's company came out and has all fallen.</summary>
    /// <param name="chamber">The chamber, from 1.</param>
    /// <returns>Whether it is cleared.</returns>
    public bool Cleared(int chamber)
    {
        List<Enemy> company = [.. Enemies.Where(enemy => enemy.Chamber == chamber && !enemy.Sleeping)];
        return company.Count > 0 && company.All(enemy => enemy.Brain?.Alive == false);
    }

    /// <summary>Gets how many waves a trial held here has.</summary>
    /// <param name="tier">The trial.</param>
    /// <returns>The count, 0 when it is not held here.</returns>
    public int Waves(int tier)
        => Enemies.Where(enemy => tier > 0 && enemy.Trial == tier).Select(enemy => enemy.Wave).DefaultIfEmpty(0).Max();

    /// <summary>Gets the scenery that comes and goes with the story.</summary>
    public IEnumerable<Staged> Staged => GetNodeOrNull("Staged")?.GetChildren().OfType<Staged>() ?? [];

    /// <summary>Gets the villagers and animals here.</summary>
    public IEnumerable<Npc> Npcs => GetNodeOrNull("Npcs")?.GetChildren().OfType<Npc>() ?? [];

    /// <summary>
    /// Puts away the mark of anyone with someone else standing in front of them, over whose face it would otherwise
    /// show as though it were theirs.
    /// </summary>
    public void Declutter()
    {
        List<Npc> here = [.. Npcs];
        for (int i = 0; i < here.Count; i++)
        {
            Npc behind = here[i];
            behind.Overlapped = here.Skip(i + 1).Any(front => !front.Away && Mathf.Abs(front.Position.X - behind.Position.X) < 20 && Mathf.Abs(front.Position.Y - behind.Position.Y) < 8);
        }
    }

    /// <summary>Gets the mounts waiting in a paddock here.</summary>
    public IEnumerable<Steed> Steeds => GetNodeOrNull("Mounts")?.GetChildren().OfType<Steed>() ?? [];

    /// <summary>Gets the paddock mount the player is close enough to take.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The nearest such mount, or null when there is none.</returns>
    public Steed? SteedAt(Vector2 feet) => Steeds.Where(steed => steed.Reaches(feet)).MinBy(steed => Mathf.Abs(steed.Position.X - feet.X));

    /// <summary>Gets the things that can be gathered here.</summary>
    public IEnumerable<Gatherable> Gatherables => GetNodeOrNull("Gather")?.GetChildren().OfType<Gatherable>() ?? [];

    /// <summary>Gets the pots that can be broken here.</summary>
    public IEnumerable<Urn> Urns => GetNodeOrNull("Urns")?.GetChildren().OfType<Urn>() ?? [];

    /// <summary>Gets the loose spikes of rock overhead here.</summary>
    public IEnumerable<Dripstone> Dripstones => GetNodeOrNull("Dripstones")?.GetChildren().OfType<Dripstone>() ?? [];

    /// <summary>Gets the powder kegs here.</summary>
    public IEnumerable<Keg> Kegs => GetNodeOrNull("Kegs")?.GetChildren().OfType<Keg>() ?? [];

    /// <summary>Gets the floor spikes here.</summary>
    public IEnumerable<Spikes> Traps => GetNodeOrNull("Traps")?.GetChildren().OfType<Spikes>() ?? [];

    /// <summary>Gets the flame vents here.</summary>
    public IEnumerable<FlameVent> Flames => GetNodeOrNull("Flames")?.GetChildren().OfType<FlameVent>() ?? [];

    /// <summary>Gets the wayside shrines here.</summary>
    public IEnumerable<Shrine> Shrines => GetNodeOrNull("Shrines")?.GetChildren().OfType<Shrine>() ?? [];

    /// <summary>Gets the shrine the player is close enough to pray at.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The shrine, or null when there is none with a blessing to give.</returns>
    public Shrine? ShrineAt(Vector2 feet) => Shrines.FirstOrDefault(shrine => shrine.Reaches(feet));

    /// <summary>Gets the springy mushrooms here.</summary>
    public IEnumerable<Springcap> Springcaps => GetNodeOrNull("Springs")?.GetChildren().OfType<Springcap>() ?? [];

    /// <summary>Gets the rotten ledges here.</summary>
    public IEnumerable<Crumble> Crumbles => GetNodeOrNull("Crumbles")?.GetChildren().OfType<Crumble>() ?? [];

    /// <summary>Gets whether someone stands on a sheet of ice.</summary>
    /// <param name="feet">Where they stand.</param>
    /// <returns>Whether it is slippery there.</returns>
    public bool IceAt(Vector2 feet) => GetNodeOrNull("Ice")?.GetChildren().OfType<IcePatch>().Any(patch => patch.Covers(feet)) == true;

    /// <summary>Gets whether someone stands in bog water.</summary>
    /// <param name="feet">Where they stand.</param>
    /// <returns>Whether they have to wade there.</returns>
    public bool BogAt(Vector2 feet) => GetNodeOrNull("Bog")?.GetChildren().OfType<BogPatch>().Any(patch => patch.Covers(feet)) == true;

    /// <summary>Gets the gas vents here.</summary>
    public IEnumerable<GasVent> Vents => GetNodeOrNull("Gas")?.GetChildren().OfType<GasVent>() ?? [];

    /// <summary>Gets whether somewhere is near enough to a fire to be warmed by it.</summary>
    /// <param name="feet">The place.</param>
    /// <returns>Whether one of the level's hearths is close by.</returns>
    public bool WarmthAt(Vector2 feet)
        => GetNodeOrNull("Hearths")?.GetChildren().OfType<Marker2D>().Any(hearth => Mathf.Abs(feet.X - hearth.Position.X) <= 72 && Mathf.Abs(feet.Y - hearth.Position.Y) <= 48) == true;

    /// <summary>Gets the treasure chests here.</summary>
    public IEnumerable<TreasureChest> Chests => GetNodeOrNull("Chests")?.GetChildren().OfType<TreasureChest>() ?? [];

    /// <summary>Gets the books lying here.</summary>
    public IEnumerable<Tome> Tomes => GetNodeOrNull("Tomes")?.GetChildren().OfType<Tome>() ?? [];

    /// <summary>Gets what is buried here.</summary>
    public IEnumerable<Cache> Caches => GetNodeOrNull("Caches")?.GetChildren().OfType<Cache>() ?? [];

    /// <summary>Gets the marked spot the player is close enough to dig at.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The spot, or null when there is none.</returns>
    public Cache? CacheAt(Vector2 feet) => Caches.FirstOrDefault(cache => cache.Reaches(feet));

    /// <summary>Gets the fonts that call something up here.</summary>
    public IEnumerable<QueensFont> Fonts => GetNodeOrNull("Fonts")?.GetChildren().OfType<QueensFont>() ?? [];

    /// <summary>Gets the font the player is close enough to fill.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The font, or null when there is none.</returns>
    public QueensFont? FontAt(Vector2 feet) => Fonts.FirstOrDefault(font => font.Reaches(feet));

    /// <summary>Gets the banks that can be fished from.</summary>
    public IEnumerable<FishingSpot> Fishing => GetNodeOrNull("Fishing")?.GetChildren().OfType<FishingSpot>() ?? [];

    /// <summary>Gets the bank the player is close enough to fish from.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The spot, or null when there is none.</returns>
    public FishingSpot? FishingAt(Vector2 feet) => Fishing.FirstOrDefault(spot => spot.Reaches(feet));

    /// <summary>Gets the garden beds here.</summary>
    public IEnumerable<GardenBed> Beds => GetNodeOrNull("Garden")?.GetChildren().OfType<GardenBed>() ?? [];

    /// <summary>Gets the garden bed the player is close enough to tend.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The nearest such bed, or null when there is none.</returns>
    public GardenBed? BedAt(Vector2 feet) => Beds.Where(bed => bed.Reaches(feet)).MinBy(bed => Mathf.Abs(bed.Position.X - feet.X));

    /// <summary>Gets the doorways here.</summary>
    public IEnumerable<Door> Doors => GetNodeOrNull("Doors")?.GetChildren().OfType<Door>() ?? [];

    /// <summary>Gets the tint the level lays over itself, if it has one.</summary>
    public CanvasModulate? Tint => GetNodeOrNull<CanvasModulate>("Dusk");

    /// <summary>How far under snow the country is at a spot.</summary>
    /// <param name="x">Where, along the level.</param>
    /// <returns>From 0 to 1.</returns>
    public float ColdAt(float x) => Transition?.Cold(x) ?? (Cold ? 1 : 0);

    /// <summary>How far gone to marsh the country is at a spot.</summary>
    /// <param name="x">Where, along the level.</param>
    /// <returns>From 0 to 1.</returns>
    public float MarshAt(float x) => Transition?.Marsh(x) ?? (Marsh ? 1 : 0);

    /// <summary>How far burnt the country is at a spot.</summary>
    /// <param name="x">Where, along the level.</param>
    /// <returns>From 0 to 1.</returns>
    public float AshAt(float x) => Transition?.Ash(x) ?? (Ash ? 1 : 0);

    /// <summary>Gets everything in the level that gives light after dark, wherever it hangs from.</summary>
    public IReadOnlyList<Glow> Glows
        => glows ??= [.. FindChildren("*", string.Empty, true, false).OfType<Glow>()];

    /// <summary>Gets the shut chest the player is close enough to open.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The chest, or null when there is none.</returns>
    public TreasureChest? ChestAt(Vector2 feet) => Chests.FirstOrDefault(chest => chest.Reaches(feet));

    /// <summary>Gets the book within reach.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The book, or null.</returns>
    public Tome? TomeAt(Vector2 feet) => Tomes.FirstOrDefault(tome => tome.Reaches(feet));

    /// <summary>Gets what the player is close enough to gather.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The nearest ripe one, or null when there is none.</returns>
    public Gatherable? GatherableAt(Vector2 feet) => Gatherables.Where(plant => plant.Reaches(feet)).MinBy(plant => Mathf.Abs(plant.Position.X - feet.X));

    /// <summary>Gets the anvil or cauldron the player is close enough to use.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The station, or null when there is none.</returns>
    public Station? StationAt(Vector2 feet) => GetNodeOrNull("Stations")?.GetChildren().OfType<Station>().FirstOrDefault(station => station.Reaches(feet));

    /// <summary>Gets the height below which the player has fallen out of the level.</summary>
    public float KillHeight => Size.Y + 44;

    /// <summary>Gets where the player starts the game; only the starting level has one.</summary>
    public Vector2 SpawnPoint => GetNode<Marker2D>("Spawn").Position;

    /// <summary>Gets the door of a name.</summary>
    /// <param name="name">The door's node name.</param>
    /// <returns>The door.</returns>
    public Door Door(string name) => GetNode<Door>($"Doors/{name}");

    /// <summary>Gets the door the player is standing in.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The door, or null away from every door.</returns>
    public Door? DoorAt(Vector2 feet) => Doors.FirstOrDefault(door => door.Reaches(feet));

    /// <summary>Gets the character the player is close enough to talk to.</summary>
    /// <param name="feet">The player's position.</param>
    /// <returns>The nearest such character, or null when there is none.</returns>
    public Npc? NpcAt(Vector2 feet)
        => Npcs
            .Where(npc => npc.Reaches(feet))
            .MinBy(npc => Mathf.Abs(npc.Position.X - feet.X));

    /// <summary>Gets whether something here is tall enough to hide behind.</summary>
    /// <param name="feet">The position to hide at.</param>
    /// <returns>Whether a bush or tall grass covers it.</returns>
    public bool CoversAt(Vector2 feet)
        => GetNodeOrNull("Cover")?.GetChildren()
            .OfType<Sprite2D>()
            .Any(cover => Math.Abs(feet.X - cover.Position.X) <= (cover.Texture.GetWidth() / 2f) - 6 && Math.Abs(feet.Y - cover.Position.Y) <= 14) == true;

    /// <summary>Draws the bushes and grass around someone crouching into them, or behind someone standing.</summary>
    /// <param name="around">Whether to draw them in front.</param>
    public void DrawCover(bool around)
    {
        if (GetNodeOrNull<Node2D>("Cover") is Node2D cover)
        {
            cover.ZIndex = around ? 4 : 0;
            cover.Modulate = new Color(1, 1, 1, around ? 0.62f : 1);
        }
    }

    /// <summary>Gets whether a point is inside the ground; thin platforms do not count.</summary>
    /// <param name="point">The point.</param>
    /// <returns>Whether something flying would stop there.</returns>
    public bool Solid(Vector2 point)
    {
        if (Gates.Any(gate => gate.Bars && gate.Frame.HasPoint(point)) || Blocks.Any(block => block.Space.HasPoint(point)))
        {
            return true;
        }

        if (GetNodeOrNull<TileMapLayer>("Terrain") is not TileMapLayer terrain)
        {
            return point.Y >= Size.Y - 44 || point.X < 0 || point.X > Size.X;
        }

        Vector2I cell = terrain.LocalToMap(point);
        if (terrain.GetCellSourceId(cell) < 0)
        {
            return point.X < 0 || point.X > Size.X;
        }

        int row = terrain.GetCellAtlasCoords(cell).Y;
        bool platform = row == 4 && terrain.TileSet.GetSource(terrain.GetCellSourceId(cell)) is TileSetAtlasSource source && source.GetAtlasGridSize().X < 8;
        bool turf = row == 0 && point.Y - (cell.Y * 32) < 6;
        return !platform && !turf;
    }

    /// <summary>Gets whether a point is under a roof that is only scenery, which keeps the rain off.</summary>
    /// <param name="point">The point.</param>
    /// <returns>Whether it lies in one of the level's sheltered areas.</returns>
    public bool Sheltered(Vector2 point)
        => GetNodeOrNull("Shelters")?.GetChildren().OfType<ReferenceRect>().Any(shelter => shelter.GetRect().HasPoint(point)) == true;

    /// <summary>Gets whether a point lies in any tile, a thin platform included.</summary>
    /// <param name="point">The point.</param>
    /// <returns>Whether something falling would break there.</returns>
    public bool Covered(Vector2 point)
        => GetNodeOrNull<TileMapLayer>("Terrain") is TileMapLayer terrain
            ? terrain.GetCellSourceId(terrain.LocalToMap(point)) >= 0
            : Solid(point);

    /// <summary>Gets how far there is from somewhere up to whatever is overhead.</summary>
    /// <param name="feet">Where to look up from.</param>
    /// <returns>The distance in pixels, or 0 under the open sky.</returns>
    public float Clearance(Vector2 feet)
    {
        if (GetNodeOrNull<TileMapLayer>("Terrain") is not TileMapLayer terrain)
        {
            return 0;
        }

        Vector2I cell = terrain.LocalToMap(feet - new Vector2(0, 8));
        for (int y = cell.Y; y >= 0; y--)
        {
            if (terrain.GetCellSourceId(new Vector2I(cell.X, y)) >= 0)
            {
                return feet.Y - ((y + 1) * 32);
            }
        }

        return 0;
    }

    /// <summary>Gets how far along flat ground something standing somewhere could walk.</summary>
    /// <param name="feet">Where it stands.</param>
    /// <param name="margin">How far it reaches to either side of where it stands.</param>
    /// <returns>The leftmost and rightmost positions, keeping all of it short of drops and walls.</returns>
    public (float Minimum, float Maximum) GroundSpan(Vector2 feet, float margin = 12)
    {
        if (GetNodeOrNull<TileMapLayer>("Terrain") is not TileMapLayer terrain)
        {
            return (12, Size.X - 12);
        }

        Vector2I under = terrain.LocalToMap(feet + new Vector2(0, 8));
        bool Walkable(int x) => terrain.GetCellSourceId(new Vector2I(x, under.Y)) >= 0 && terrain.GetCellSourceId(new Vector2I(x, under.Y - 1)) < 0;
        if (!Walkable(under.X))
        {
            return (feet.X, feet.X);
        }

        int left = under.X;
        while (Walkable(left - 1))
        {
            left--;
        }

        int right = under.X;
        while (Walkable(right + 1))
        {
            right++;
        }

        float start = (left * 32) + margin;
        float end = ((right + 1) * 32) - margin;

        // Nothing on its rounds passes a gateway on the same floor, open or shut.
        foreach (Gate gate in Gates.Where(gate => Mathf.Abs(gate.Position.Y - feet.Y) < 16))
        {
            if (gate.Position.X > feet.X)
            {
                end = Math.Min(end, gate.Position.X - 8 - margin);
            }
            else
            {
                start = Math.Max(start, gate.Position.X + 8 + margin);
            }
        }

        // Ground narrower than what stands on it leaves only the middle.
        return start <= end ? (start, end) : ((start + end) / 2, (start + end) / 2);
    }

    /// <summary>Gets the point to come back to after moving past checkpoints, in either direction.</summary>
    /// <param name="from">The player's previous horizontal position.</param>
    /// <param name="to">The player's horizontal position now.</param>
    /// <param name="current">The point the player currently comes back to.</param>
    /// <param name="height">How low the player's feet are now, which matters in a place of several floors.</param>
    /// <returns>The passed checkpoint nearest the player, or the current point when none was passed.</returns>
    public Vector2 Checkpoint(float from, float to, Vector2 current, float height = 0)
        => GetNodeOrNull("Checkpoints")?.GetChildren()
            .OfType<Marker2D>()
            .Select(marker => marker.Position)
            .Where(position => position.X >= Mathf.Min(from, to) && position.X <= Mathf.Max(from, to) && (!Storeyed || Mathf.Abs(position.Y - height) <= 40))
            .OrderBy(position => Mathf.Abs(position.X - to))
            .Select(position => (Vector2?)position)
            .FirstOrDefault() ?? current;
}
