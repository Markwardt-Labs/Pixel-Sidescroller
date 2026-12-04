namespace Markwardt.PixelSidescroller;

/// <summary>
/// Keeps the game in step with the others sharing it: tells them where the local player is, draws them, passes
/// on what happens, and says whether this machine simulates the level or mirrors it. The host also admits
/// players, decides who simulates each level and passes joiners' messages between them.
/// </summary>
internal sealed partial class CoopSync : Node2D
{
    private readonly int playerSteps = 2;
    private readonly int worldSteps = 3;
    private readonly Dictionary<int, Companion> companions = new();
    private readonly Dictionary<Location, int> owners = new();
    private readonly List<Cue> cues = [];
    private Player player = null!;
    private Battlefield battlefield = null!;
    private Func<Location, Level?> levels = _ => null;
    private Whereabouts here = new();
    private CoopRole role;
    private Location? told;
    private Appearance? shown;
    private int step;

    /// <summary>Raised with a few words about who has come and gone.</summary>
    public event Action<string>? Said;

    /// <summary>Occurs when a pot the local player broke was found to be broken by whoever simulates its level.</summary>
    public event Action<Urn>? Broke;

    /// <summary>Raised, for a joiner, once the shared game is over.</summary>
    public event Action<string>? Ended;

    /// <summary>Gets or sets whether the local player's hound is with them, which the others are told.</summary>
    public bool Hound { get; set; }

    /// <summary>Gets or sets where the hound's sheet is found, for drawing the others' hounds.</summary>
    public Func<Texture2D?>? HoundArt { get; set; }

    /// <summary>Gets or sets the connection.</summary>
    [Inject]
    public ICoopSession? Session { get; set; }

    /// <summary>Gets or sets who is in which level, which the host keeps.</summary>
    [Inject]
    public ILevelRoster? Roster { get; set; }

    /// <summary>Gets or sets what composes the others' pictures.</summary>
    [Inject]
    public IOutfitter? Outfitter { get; set; }

    /// <summary>Gets whether anyone else is in the game.</summary>
    public bool Shared => role == CoopRole.Guest || (role == CoopRole.Host && Session!.Guests.Count > 0);

    /// <summary>Gets whether anyone else is in the local player's level.</summary>
    public bool Company => Occupied(here.Location);

    /// <summary>Gets the other players.</summary>
    public IReadOnlyCollection<Companion> Companions => companions.Values;

    private int Self => Session?.Self ?? 1;

    /// <summary>Connects it to the game it keeps in step.</summary>
    /// <param name="player">The local player.</param>
    /// <param name="battlefield">The local fight.</param>
    /// <param name="levels">Finds a location's level, if it is loaded.</param>
    public void Bind(Player player, Battlefield battlefield, Func<Location, Level?> levels)
    {
        this.player = player;
        this.battlefield = battlefield;
        this.levels = levels;
        battlefield.Asked += OnAsked;
        battlefield.Struck += OnStruck;
        battlefield.Weighed += OnWeighed;
        battlefield.Cued += OnCued;
        battlefield.EnemyDefeated += OnEnemyDefeated;
    }

    /// <summary>Takes in what has arrived and sends what is new. Called once in each physics step.</summary>
    /// <param name="whereabouts">The local player's situation.</param>
    /// <param name="delta">Seconds since the previous step.</param>
    public void Step(Whereabouts whereabouts, double delta)
    {
        if (Session is null || Roster is null)
        {
            return;
        }

        here = whereabouts;
        if (Session.Role != role)
        {
            Begin(Session.Role);
        }

        if (role is not (CoopRole.Host or CoopRole.Guest))
        {
            return;
        }

        foreach (CoopEvent happened in Session.Poll(delta))
        {
            Handle(happened);
            if (happened.Kind == CoopEventKind.Ended)
            {
                return;
            }
        }

        Report();
        Arrange();
        Send(++step);
    }

    /// <summary>Takes in that the local player is somewhere new, ahead of the next step.</summary>
    /// <param name="whereabouts">The local player's situation.</param>
    public void Moved(Whereabouts whereabouts)
    {
        here = whereabouts;
        if (Session is not null && Roster is not null && role is CoopRole.Host or CoopRole.Guest && Session.Role == role)
        {
            Report();
            Arrange();
        }
    }

    /// <summary>Gets whether anyone else is in a level.</summary>
    /// <param name="location">The level.</param>
    /// <returns>Whether someone is.</returns>
    public bool Occupied(Location location) => Shared && companions.Values.Any(companion => companion.Location == location);

    /// <summary>Tells the others that the local player has picked a plant.</summary>
    /// <param name="location">Where it grows.</param>
    /// <param name="plant">The plant.</param>
    public void Gathered(Location location, Gatherable plant)
    {
        if (Shared)
        {
            Session!.Send(new Packet { Gathering = new Gathering { Location = (int)location, Plant = plant.Name, Seconds = (float)plant.Remaining } });
        }
    }

    /// <summary>Tells the others that a pot has been broken, and by whom.</summary>
    /// <param name="location">Where it stands.</param>
    /// <param name="urn">The pot.</param>
    /// <param name="breaker">The number of the player who broke it.</param>
    public void Smashed(Location location, Urn urn, int breaker)
    {
        if (Shared)
        {
            Session!.Send(new Packet { Gathering = new Gathering { Location = (int)location, Plant = urn.Name, Seconds = (float)urn.Remaining, Breaker = breaker } });
        }
    }

    private void Begin(CoopRole next)
    {
        role = next;
        foreach (Companion companion in companions.Values)
        {
            companion.QueueFree();
        }

        companions.Clear();
        owners.Clear();
        cues.Clear();
        Roster!.Clear();
        told = null;
        shown = null;
        battlefield.Self = Self;
        battlefield.Shared = false;
        battlefield.Away = false;
        battlefield.Mirrored = false;
        battlefield.Others = [];
        if (next == CoopRole.Guest && Session!.Welcome is Welcome welcome)
        {
            foreach (Gathering gathered in welcome.Gathered)
            {
                Wither(gathered);
            }
        }
    }

    // What changes rarely is told when it changes.
    private void Report()
    {
        if (told != here.Location)
        {
            told = here.Location;
            if (role == CoopRole.Host)
            {
                Place(Self, here.Location);
            }
            else
            {
                Session!.Send(new Packet { Moved = new Moved { Location = (int)here.Location } });
            }
        }

        if (shown != here.Appearance)
        {
            shown = here.Appearance;
            if (Shared)
            {
                Session!.Send(new Packet { Look = here.Appearance.ToLook() });
            }
        }
    }

    private void Arrange()
    {
        battlefield.Self = Self;
        battlefield.Shared = Shared;
        battlefield.Away = Shared && here.Away;
        battlefield.Mirrored = Shared && owners.TryGetValue(here.Location, out int owner) && owner != Self;
        battlefield.Others = [.. companions.Values.Where(companion => companion.Location == here.Location).Select(companion => companion.Describe()).OfType<Fighter>()];
        foreach (Companion companion in companions.Values)
        {
            companion.Visible = companion.Location == here.Location;
        }
    }

    private void Send(int step)
    {
        if (!Shared)
        {
            cues.Clear();
            return;
        }

        if (step % playerSteps == 0)
        {
            Session!.Send(new Packet { Player = Describe() });
        }

        if (battlefield.Mirrored || !Company)
        {
            cues.Clear();
            return;
        }

        if (cues.Count > 0)
        {
            Cues batch = new() { Location = (int)here.Location };
            batch.Items.AddRange(cues.Take(64));
            cues.Clear();
            Spread(new Packet { Cues = batch }, here.Location);
        }

        if (step % worldSteps == 0)
        {
            WorldUpdate world = battlefield.Capture();
            world.Location = (int)here.Location;
            Spread(new Packet { World = world }, here.Location);
        }
    }

    private PlayerUpdate Describe()
    {
        Fighter local = battlefield.Local();
        (int frame, Vector2 offset, int mountFrame) = player.Picture;
        return new PlayerUpdate
        {
            Location = (int)here.Location,
            X = local.Position.X,
            Y = local.Position.Y,
            VelocityX = here.Away ? 0 : local.Velocity.X,
            VelocityY = here.Away ? 0 : local.Velocity.Y,

            // A spin shows them turned about; which way they truly face matters to nobody while it lasts.
            FacingRight = local.FacingRight != player.Pose.Turned,
            Frame = frame,
            Aiming = player.Pose.Aim is not null,
            Aim = player.Pose.Aim ?? 0,
            Draw = player.Pose.Aim is null ? 0 : BowAim.Stage(player.Pose),
            OffsetX = offset.X,
            OffsetY = offset.Y,
            Mounted = local.Mounted,
            Mount = (int)(player.Mount?.Kind ?? MountKind.Horse),
            MountFrame = mountFrame,
            Galloping = local.Galloping,
            Style = (int)local.Style,
            Worn = (int)player.Shown,
            Weapon = (int)local.Weapon,
            Stance = (int)local.Stance,
            Concealed = local.Concealed,
            Down = local.Down,
            Away = here.Away,
            Evading = local.Evading,
            Executing = local.Executing,
            BodyWidth = local.Body.Size.X,
            BodyHeight = local.Body.Size.Y,
            Traits = local.Traits.Bits,
            Coating = (int)local.Coating,
            Hound = Hound,
            Melee = local.Melee,
            Arrows = local.Arrows,
            Spells = local.Spells,
            Mastery = local.Mastery.Bits,
            TrampleDamage = local.TrampleDamage,
            TrampleHit = (int)local.TrampleHit,
        };
    }

    private void Handle(CoopEvent happened)
    {
        switch (happened.Kind)
        {
            case CoopEventKind.Arrived:
                Admit(happened.Player);
                break;
            case CoopEventKind.Departed:
                Depart(happened.Player);
                Session!.Send(new Packet { Departure = new Departure { Player = happened.Player } });
                Place(happened.Player, null);
                break;
            case CoopEventKind.Message when role == CoopRole.Host:
                Serve(happened.Player, happened.Packet!);
                break;
            case CoopEventKind.Message:
                Receive(happened.Packet!);
                break;
            case CoopEventKind.Ended:
                Begin(CoopRole.Alone);
                Ended?.Invoke(happened.Reason);
                break;
        }
    }

    private void Admit(int joiner)
    {
        Welcome welcome = new() { World = here.World, Location = (int)here.Location, X = here.Arrival.X, Y = here.Arrival.Y };
        foreach (Location location in Enum.GetValues<Location>())
        {
            welcome.Gathered.AddRange((levels(location)?.Gatherables ?? [])
                .Where(plant => !plant.Ripe)
                .Select(plant => new Gathering { Location = (int)location, Plant = plant.Name, Seconds = (float)plant.Remaining }));
        }

        foreach (Location location in Enum.GetValues<Location>())
        {
            welcome.Gathered.AddRange((levels(location)?.Urns ?? [])
                .Where(urn => !urn.Whole)
                .Select(urn => new Gathering { Location = (int)location, Plant = urn.Name, Seconds = (float)urn.Remaining }));
        }

        Session!.Admit(joiner, welcome);
        Session.Send(new Packet { To = joiner, Look = here.Appearance.ToLook() });
        foreach (Companion other in companions.Values.Where(other => other.Player != joiner))
        {
            Session.Send(new Packet { From = other.Player, To = joiner, Look = other.Appearance.ToLook() });
        }

        Meet(joiner);
        Announce(joiner);
        Said?.Invoke($"Player {joiner} joined");
    }

    // A joiner's message: acted on here where it concerns the host, and passed to whoever else it concerns.
    private void Serve(int sender, Packet packet)
    {
        switch (packet.BodyCase)
        {
            case Packet.BodyOneofCase.Look:
                Meet(sender).Appearance = packet.Look.ToAppearance();
                Meet(sender).Redress();
                Forward(packet, 0);
                break;
            case Packet.BodyOneofCase.Moved when Enum.IsDefined((Location)packet.Moved.Location):
                Place(sender, (Location)packet.Moved.Location);
                break;
            case Packet.BodyOneofCase.Player:
                Meet(sender).Apply(packet.Player);
                Forward(packet, 0);
                break;
            case Packet.BodyOneofCase.World when Simulates(sender, packet.World.Location):
                Relay(packet, (Location)packet.World.Location);
                break;
            case Packet.BodyOneofCase.Cues when Simulates(sender, packet.Cues.Location):
                Relay(packet, (Location)packet.Cues.Location);
                break;
            case Packet.BodyOneofCase.Defeat when Simulates(sender, packet.Defeat.Location):
                Relay(packet, (Location)packet.Defeat.Location);
                break;
            case Packet.BodyOneofCase.Deed when owners.TryGetValue((Location)packet.Deed.Location, out int owner) && Roster!.Of(sender) == (Location)packet.Deed.Location:
                if (owner == Self)
                {
                    Receive(packet);
                }
                else
                {
                    Forward(packet, owner);
                }

                break;
            case Packet.BodyOneofCase.Blow when Simulates(sender, packet.Blow.Location):
            case Packet.BodyOneofCase.Feedback:
                if (packet.To == Self)
                {
                    Receive(packet);
                }
                else if (packet.To != 0)
                {
                    Forward(packet, packet.To);
                }

                break;
            case Packet.BodyOneofCase.Gathering:
                Receive(packet);
                Forward(packet, 0);
                break;
        }
    }

    private void Receive(Packet packet)
    {
        int sender = packet.From;
        switch (packet.BodyCase)
        {
            case Packet.BodyOneofCase.Look when Another(sender):
                Meet(sender).Appearance = packet.Look.ToAppearance();
                Meet(sender).Redress();
                break;
            case Packet.BodyOneofCase.Player when Another(sender):
                Meet(sender).Apply(packet.Player);
                break;
            case Packet.BodyOneofCase.Departure:
                Depart(packet.Departure.Player);
                break;
            case Packet.BodyOneofCase.Owners:
                owners.Clear();
                foreach (Ownership level in packet.Owners.Levels)
                {
                    owners[(Location)level.Location] = level.Player;
                }

                break;
            case Packet.BodyOneofCase.World when packet.World.Location == (int)here.Location:
                battlefield.Reflect(packet.World);
                break;
            case Packet.BodyOneofCase.Cues when packet.Cues.Location == (int)here.Location:
                foreach (Cue cue in packet.Cues.Items.Take(64))
                {
                    battlefield.Replay(cue);
                }

                break;
            case Packet.BodyOneofCase.Defeat when packet.Defeat.Location == (int)here.Location:
                battlefield.Reward(packet.Defeat.Enemy);
                break;
            case Packet.BodyOneofCase.Deed when packet.Deed.Location == (int)here.Location:
                if (companions.GetValueOrDefault(sender)?.Describe() is Fighter actor)
                {
                    battlefield.Perform(actor, packet.Deed);
                }

                break;
            case Packet.BodyOneofCase.Blow when packet.Blow.Location == (int)here.Location:
                battlefield.Suffer(packet.Blow);
                break;
            case Packet.BodyOneofCase.Feedback:
                battlefield.Feel(packet.Feedback);
                break;
            case Packet.BodyOneofCase.Gathering:
                Wither(packet.Gathering);
                break;
        }
    }

    // Even the host is not taken at its word about how many players there are.
    private bool Another(int other) => other != Self && (companions.ContainsKey(other) || companions.Count < Session!.Capacity - 1);

    private Companion Meet(int other)
    {
        if (!companions.TryGetValue(other, out Companion? companion))
        {
            companion = companions[other] = this.Add(new Companion { Name = $"Player{other}", Player = other, Outfitter = Outfitter, MountArt = player.MountTexture, HoundArt = HoundArt });

            // A joiner learns of the others from their first messages, and tells them how it looks in turn.
            shown = null;
        }

        return companion;
    }

    private void Depart(int other)
    {
        if (companions.Remove(other, out Companion? companion))
        {
            Said?.Invoke($"{companion.Title} left");
            companion.QueueFree();
        }
    }

    private bool Simulates(int sender, int location) => owners.TryGetValue((Location)location, out int owner) && owner == sender;

    // The host's record of who is where, and so of who simulates what.
    private void Place(int who, Location? location)
    {
        if (location is Location there)
        {
            Roster!.Place(who, there);
        }
        else
        {
            Roster!.Remove(who);
        }

        owners.Clear();
        foreach ((Location level, int owner) in Roster.Owners)
        {
            owners[level] = owner;
        }

        Announce(0);
    }

    private void Announce(int to)
    {
        Owners message = new();
        message.Levels.AddRange(owners.Select(pair => new Ownership { Location = (int)pair.Key, Player = pair.Value }));
        Session!.Send(new Packet { To = to, Owners = message });
    }

    // To one player: for a joiner everything goes by way of the host, which reads who it is for.
    private void Forward(Packet packet, int to)
    {
        packet.To = to;
        Session!.Send(packet);
    }

    // From the player simulating a level to the others in it, by way of the host.
    private void Relay(Packet packet, Location location)
    {
        foreach (int other in Roster!.In(location).Where(other => other != packet.From && other != Self))
        {
            Forward(packet, other);
        }

        if (location == here.Location)
        {
            Receive(packet);
        }
    }

    private void Spread(Packet packet, Location location)
    {
        if (role != CoopRole.Host)
        {
            Session!.Send(packet);
            return;
        }

        foreach (int other in Roster!.In(location).Where(other => other != Self))
        {
            Forward(packet, other);
        }
    }

    // Plants and pots are both picked clean for everyone, but what was in a pot goes to whoever broke it.
    private void Wither(Gathering gathering)
    {
        if (!Enum.IsDefined((Location)gathering.Location) || levels((Location)gathering.Location) is not Level level)
        {
            return;
        }

        level.Gatherables.FirstOrDefault(plant => plant.Name == gathering.Plant)?.Wither(gathering.Seconds);
        if (level.Urns.FirstOrDefault(urn => urn.Name == gathering.Plant) is Urn urn)
        {
            urn.Wither(gathering.Seconds);
            if (gathering.Breaker == Self)
            {
                Broke?.Invoke(urn);
            }
        }
    }

    private void OnAsked(Deed deed)
    {
        if (Shared && owners.TryGetValue(here.Location, out int owner))
        {
            deed.Location = (int)here.Location;
            Forward(new Packet { Deed = deed }, owner);
        }
    }

    private void OnStruck(int victim, Blow blow)
    {
        if (Shared)
        {
            blow.Location = (int)here.Location;
            Forward(new Packet { Blow = blow }, victim);
        }
    }

    private void OnWeighed(int actor, Feedback feedback)
    {
        if (Shared)
        {
            Forward(new Packet { Feedback = feedback }, actor);
        }
    }

    private void OnCued(Cue cue) => cues.Add(cue);

    private void OnEnemyDefeated(Enemy enemy)
    {
        if (Company && !battlefield.Mirrored)
        {
            Spread(new Packet { Defeat = new Defeat { Location = (int)here.Location, Enemy = battlefield.IndexOf(enemy) } }, here.Location);
        }
    }
}
