namespace Markwardt.PixelSidescroller;

/// <summary>
/// Where the players' moves meet the enemies: resolves blows, flies projectiles, lets enemies sense and act, and
/// notices when the local player falls. It runs after the player in each physics step. In a shared game one
/// machine simulates a level and the others mirror it.
/// </summary>
internal sealed partial class Battlefield : Node2D
{
    private readonly List<Projectile> projectiles = [];
    private readonly List<Effect> effects = [];
    private readonly List<(Sprite2D Figure, double Age)> echoes = [];
    private readonly double echoSeconds = 0.24;
    private readonly float nightBlindness = 0.25f;
    private readonly List<Coin> coins = [];
    private readonly int mostCoins = 8;
    private readonly float coinReach = 72;
    private readonly float fetchReach = 80;
    private Texture2D? coinSheet;
    private readonly List<(double Wait, ProjectileKind Kind, Vector2 From, Vector2 Velocity, float Fall, float Damage, int Owner, float Ward, Coating Coating, MasterySet Mastery, float Vigor)> raining = [];
    private readonly Dictionary<ProjectileKind, Texture2D> art = new();
    private readonly Dictionary<ProjectileKind, Image> shafts = new();
    private readonly Dictionary<(Enemy Enemy, int Rider), double> trampled = new();
    private readonly Dictionary<int, Projectile> reflected = new();
    private readonly Dictionary<int, Enemy> doomed = new();
    private readonly float saddleHeight = 22;
    private readonly float questRoom = 16;
    private readonly float crushDamage = 22;
    private readonly float burnDamage = 3;
    private readonly float splinterDamage = 15;
    private readonly float splinterReach = 56;
    private readonly float crushOnEnemies = 45;
    private readonly float underDrip = 12;
    private readonly float blastReach = 56;
    private readonly float blastDamage = 30;
    private readonly float blastOnEnemies = 60;
    private readonly float spikeDamage = 14;
    private readonly float flameDamage = 16;
    private readonly float flameOnEnemies = 18;
    private readonly float spikeOnEnemies = 30;
    private readonly float spikeEarshot = 150;
    private readonly Dictionary<(Spikes Trap, int Fighter), int> gored = new();
    private readonly Dictionary<(Spikes Trap, Enemy Enemy), int> goredEnemies = new();
    private readonly Dictionary<(FlameVent Vent, int Fighter), int> scorched = new();
    private readonly Dictionary<(FlameVent Vent, Enemy Enemy), int> scorchedEnemies = new();
    private double trapClock;
    private readonly float swingVigor = 7;
    private readonly float heavyVigor = 10;
    private readonly float shotVigor = 6;
    private readonly float rainVigor = 2;
    private readonly float spellVigor = 8;
    private readonly float killVigor = 15;
    private readonly float executionVigor = 20;
    private readonly double knifeVeil = 2.5;
    private readonly float knifeFall = 120;
    private readonly float starReach = 32;
    private readonly float starHeight = 200;
    private readonly float starDrift = 70;
    private readonly double bombFuse = 1.8;
    private readonly float bombReach = 40;
    private readonly float bombOnEnemies = 40;
    private readonly double tolledFor = 3.5;
    private float feetBefore;
    private readonly float gallopImpact = 220;
    private readonly float strideSpeed = 170;
    private bool grounded = true;
    private float falling;
    private double stride;
    private Level? level;
    private Player? player;
    private int launched;
    private bool mirrored;
    private readonly double shadowSeconds = 1.5;
    private readonly float chainReach = 120;
    private readonly float conducted = 0.5f;
    private readonly float splashReach = 36;
    private readonly float soaking = 0.5f;
    private readonly float fullDrawSpeed = 539;
    private readonly float howlReach = 280;
    private readonly float ambushReach = 56;
    private readonly float ambushSpread = 240;
    private readonly HashSet<Enemy> howled = [];
    private readonly float dragFrom = 30;
    private readonly double gasHold = 0.7;
    private readonly float gasOnFighters = 18;
    private readonly float gasOnEnemies = 55;
    private readonly float gasReach = 40;
    private double breath;
    private bool choked;
    private double smoke;
    private double fallen;
    private bool reported;
    private int settled;
    private bool heralded;
    private bool roused;
    private bool uncrowned;
    private readonly HashSet<Enemy> declared = [];
    private readonly List<(double Wait, Vector2 Heart, float Ward)> swelling = [];
    private readonly double swellFor = 0.9;
    private readonly float swellReach = 52;
    private readonly float swellOnFighters = 20;
    private readonly float swellOnEnemies = 30;
    private double echoWait;

    /// <summary>Raised once the defeated player has lain long enough to be brought back.</summary>
    public event Action? PlayerFell;

    /// <summary>Raised when the player's move uses the item at hand.</summary>
    public event Action? ItemUsed;

    /// <summary>Raised when a blow that poisons gets through to the local player.</summary>
    public event Action? Poisoned;

    /// <summary>Occurs when web clings to the local player.</summary>
    public event Action? Webbed;

    /// <summary>Occurs when a snowball gets through to the local player.</summary>
    public event Action? Numbed;

    /// <summary>Occurs when a pot is broken, with the number of the player who broke it.</summary>
    public event Action<Urn, int>? Smashed;

    /// <summary>Raised when an enemy falls.</summary>
    public event Action<Enemy>? EnemyDefeated;

    /// <summary>Gets how many coins are out and not yet picked up.</summary>
    public int Dropped => coins.Sum(coin => coin.Value);

    /// <summary>Raised as coins are picked up, with how many.</summary>
    public event Action<int>? CoinsCollected;

    /// <summary>Raised, while mirroring, with what the local player did that the simulating player must carry out.</summary>
    public event Action<Deed>? Asked;

    /// <summary>Raised when an enemy's attack lands on a player at another machine.</summary>
    public event Action<int, Blow>? Struck;

    /// <summary>Raised when a blow of a player at another machine has weight for them to feel.</summary>
    public event Action<int, Feedback>? Weighed;

    /// <summary>Raised, while simulating for others, with each picture and noise they should see and hear.</summary>
    public event Action<Cue>? Cued;

    /// <summary>Gets or sets the local player's number.</summary>
    public int Self { get; set; } = 1;

    /// <summary>Gets or sets who picks champions.</summary>
    [Inject]
    public IChampions? Champions { get; set; }

    /// <summary>Gets or sets whether the player is seasoned enough for champions to be about.</summary>
    public bool Seasoned { get; set; }

    /// <summary>Gets or sets whether others share the game, so that nothing here may stand still for one player.</summary>
    public bool Shared { get; set; }

    /// <summary>Gets or sets whether the local player is out of the fight for now, in a shared game.</summary>
    public bool Away { get; set; }

    /// <summary>Gets or sets the other players in this level.</summary>
    public IReadOnlyList<Fighter> Others { get; set; } = [];

    /// <summary>
    /// Gets or sets whether another machine simulates this level, so that enemies and projectiles here only show
    /// what it reports.
    /// </summary>
    public bool Mirrored
    {
        get => mirrored;
        set
        {
            if (mirrored == value)
            {
                return;
            }

            mirrored = value;

            // What was in the air belonged to whichever machine was simulating.
            ClearAir();

            // A boss already fighting has had its entrance.
            heralded = Boss is not null;
        }
    }

    /// <summary>Gets or sets what forged gear and potions add to the fight.</summary>
    public Boons Boons { get; set; } = Boons.None;

    /// <summary>Gets or sets the enemies' senses.</summary>
    [Inject]
    public IPerception? Perception { get; set; }

    /// <summary>Gets or sets the story that decides when the dormant wake.</summary>
    [Inject]
    public IStory? Story { get; set; }

    /// <summary>Gets or sets what picks a number below the one given, which decides the company each chamber holds.</summary>
    public Func<int, int> Company { get; set; } = Random.Shared.Next;

    /// <summary>Gets or sets the rules of the pit's trials; null where none are held.</summary>
    [Inject]
    public IGauntlet? Gauntlet { get; set; }

    /// <summary>Gets where the trial under way stands.</summary>
    public TrialState Trial => Gauntlet?.State ?? default;

    /// <summary>Gets whether a trial could be started here now.</summary>
    public bool CanTrial
        => Gauntlet is not null && !Trial.Running && level is not null
            && level.Enemies.Any(enemy => enemy.Trial > 0)
            && !level.Enemies.Any(enemy => enemy.Trial > 0 && enemy.Started && !enemy.Sleeping && enemy.Brain!.Alive);

    /// <summary>Gets or sets where sound effects are asked for.</summary>
    [Inject]
    public ISounds? Sounds { get; set; }

    /// <summary>Gets or sets the arrow's art.</summary>
    [Inject(EffectKeys.Arrow)]
    public IAsset<Texture2D>? ArrowArt { get; set; }

    /// <summary>Gets or sets the enemy arrow's art.</summary>
    [Inject(EffectKeys.EnemyArrow)]
    public IAsset<Texture2D>? EnemyArrowArt { get; set; }

    /// <summary>Gets or sets the fire bolt's art.</summary>
    [Inject(EffectKeys.Firebolt)]
    public IAsset<Texture2D>? FireboltArt { get; set; }

    /// <summary>Gets or sets the stone's art.</summary>
    [Inject(EffectKeys.Stone)]
    public IAsset<Texture2D>? StoneArt { get; set; }

    /// <summary>Gets or sets the coin's art.</summary>
    [Inject(EffectKeys.Coin)]
    public IAsset<Texture2D>? CoinArt { get; set; }

    /// <summary>Gets the boss that has taken up the fight, or null when there is none.</summary>
    public Enemy? Boss
        => Living.FirstOrDefault(enemy => enemy.Brain!.Stats.Boss
            && (enemy.Brain!.Health < enemy.Brain.Stats.Health || enemy.Brain.State is not (EnemyState.Patrol or EnemyState.Suspicious)));

    /// <summary>Gets or sets how far night has come on where the fight is, from 0 to 1.</summary>
    public float Night { get; set; }

    /// <summary>Gets or sets where a hound is, which fetches the coins lying about it; null without one.</summary>
    public Vector2? Fetcher { get; set; }

    /// <summary>Gets or sets how hard it is raining on the fight, from 0 to 1.</summary>
    public float Rainfall { get; set; }

    /// <summary>
    /// Gets what words and marks over the world are tinted by, which undoes the dark so that they read as well by night.
    /// </summary>
    public Color Undimmed { get; private set; } = Colors.White;

    /// <summary>Keeps what is written over the world bright under a tint laid over it all.</summary>
    /// <param name="undimmed">What undoes the tint.</param>
    public void Brighten(Color undimmed)
    {
        Undimmed = undimmed;

        // An enemy's own drawing is its bar and marks; its picture is a child, and is left to the dark.
        foreach (Enemy enemy in Foes)
        {
            enemy.SelfModulate = undimmed;
        }

        foreach (Effect effect in effects.Where(effect => IsInstanceValid(effect) && effect.Kind is EffectKind.Text or EffectKind.Blast))
        {
            effect.Modulate = undimmed;
        }
    }

    /// <summary>Gets or sets whether everything stands still, as during a conversation.</summary>
    public bool Paused { get; set; }

    private IEnumerable<Enemy> Foes => level?.Enemies.Where(enemy => enemy.Brain is not null && !enemy.Sleeping) ?? [];

    private IEnumerable<Enemy> Living => Foes.Where(enemy => enemy.Brain!.Alive);

    /// <inheritdoc />
    public override async void _Ready()
    {
        await Load(ProjectileKind.Arrow, ArrowArt);
        await Load(ProjectileKind.EnemyArrow, EnemyArrowArt);
        await Load(ProjectileKind.Firebolt, FireboltArt);
        await Load(ProjectileKind.Stone, StoneArt);
        if (CoinArt is not null)
        {
            coinSheet = await CoinArt.Load();
        }
    }

    /// <summary>Moves the fight to a level, clearing the air and putting every enemy back.</summary>
    /// <param name="level">The level.</param>
    /// <param name="player">The player in it.</param>
    /// <param name="keep">Whether others are fighting on in it, so that only the local player starts over.</param>
    public void Enter(Level level, Player player, bool keep = false)
    {
        // What was dropped is the player's, picked up or not.
        foreach (Coin coin in coins)
        {
            CoinsCollected?.Invoke(coin.Value);
            coin.QueueFree();
        }

        coins.Clear();
        // A trial belongs to the place it is held, and is not carried out of it.
        if (this.level != level)
        {
            Gauntlet?.Reset();
        }

        this.level = level;
        this.player = player;
        foreach ((Sprite2D figure, _) in echoes)
        {
            figure.QueueFree();
        }

        echoes.Clear();
        smoke = 0;
        fallen = 0;
        reported = false;
        grounded = true;
        falling = 0;
        stride = 0;
        player.Slick = false;
        player.Bogged = false;
        breath = 0;
        choked = false;
        feetBefore = player.Position.Y;
        player.CanExecute = false;
        player.Concealed = false;
        level.DrawCover(false);
        if (keep)
        {
            return;
        }

        foreach (Effect effect in effects.Where(IsInstanceValid))
        {
            effect.QueueFree();
        }

        effects.Clear();
        ClearAir();
        Gauntlet?.Reset();
        trampled.Clear();
        doomed.Clear();
        gored.Clear();
        goredEnemies.Clear();
        scorched.Clear();
        scorchedEnemies.Clear();
        foreach (Shrine shrine in level.Shrines)
        {
            shrine.Restore();
        }

        howled.Clear();
        settled = 0;
        trapClock = 0;
        heralded = false;
        declared.Clear();
        swelling.Clear();

        // Crowned once every enemy has its wits, which one just brought into the tree may not yet.
        uncrowned = true;
        foreach (Enemy enemy in level.Enemies)
        {
            enemy.Revive(level);
        }

        foreach (Dripstone drip in level.Dripstones)
        {
            drip.Restore();
        }

        foreach (Keg keg in level.Kegs)
        {
            keg.Restore();
        }

        foreach (GasVent vent in level.Vents)
        {
            vent.Restore();
        }

        foreach (Crumble ledge in level.Crumbles)
        {
            ledge.Restore();
        }

        Reset(level);
    }

    /// <summary>
    /// Marks the chambers a trip being taken up had already cleared, whose companies are then found fallen. To be called
    /// just after entering their level.
    /// </summary>
    /// <param name="chambers">How many, from the first.</param>
    public void Settle(int chambers) => settled = chambers;

    /// <summary>Pulls a lever, and with it every lever working the same thing.</summary>
    /// <param name="lever">The lever.</param>
    public void Pull(Lever lever)
    {
        if (level is null)
        {
            return;
        }

        if (Mirrored)
        {
            Asked?.Invoke(new Deed { Lever = level.Levers.ToList().IndexOf(lever) + 1 });
            return;
        }

        bool thrown = !lever.Thrown;
        foreach (Lever other in level.Levers.Where(other => other.Link == lever.Link))
        {
            other.Set(thrown);
        }

        Noise(Sound.Lever);
    }

    // Everything that moves in a tower goes back to how it was found, so that nobody is ever shut in by a visit before.
    private void Reset(Level entered)
    {
        foreach (Lever lever in entered.Levers)
        {
            lever.Set(false);
        }

        foreach (PressurePlate plate in entered.Plates)
        {
            plate.Set(false);
        }

        foreach (Chime chime in entered.Chimes)
        {
            chime.Restore();
        }

        foreach (Gate gate in entered.Gates)
        {
            gate.Restore();
        }

        foreach (Block block in entered.Blocks)
        {
            block.Restore();
        }

        foreach (Lift lift in entered.Lifts)
        {
            lift.Keep(0);
        }
    }

    // What every machine works out for itself: the wind, the gates and whatever the local player leans on.
    private void Works(IPlayerCombat combat, double delta)
    {
        foreach (Updraft updraft in level!.Updrafts)
        {
            updraft.Blowing = updraft.Link.Length == 0 || level.Powered(updraft.Link);
        }

        player!.Lifted = !Away && !combat.Defeated && level.Updrafts.Any(updraft => updraft.Carries(player.Position));
        player.Featherlight = Boons.Gliding;
        player.Spring = Boons.Leap;
        if (!Away && !combat.Defeated)
        {
            List<Block> blocks = [.. level.Blocks];
            for (int i = 0; i < blocks.Count; i++)
            {
                if (!blocks[i].PushedBy(player.Body, player.Heading))
                {
                    continue;
                }

                if (Mirrored)
                {
                    Asked?.Invoke(new Deed { Push = new Push { Block = i, Direction = player.Heading } });
                }
                else
                {
                    Shove(blocks[i], player.Heading, delta);
                }
            }
        }

        List<Rect2> standing = [player.Body, .. Others.Where(other => !other.Away).Select(other => other.Body), .. Living.Select(enemy => enemy.Body), .. level.Blocks.Select(block => block.Space)];
        foreach (Gate gate in level.Gates)
        {
            if (gate.Advance(gate.Seals > 0 ? level.Cleared(gate.Seals) : level.Powered(gate.Link), standing.Any(body => body.Intersects(gate.Frame)), delta))
            {
                Sounds?.Play(Sound.Gate);
            }
        }
    }

    // A block only slides into empty space: never through anyone, and never into another block or a shut gate.
    private void Shove(Block block, int direction, double delta)
    {
        float x = block.Toward(direction, delta);
        Rect2 front = new(x + (direction * block.Half) - 1, block.Position.Y - 30, 2, 28);
        bool blocked = Living.Any(enemy => enemy.Body.Intersects(front))
            || Others.Any(other => !other.Away && other.Body.Intersects(front))
            || level!.Blocks.Any(other => other != block && other.Space.Intersects(front))
            || level.Gates.Any(gate => gate.Bars && gate.Frame.Intersects(front));
        if (!blocked)
        {
            block.Slide(x);
        }
    }

    // Weight on the plates and the sounding of the bells are for the simulating machine to say.
    private void AdvanceWorks(IReadOnlyList<Fighter> fighters, double delta)
    {
        foreach (PressurePlate plate in level!.Plates)
        {
            bool borne = fighters.Any(fighter => !fighter.Away && plate.Bears(fighter.Position))
                || level.Blocks.Any(block => plate.Bears(block.Position))
                || Living.Any(enemy => !enemy.Brain!.Stats.Flies && plate.Bears(enemy.Position));
            if (plate.Set(borne))
            {
                Noise(Sound.Lever);
            }
        }

        foreach (Chime chime in level.Chimes)
        {
            chime.Advance(delta);
        }
    }

    private void Ring(Chime chime)
    {
        if (Mirrored || !chime.Ring())
        {
            return;
        }

        Noise(Sound.Chime);
        Tell(chime.Position + new Vector2(0, -44), "BONG", new Color(1, 0.85f, 0.4f));
        MakeNoise(chime.Position, 170);
        foreach (Enemy great in Living.Where(enemy => enemy.Brain!.Stats.Boss && Math.Abs(enemy.Position.X - chime.Position.X) <= chime.Toll && Math.Abs(enemy.Position.Y - chime.Position.Y) < 80).ToList())
        {
            great.Brain!.Daze(tolledFor);
            Tell(Over(great, 28), "REELING", new Color(1, 0.8f, 0.3f));
        }
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (Paused || level is null || player?.Combat is not IPlayerCombat combat || Perception is null)
        {
            return;
        }

        // The instant a blow lands, only the pictures of it move. Others do not wait for it.
        if (player.Frozen && !Shared)
        {
            AdvanceEffects(delta);
            return;
        }

        Footwork(delta);
        Bounce(delta);
        Creak(delta);
        Works(combat, delta);

        // Ice is only felt underfoot: a leap from it steers like any other.
        player.Slick = player.IsOnFloor() && !Boons.SureFooted && level.IceAt(player.Position);
        Wade();
        Breathe(delta);
        Keep(delta);
        Echo(delta);
        smoke = Math.Max(smoke - delta, 0);
        player.Concealed = Boons.Veiled || (!player.Mounted && (smoke > 0 || (combat.Crouching && level.CoversAt(player.Position))));
        level.DrawCover(combat.Crouching);
        foreach (Enemy enemy in level.Enemies.Where(enemy => !enemy.Started))
        {
            enemy.Revive(level);
        }

        Unpack();
        Awaken();
        Crown();

        if (Mirrored)
        {
            foreach (CombatEvent move in player.TakeEvents())
            {
                Ask(move);
            }

            foreach (Projectile projectile in reflected.Values)
            {
                projectile.Fly(delta);
            }
        }
        else
        {
            Haunt();
            Simulate(delta);
        }

        Graze(combat);
        Herald(combat);
        AdvanceCoins(delta);
        AdvanceEffects(delta);
        MarkExecution(Local(), combat);

        if (combat.Defeated)
        {
            fallen += delta;
            if (fallen > 1.4 && !reported)
            {
                reported = true;
                PlayerFell?.Invoke();
            }
        }
    }

    /// <summary>Gets the local player as the fight sees them.</summary>
    /// <returns>The fighter.</returns>
    /// <exception cref="InvalidOperationException">No level has been entered.</exception>
    public Fighter Local()
    {
        Player local = player ?? throw new InvalidOperationException("No level has been entered.");
        IPlayerCombat? combat = local.Combat;
        IMount? mount = local.Mounted ? local.Mount : null;

        // A mount is never inconspicuous.
        Stance stance = mount is not null ? (mount.Galloping ? Stance.Sprinting : Stance.Walking)
            : combat?.Crouching == true ? Stance.Crouching
            : combat?.Sprinting == true ? Stance.Sprinting
            : Math.Abs(local.Velocity.X) > 20 || combat?.Busy == true ? Stance.Walking
            : Stance.Still;
        return new Fighter
        {
            Id = Self,
            Position = local.Position,
            Velocity = local.Velocity,
            FacingRight = local.FacingRight,
            Mounted = local.Mounted,
            Seat = local.Seat,
            Galloping = mount?.Galloping == true,
            Stance = stance,
            Style = local.Style,
            Weapon = local.Weapon,
            Concealed = local.Concealed,
            Down = combat?.Defeated == true,
            Away = Away,
            Evading = combat?.Evading == true,
            Executing = local.Pose.Kind == PoseKind.Execute,
            Body = local.Body,
            Traits = Boons.Traits,
            Coating = Boons.Coating,
            Melee = Boons.Melee,
            Arrows = Boons.Arrows,
            Spells = Boons.Spells,
            Mastery = Boons.Mastery,
            TrampleDamage = mount?.Stats.TrampleDamage ?? 0,
            TrampleHit = mount?.Stats.TrampleHit ?? HitKind.Light,
        };
    }

    /// <summary>Carries out what a player at another machine did, while simulating.</summary>
    /// <param name="actor">The player as they are.</param>
    /// <param name="deed">What they did.</param>
    public void Perform(Fighter actor, Deed deed)
    {
        if (Mirrored || level is null || player is null)
        {
            return;
        }

        switch (deed.WhatCase)
        {
            case Deed.WhatOneofCase.Move when Enum.IsDefined((CombatEventKind)deed.Move.Kind) && Enum.IsDefined((HitKind)deed.Move.Hit):
                // Using an item is the player's own affair, and nothing is taken to be beyond what the game can do.
                if ((CombatEventKind)deed.Move.Kind != CombatEventKind.UseItem)
                {
                    Apply(
                        new CombatEvent((CombatEventKind)deed.Move.Kind, Sane(deed.Move.Damage, 1000), Sane(deed.Move.Reach, 1000), Sane(deed.Move.Angle, 360), Sane(deed.Move.Speed, 2000), (HitKind)deed.Move.Hit),
                        actor);
                }

                break;
            case Deed.WhatOneofCase.Flask:
                Flask(actor, Sane(deed.Flask, 1000));
                break;
            case Deed.WhatOneofCase.Snare:
                Snare(actor, Sane(deed.Snare, 10));
                break;
            case Deed.WhatOneofCase.Water:
                Water(actor);
                break;
            case Deed.WhatOneofCase.Trial:
                StartTrial(deed.Trial);
                break;
            case Deed.WhatOneofCase.Lever when level.Levers.ElementAtOrDefault(deed.Lever - 1) is Lever lever:
                Pull(lever);
                break;
            case Deed.WhatOneofCase.Push when level.Blocks.ElementAtOrDefault(deed.Push.Block) is Block block && Math.Abs(deed.Push.Direction) == 1:
                Shove(block, deed.Push.Direction, 1.0 / Engine.PhysicsTicksPerSecond);
                break;
            case Deed.WhatOneofCase.Vanish:
                Unseen(actor);
                break;
            case Deed.WhatOneofCase.Summon:
                Rise(actor.Position.X);
                break;
            case Deed.WhatOneofCase.Parried when level.Enemies.ElementAtOrDefault(deed.Parried)?.Brain is IEnemyBrain attacker:
                attacker.Stagger(1.4);
                break;
        }
    }

    /// <summary>Takes an enemy's attack that the simulating player says has landed on the local player.</summary>
    /// <param name="blow">The attack.</param>
    public void Suffer(Blow blow)
    {
        if (level is null || player?.Combat is null || Away || !Enum.IsDefined((HitKind)blow.Hit))
        {
            return;
        }

        Hurt(new Hit(Sane(blow.Damage, 1000), (HitKind)blow.Hit, float.IsFinite(blow.FromX) ? blow.FromX : player.Position.X), blow.Attacker);
    }

    /// <summary>Feels the weight of the local player's own blow, resolved elsewhere.</summary>
    /// <param name="feedback">How long to stop and how hard to shake.</param>
    public void Feel(Feedback feedback)
    {
        if (player is null)
        {
            return;
        }

        player.Combat?.Rouse(Math.Clamp(Sane(feedback.Resolve, 100), 0, 50));
        player.Stop(Math.Clamp(Sane(feedback.Stop, 1), 0, 0.2f));
        if (feedback.Shake > 0)
        {
            player.Shake(Math.Clamp(Sane(feedback.Shake, 8), 0, 8), 0.18);
        }
    }

    /// <summary>Gets the level as it stands, for those mirroring it.</summary>
    /// <returns>Its enemies, projectiles and characters.</returns>
    public WorldUpdate Capture()
    {
        WorldUpdate world = new();
        if (level is null)
        {
            return world;
        }

        List<Enemy> enemies = [.. level.Enemies];
        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i].Started)
            {
                world.Enemies.Add(enemies[i].Capture(i));
            }
        }

        world.Projectiles.AddRange(projectiles.Select(projectile => new ProjectileUpdate
        {
            Id = projectile.Id,
            Kind = (int)projectile.Kind,
            X = projectile.Position.X,
            Y = projectile.Position.Y,
            VelocityX = projectile.Velocity.X,
            VelocityY = projectile.Velocity.Y,
            Fall = projectile.Fall,
            Coating = (int)projectile.Coating,
        }));
        List<Npc> npcs = [.. level.Npcs];
        for (int i = 0; i < npcs.Count; i++)
        {
            world.Npcs.Add(npcs[i].Capture(i));
        }

        world.Drips.AddRange(level.Dripstones.Select((drip, i) => new DripUpdate { Index = i, State = (int)drip.State, Drop = drip.Drop }));
        world.Kegs.AddRange(level.Kegs.Select((keg, i) => new KegUpdate { Index = i, State = (int)keg.State, Remaining = (float)keg.Remaining }));
        world.Vents.AddRange(level.Vents.Select((vent, i) => new KegUpdate { Index = i, State = (int)vent.State, Remaining = (float)vent.Remaining }));
        world.Levers.AddRange(level.Levers.Select((lever, i) => new KegUpdate { Index = i, State = lever.Thrown ? 1 : 0 }));
        world.Plates.AddRange(level.Plates.Select((plate, i) => new KegUpdate { Index = i, State = plate.Pressed ? 1 : 0 }));
        world.Chimes.AddRange(level.Chimes.Select((chime, i) => new KegUpdate { Index = i, Remaining = (float)chime.Remaining }));
        world.Blocks.AddRange(level.Blocks.Select((block, i) => new BlockUpdate { Index = i, X = block.Position.X }));
        world.TrapClock = (float)trapClock;
        world.TrialTier = Trial.Tier;
        world.TrialWave = Trial.Wave;
        world.TrialWaves = Trial.Waves;
        world.TrialStage = (int)Trial.Stage;
        world.TrialSeconds = (float)Trial.Seconds;

        return world;
    }

    /// <summary>Shows the level as the simulating player reports it, while mirroring.</summary>
    /// <param name="world">The report.</param>
    public void Reflect(WorldUpdate world)
    {
        if (!Mirrored || level is null)
        {
            return;
        }

        List<Enemy> enemies = [.. level.Enemies];
        foreach (EnemyUpdate update in world.Enemies.Where(update => update.Index >= 0 && update.Index < enemies.Count))
        {
            enemies[update.Index].Reflect(update);
        }

        List<Npc> npcs = [.. level.Npcs];
        foreach (NpcUpdate update in world.Npcs.Where(update => update.Index >= 0 && update.Index < npcs.Count))
        {
            npcs[update.Index].Reflect(update);
        }

        List<Dripstone> drips = [.. level.Dripstones];
        foreach (DripUpdate update in world.Drips.Where(update => update.Index >= 0 && update.Index < drips.Count))
        {
            // Reports come at every third step.
            drips[update.Index].Reflect((DripState)update.State, update.Drop, 0.05);
        }

        List<Keg> kegs = [.. level.Kegs];
        foreach (KegUpdate update in world.Kegs.Where(update => update.Index >= 0 && update.Index < kegs.Count))
        {
            kegs[update.Index].Reflect((KegState)update.State, update.Remaining, 0.05);
        }

        List<GasVent> vents = [.. level.Vents];
        foreach (KegUpdate update in world.Vents.Where(update => update.Index >= 0 && update.Index < vents.Count))
        {
            vents[update.Index].Reflect((VentState)update.State, update.Remaining, 0.05);
        }

        ReflectWorks(world, level);
        if (float.IsFinite(world.TrapClock) && world.TrapClock >= 0)
        {
            trapClock = world.TrapClock;
        }

        if (Enum.IsDefined((TrialStage)world.TrialStage) && float.IsFinite(world.TrialSeconds))
        {
            Gauntlet?.Adopt(new TrialState(world.TrialTier, world.TrialWave, world.TrialWaves, (TrialStage)world.TrialStage, world.TrialSeconds));
        }

        HashSet<int> aloft = [];
        foreach (ProjectileUpdate update in world.Projectiles.Take(256))
        {
            if (!Enum.IsDefined((ProjectileKind)update.Kind) || !float.IsFinite(update.X + update.Y + update.VelocityX + update.VelocityY + update.Fall))
            {
                continue;
            }

            aloft.Add(update.Id);
            Vector2 at = new(update.X, update.Y);
            if (!reflected.TryGetValue(update.Id, out Projectile? projectile))
            {
                projectile = reflected[update.Id] = Make((ProjectileKind)update.Kind, at, Vector2.Zero, 0, 0);
            }

            projectile.Position = at;
            projectile.Velocity = new Vector2(update.VelocityX, update.VelocityY);
            projectile.Fall = update.Fall;
            projectile.Coating = Enum.IsDefined((Coating)update.Coating) ? (Coating)update.Coating : Coating.None;
        }

        foreach (int gone in reflected.Keys.Where(id => !aloft.Contains(id)).ToList())
        {
            reflected[gone].QueueFree();
            reflected.Remove(gone);
        }
    }

    private void ReflectWorks(WorldUpdate world, Level shown)
    {
        List<Lever> levers = [.. shown.Levers];
        foreach (KegUpdate update in world.Levers.Where(update => update.Index >= 0 && update.Index < levers.Count))
        {
            levers[update.Index].Set(update.State != 0);
        }

        List<PressurePlate> plates = [.. shown.Plates];
        foreach (KegUpdate update in world.Plates.Where(update => update.Index >= 0 && update.Index < plates.Count))
        {
            plates[update.Index].Set(update.State != 0);
        }

        List<Chime> chimes = [.. shown.Chimes];
        foreach (KegUpdate update in world.Chimes.Where(update => update.Index >= 0 && update.Index < chimes.Count))
        {
            chimes[update.Index].Reflect(update.Remaining, 0.05);
        }

        List<Block> blocks = [.. shown.Blocks];
        foreach (BlockUpdate update in world.Blocks.Where(update => update.Index >= 0 && update.Index < blocks.Count && float.IsFinite(update.X)))
        {
            blocks[update.Index].Slide(Mathf.Clamp(update.X, blocks[update.Index].Minimum, blocks[update.Index].Maximum));
        }
    }

    /// <summary>Gives the local player their share of an enemy that fell while another machine was simulating.</summary>
    /// <param name="index">Which enemy of the level.</param>
    public void Reward(int index)
    {
        if (level?.Enemies.ElementAtOrDefault(index) is Enemy enemy)
        {
            Stir(Self, killVigor);
            EnemyDefeated?.Invoke(enemy);
        }
    }

    /// <summary>Gets an enemy's place among the level's enemies, which is the same on every machine.</summary>
    /// <param name="enemy">The enemy.</param>
    /// <returns>Its index, or minus one.</returns>
    public int IndexOf(Enemy enemy) => level?.Enemies.ToList().IndexOf(enemy) ?? -1;

    /// <summary>Shows or sounds something the simulating player passed on.</summary>
    /// <param name="cue">What to show or sound.</param>
    public void Replay(Cue cue)
    {
        switch (cue.WhatCase)
        {
            case Cue.WhatOneofCase.Picture when Enum.IsDefined((EffectKind)cue.Picture.Kind) && float.IsFinite(cue.Picture.X + cue.Picture.Y):
                Add(new Effect
                {
                    Kind = (EffectKind)cue.Picture.Kind,
                    Position = new Vector2(cue.Picture.X, cue.Picture.Y),
                    Text = cue.Picture.Text.Length > 48 ? cue.Picture.Text[..48] : cue.Picture.Text,
                    Color = new Color(cue.Picture.Color),
                });
                break;
            case Cue.WhatOneofCase.Sound when Enum.IsDefined((Sound)cue.Sound):
                Sounds?.Play((Sound)cue.Sound);
                break;
            case Cue.WhatOneofCase.Shake:
                player?.Shake(Math.Clamp(Sane(cue.Shake, 8), 0, 8), 0.3);
                break;
        }
    }

    private float Sane(float value, float most) => float.IsFinite(value) ? Math.Clamp(value, -most, most) : 0;

    private void Ask(CombatEvent move)
    {
        if (move.Kind == CombatEventKind.UseItem)
        {
            ItemUsed?.Invoke();
            return;
        }

        // Smoke hides its thrower, which only this machine tracks.
        Cloak(move, Boons.Traits);

        Asked?.Invoke(new Deed
        {
            Move = new Move { Kind = (int)move.Kind, Damage = move.Damage, Reach = move.Reach, Angle = move.Angle, Speed = move.Speed, Hit = (int)move.Hit },
        });
    }

    private void Cloak(CombatEvent move, TraitSet traits)
    {
        if (move.Kind == CombatEventKind.Smoke)
        {
            smoke = traits.Has(Trait.SmokeMaster) ? 6 : 3;
        }
        else if (move.Kind == CombatEventKind.Knives)
        {
            smoke = Math.Max(smoke, knifeVeil);
        }
        else if (move.Kind == CombatEventKind.Dodge && traits.Has(Trait.Shadowstep))
        {
            smoke = Math.Max(smoke, shadowSeconds);
        }
    }

    private void Simulate(double delta)
    {
        List<Fighter> fighters = [Local(), .. Others];

        // The enemy being executed is held from the moment the move starts, so it cannot walk out of it.
        foreach (int gone in doomed.Keys.Where(id => !fighters.Any(fighter => fighter.Id == id && fighter.Executing)).ToList())
        {
            doomed.Remove(gone);
        }

        foreach (Fighter fighter in fighters.Where(fighter => fighter.Executing && !doomed.ContainsKey(fighter.Id)))
        {
            if (Executable(fighter) is Enemy target)
            {
                doomed[fighter.Id] = target;
            }
        }

        foreach (CombatEvent move in player!.TakeEvents())
        {
            Apply(move, fighters[0]);
        }

        Trample(fighters, delta);
        AdvanceDripstones(fighters, delta);
        AdvanceKegs(fighters, delta);
        Swell(fighters, delta);
        AdvanceWorks(fighters, delta);
        foreach (GasVent vent in level!.Vents)
        {
            vent.Advance(delta);
        }

        // Under a downpour nothing stays dry.
        if (Rainfall >= soaking)
        {
            foreach (Enemy enemy in Living)
            {
                enemy.Brain!.Soak();
            }
        }

        Referee(fighters, delta);
        Spring(fighters);
        AdvanceEnemies(fighters, delta);
        Gore(fighters);
        Scorch(fighters);
        Rain(delta);
        AdvanceProjectiles(fighters, delta);
    }

    // Those lying in wait come out together once anyone walks in to the middle of them.
    private void Spring(IReadOnlyList<Fighter> fighters)
    {
        foreach (Enemy lurker in level!.Enemies.Where(enemy => enemy is { Ambush: true, Sleeping: true, Started: true } && enemy.Brain!.Alive).ToList())
        {
            if (!lurker.Sleeping)
            {
                continue;
            }

            List<Enemy> band = [.. level.Enemies.Where(enemy => enemy is { Ambush: true, Sleeping: true } && Math.Abs(enemy.Position.X - lurker.Position.X) <= ambushSpread)];
            float middle = (band.Min(enemy => enemy.Position.X) + band.Max(enemy => enemy.Position.X)) / 2;
            if (fighters.FirstOrDefault(fighter => !fighter.Away && !fighter.Down && Math.Abs(fighter.Position.X - middle) <= ambushReach && Math.Abs(fighter.Position.Y - lurker.Position.Y) < 80) is not Fighter prey)
            {
                continue;
            }

            Noise(Sound.Roar);
            Jolt(2, 0.3);
            Tell(prey.Position + new Vector2(0, -52), "AMBUSH!", new Color(1, 0.45f, 0.3f));
            foreach (Enemy other in band)
            {
                other.Wake(prey.Position.X);
                howled.Add(other);
                Display(EffectKind.Poof, other.Position + new Vector2(0, -16), new Color(0.55f, 0.5f, 0.45f));
            }
        }
    }

    // Lets out each wave as it comes due, and sees when it has all fallen.
    private void Referee(IReadOnlyList<Fighter> fighters, double delta)
    {
        if (Gauntlet is null || !Gauntlet.State.Running)
        {
            return;
        }

        TrialState state = Gauntlet.State;
        bool cleared = !level!.Enemies.Any(enemy => enemy.Trial == state.Tier && enemy.Wave == state.Wave && (enemy.Sleeping || enemy.Brain!.Alive));
        if (!Gauntlet.Step(cleared, delta) || Gauntlet.State.Stage != TrialStage.Fighting)
        {
            return;
        }

        float toward = fighters.FirstOrDefault(fighter => !fighter.Down && !fighter.Away)?.Position.X ?? fighters[0].Position.X;
        foreach (Enemy enemy in level.Enemies.Where(enemy => enemy.Trial == state.Tier && enemy.Wave == Gauntlet.State.Wave).ToList())
        {
            enemy.Wake(toward);
            Display(EffectKind.Poof, enemy.Position + new Vector2(0, -18), new Color(0.86f, 0.74f, 0.52f));
            Display(EffectKind.Dust, enemy.Position);
        }

        Noise(Sound.Roar);
    }

    private void ClearAir()
    {
        foreach (Projectile projectile in projectiles.Concat(reflected.Values))
        {
            projectile.QueueFree();
        }

        projectiles.Clear();
        reflected.Clear();
        raining.Clear();
    }

    private async Task Load(ProjectileKind kind, IAsset<Texture2D>? asset)
    {
        if (asset is not null)
        {
            art[kind] = await asset.Load();
        }
    }

    /// <summary>Throws a flask of fire ahead of the player.</summary>
    /// <param name="damage">What it does where it bursts.</param>
    public void ThrowFlask(float damage)
    {
        if (player is null)
        {
            return;
        }

        if (Mirrored)
        {
            Asked?.Invoke(new Deed { Flask = damage });
            return;
        }

        Flask(Local(), damage);
    }

    /// <summary>Throws a snare from the player, which holds fast whatever it bursts over.</summary>
    /// <param name="seconds">For how long it holds.</param>
    public void ThrowSnare(float seconds)
    {
        if (player is null)
        {
            return;
        }

        if (Mirrored)
        {
            Asked?.Invoke(new Deed { Snare = seconds });
            return;
        }

        Snare(Local(), seconds);
    }

    /// <summary>Throws a flask of water from the player, which drenches whatever it bursts over.</summary>
    public void ThrowWater()
    {
        if (player is null)
        {
            return;
        }

        if (Mirrored)
        {
            Asked?.Invoke(new Deed { Water = true });
            return;
        }

        Water(Local());
    }

    /// <summary>Throws coins out from a spot, to be picked up.</summary>
    /// <param name="at">Where they burst from.</param>
    /// <param name="value">How many coins in all; several may share one picture.</param>
    public void Scatter(Vector2 at, int value)
    {
        int count = Math.Min(value, mostCoins);
        for (int i = 0; i < count; i++)
        {
            // A fixed spread, so that a heap always fans out evenly.
            Coin coin = new()
            {
                Texture = coinSheet,
                Hframes = 4,
                Phase = i,
                Position = at,
                Velocity = new Vector2(((i * 47) % 101) - 50, -150 - ((i * 31) % 90)),
                Value = (value / count) + (i < value % count ? 1 : 0),
            };
            AddChild(coin);
            coin.ResetPhysicsInterpolation();
            coins.Add(coin);
        }
    }

    /// <summary>Gets whether a boss waits here to be called up.</summary>
    public bool CanSummon => Waiting is not null;

    private Enemy? Waiting => level?.Enemies.FirstOrDefault(enemy => enemy.Kind == EnemyKind.SlimeQueen && enemy.Started && enemy.Sleeping && enemy.Brain!.Alive);

    /// <summary>Strikes the gong for a trial, or asks the simulating player to.</summary>
    /// <param name="tier">The trial.</param>
    public void StartTrial(int tier)
    {
        if (!CanTrial || level!.Waves(tier) <= 0)
        {
            return;
        }

        if (Mirrored)
        {
            Asked?.Invoke(new Deed { Trial = tier });
            return;
        }

        // The last trial's fallen are cleared away, and the pit is made ready.
        ClearAir();
        foreach (Enemy enemy in level.Enemies.Where(enemy => enemy.Trial > 0))
        {
            enemy.Revive(level);
        }

        foreach (Keg keg in level.Kegs)
        {
            keg.Restore();
        }

        Gauntlet!.Begin(tier, level.Waves(tier));
        Noise(Sound.Gong);
        Jolt(2, 0.4);
    }

    /// <summary>Calls up the boss that waits here, or asks the simulating player to.</summary>
    public void Summon()
    {
        if (player is null)
        {
            return;
        }

        if (Mirrored)
        {
            Asked?.Invoke(new Deed { Summon = true });
            return;
        }

        Rise(player.Position.X);
    }

    /// <summary>Makes every nearby hunter lose track of the player.</summary>
    public void Vanish()
    {
        if (player is null)
        {
            return;
        }

        if (Mirrored)
        {
            Asked?.Invoke(new Deed { Vanish = true });
            return;
        }

        Unseen(Local());
    }

    /// <summary>Floats a few words up from a spot.</summary>
    /// <param name="feet">Whose feet they rise from above.</param>
    /// <param name="text">The words.</param>
    /// <param name="color">Their color.</param>
    public void Announce(Vector2 feet, string text, Color color) => Say(feet, text, color);

    // Dust and thumps for leaving the ground, coming down and running flat out.
    private void Footwork(double delta)
    {
        bool down = player!.IsOnFloor();
        if (!down)
        {
            falling = Math.Max(falling, player.Velocity.Y);
        }

        if (down != grounded)
        {
            // Walking off a ledge is silent, and so is the settling of someone just put down.
            if (down ? falling > 200 : player.Velocity.Y < -100)
            {
                Show(EffectKind.Dust, player.Position);
                Sounds?.Play(down ? Sound.Land : Sound.Jump);
            }

            grounded = down;
            falling = 0;
        }

        stride = Math.Max(stride - delta, 0);
        if (down && stride <= 0 && Math.Abs(player.Velocity.X) > strideSpeed)
        {
            Show(EffectKind.Dust, player.Position + new Vector2(-8 * Math.Sign(player.Velocity.X), 0));
            stride = 0.18;
        }
    }

    // A dodge leaves fading copies of itself behind.
    private void Echo(double delta)
    {
        for (int i = echoes.Count - 1; i >= 0; i--)
        {
            (Sprite2D figure, double age) = echoes[i];
            age += delta;
            if (age >= echoSeconds)
            {
                figure.QueueFree();
                echoes.RemoveAt(i);
                continue;
            }

            figure.Modulate = new Color(0.55f, 0.8f, 1, 0.55f * (float)(1 - (age / echoSeconds)));
            echoes[i] = (figure, age);
        }

        echoWait = Math.Max(echoWait - delta, 0);
        if (player!.Pose.Kind == PoseKind.Dodge && echoWait <= 0)
        {
            Sprite2D figure = player.Silhouette();

            // Behind the player, who is drawn below the rest of the fight.
            figure.ZIndex = -2;
            figure.Modulate = new Color(0.55f, 0.8f, 1, 0.55f);
            AddChild(figure);
            figure.ResetPhysicsInterpolation();
            echoes.Add((figure, 0));
            echoWait = 0.07;
        }
    }

    private void Flask(Fighter actor, float damage)
    {
        float lift = actor.Mounted ? saddleHeight : 0;
        Launch(ProjectileKind.Flask, actor.Position + new Vector2(8 * Direction(actor), -32 - lift), new Vector2(220 * Direction(actor), -110), 600, damage, actor);
    }

    // What a snare does is carried as its damage: the seconds it holds.
    private void Snare(Fighter actor, float seconds)
    {
        float lift = actor.Mounted ? saddleHeight : 0;
        Launch(ProjectileKind.Snare, actor.Position + new Vector2(8 * Direction(actor), -32 - lift), new Vector2(220 * Direction(actor), -110), 600, seconds, actor);
    }

    private void Water(Fighter actor)
    {
        float lift = actor.Mounted ? saddleHeight : 0;
        Launch(ProjectileKind.Water, actor.Position + new Vector2(8 * Direction(actor), -32 - lift), new Vector2(220 * Direction(actor), -110), 600, 0, actor);
    }

    private void Unseen(Fighter actor)
    {
        Display(EffectKind.Smoke, actor.Position);
        Noise(Sound.Smoke);
        foreach (Enemy enemy in Living.Where(enemy => enemy.Position.DistanceTo(actor.Position) < 260))
        {
            enemy.Brain!.Forget();
        }
    }

    private float Direction(Fighter actor) => actor.FacingRight ? 1 : -1;

    // Resolve is gathered on the machine of whoever earned it. Nobody numbered 0 earns any.
    private void Stir(int owner, float amount)
    {
        if (amount <= 0 || owner <= 0)
        {
            return;
        }

        if (owner != Self)
        {
            Weighed?.Invoke(owner, new Feedback { Resolve = amount });
            return;
        }

        player?.Combat?.Rouse(amount);
    }

    // Picks this visit's champions, for a player seasoned enough to meet them. Whoever mirrors is told of theirs.
    private void Crown()
    {
        if (!uncrowned || level!.Enemies.Any(enemy => !enemy.Started))
        {
            return;
        }

        uncrowned = false;
        if (Mirrored || !Seasoned || !level.Hostile || Champions is null)
        {
            return;
        }

        // Nobody that hides, waits to be called or keeps hours: a champion is there to be met.
        List<Enemy> eligible = [.. level.Enemies.Where(enemy => enemy is { Sleeping: false, Trial: 0, Kind: not (EnemyKind.Dummy or EnemyKind.Mimic or EnemyKind.Drowned) } && enemy.Brain!.Stats.Boss == false)];
        foreach ((int index, Champion kind) in Champions.Choose(eligible.Count, Night >= 0.5f))
        {
            eligible[index].Brain!.Crown(kind);
            eligible[index].QueueRedraw();
        }
    }

    // Sends out one company in each chamber that has none out. Chambers already cleared on the trip being taken up are
    // emptied again as they come out.
    private void Unpack()
    {
        if (Mirrored || level!.Enemies.Any(enemy => !enemy.Started))
        {
            return;
        }

        foreach (IGrouping<int, Enemy> chamber in level.Enemies.Where(enemy => enemy.Chamber > 0).GroupBy(enemy => enemy.Chamber).Where(chamber => chamber.All(enemy => enemy.Sleeping)).ToList())
        {
            List<int> packs = [.. chamber.Select(enemy => enemy.Pack).Distinct().Order()];
            int pack = packs[Company(packs.Count)];
            foreach (Enemy enemy in chamber.Where(enemy => enemy.Pack == pack))
            {
                enemy.Emerge(level);
                if (chamber.Key <= settled)
                {
                    enemy.Fallen();
                }
            }
        }

        settled = 0;
    }

    // What the story says is to wake wakes, and hunts.
    private void Awaken()
    {
        if (Mirrored || Story is null)
        {
            return;
        }

        foreach (Enemy sleeper in level!.Enemies.Where(enemy => enemy.Awakens.Length > 0 && enemy.Sleeping && enemy.Started && Story.Holds(enemy.Conditions)).ToList())
        {
            sleeper.Wake(player!.Position.X);
        }
    }

    // A volatile champion swells where it fell, and then goes off.
    private void Swell(IReadOnlyList<Fighter> fighters, double delta)
    {
        for (int i = swelling.Count - 1; i >= 0; i--)
        {
            (double wait, Vector2 heart, float ward) = swelling[i];
            wait -= delta;
            if (wait > 0)
            {
                swelling[i] = (wait, heart, ward);
                continue;
            }

            swelling.RemoveAt(i);
            Detonate(fighters, heart, swellReach, swellOnFighters, swellOnEnemies, 0, ward);
        }
    }

    // Says so once as the meter fills.
    private void Herald(IPlayerCombat combat)
    {
        bool full = combat.Roused;
        if (full && !roused)
        {
            Say(player!.Position, $"{player.Style.ArtName.ToUpperInvariant()} READY", new Color(1, 0.82f, 0.32f));
            Sounds?.Play(Sound.Roused);
        }

        roused = full;
    }

    // The weight of a blow: an instant's stop, and for the heavier ones a jolt.
    private void Weigh(Fighter actor, float stop, float shake = 0)
    {
        if (actor.Id != Self)
        {
            Weighed?.Invoke(actor.Id, new Feedback { Stop = stop, Shake = shake });
            return;
        }

        player!.Stop(stop);
        if (shake > 0)
        {
            player.Shake(shake, 0.18);
        }
    }

    private void Apply(CombatEvent move, Fighter actor)
    {
        Vector2 feet = actor.Position;
        float direction = Direction(actor);

        // From the saddle everything starts higher.
        float lift = actor.Mounted ? saddleHeight : 0;
        switch (move.Kind)
        {
            case CombatEventKind.Strike:
                Strike(move with { Damage = move.Damage * actor.Melee }, actor);
                break;
            case CombatEventKind.Arrow:
                Noise(Sound.Bow);
                float angle = Mathf.DegToRad(move.Angle);
                Vector2 way = new(Mathf.Cos(angle) * direction, -Mathf.Sin(angle));

                // It leaves the bow as drawn, along the line the bow points.
                Vector2 bow = feet + actor.Seat + BowAim.Pivot(actor.FacingRight, actor.Mounted);
                Projectile shot = Launch(ProjectileKind.Arrow, bow + (way * BowAim.Reach), way * move.Speed, 230, move.Damage * actor.Arrows, actor);

                // Only a full draw leaves this fast.
                shot.Pierce = actor.Traits.Has(Trait.PiercingArrows) && move.Speed >= fullDrawSpeed ? 2 : 0;
                break;
            case CombatEventKind.Firebolt:
                Noise(Sound.Fire);
                // From the saddle it leaves the crystal, then comes down to where it can still strike someone on foot.
                Projectile bolt = Launch(ProjectileKind.Firebolt, feet + new Vector2(24 * direction, -30 - lift), new Vector2(move.Speed * direction, 0), 0, move.Damage * actor.Spells, actor);
                bolt.Settle = lift * 0.5f;
                break;
            case CombatEventKind.Stone:
                Noise(Sound.Swing);
                float lob = Mathf.DegToRad(move.Angle);
                Launch(ProjectileKind.Stone, feet + new Vector2(8 * direction, -30 - lift), new Vector2(Mathf.Cos(lob) * direction, -Mathf.Sin(lob)) * move.Speed, 600, 0, actor);
                break;
            case CombatEventKind.FrostNova:
                Display(EffectKind.Frost, feet + new Vector2(0, -24));
                Noise(Sound.Frost);
                if (Living.Any(enemy => Math.Abs(enemy.Position.X - feet.X) <= move.Reach && Math.Abs(enemy.Position.Y - feet.Y) <= 60))
                {
                    Stir(actor.Id, spellVigor);
                }

                foreach (Enemy enemy in Living.Where(enemy => Math.Abs(enemy.Position.X - feet.X) <= move.Reach && Math.Abs(enemy.Position.Y - feet.Y) <= 60).ToList())
                {
                    Wound(enemy, new Hit(move.Damage * actor.Spells, HitKind.Frost, feet.X), feet.X, actor.Mastery);
                }

                foreach (Urn urn in level!.Urns.Where(urn => Math.Abs(urn.Position.X - feet.X) <= move.Reach && Math.Abs(urn.Position.Y - feet.Y) <= 60).ToList())
                {
                    Smash(urn, actor.Id);
                }

                foreach (Projectile bomb in projectiles.Where(p => p.Kind == ProjectileKind.Bomb && Math.Abs(p.Position.X - feet.X) <= move.Reach && Math.Abs(p.Position.Y - feet.Y) <= 60).ToList())
                {
                    Douse(bomb);
                }

                // Frost puts out a fuse.
                foreach (Keg keg in level.Kegs.Where(keg => Math.Abs(keg.Position.X - feet.X) <= move.Reach && Math.Abs(keg.Position.Y - feet.Y) <= 60).ToList())
                {
                    if (keg.Snuff())
                    {
                        Tell(keg.Position + new Vector2(0, -20), "SNUFFED", new Color(0.7f, 0.9f, 1));
                    }
                }

                break;
            case CombatEventKind.Lightning:
                Enemy? struck = Ahead(actor, move.Reach, 100);
                Display(EffectKind.Lightning, struck?.Position ?? feet + new Vector2(110 * direction, 0));
                Noise(Sound.Lightning);
                Weigh(actor, 0, 2);
                if (struck is not null)
                {
                    bool wet = struck.Brain!.Wet;
                    Stir(actor.Id, spellVigor);
                    Wound(struck, new Hit(move.Damage * actor.Spells, HitKind.Lightning, feet.X), feet.X, actor.Mastery);
                    Enemy? leapt = actor.Traits.Has(Trait.ChainLightning) ? Leap(struck, move.Damage * actor.Spells * 0.5f, feet.X, actor.Mastery) : null;
                    if (wet)
                    {
                        Conduct(struck, leapt, move.Damage * actor.Spells * conducted, feet.X, actor.Mastery);
                    }
                }

                break;
            case CombatEventKind.Heal:
                Display(EffectKind.Heal, feet);
                Noise(Sound.Heal);
                break;
            case CombatEventKind.Volley:
                Noise(Sound.Bow);
                Volley(move with { Damage = move.Damage * actor.Arrows }, actor);
                break;
            case CombatEventKind.Smoke:
                if (actor.Id == Self)
                {
                    Cloak(move, actor.Traits);
                }

                Display(EffectKind.Smoke, feet);
                Noise(Sound.Smoke);
                foreach (Enemy enemy in Living.Where(enemy => enemy.Position.DistanceTo(feet) < 220))
                {
                    enemy.Brain!.Forget();
                }

                break;
            case CombatEventKind.Dodge:
                Noise(Sound.Dodge);
                Display(EffectKind.Dust, feet);
                if (actor.Traits.Has(Trait.Shadowstep))
                {
                    if (actor.Id == Self)
                    {
                        Cloak(move, actor.Traits);
                    }

                    Display(EffectKind.Smoke, feet);
                    foreach (Enemy enemy in Living.Where(enemy => enemy.Position.DistanceTo(feet) < 220))
                    {
                        enemy.Brain!.Forget();
                    }
                }

                break;
            case CombatEventKind.Execute:
                Execute(actor);
                break;
            case CombatEventKind.MountStrike:
                MountStrike(move, actor);
                break;
            case CombatEventKind.UseItem:
                ItemUsed?.Invoke();
                break;
            case CombatEventKind.Tempest:
                if (move.Hit == HitKind.Finisher)
                {
                    Tell(feet + new Vector2(0, -14), "TEMPEST!", new Color(1, 0.82f, 0.32f));
                    Noise(Sound.Unleash);
                }

                Display(EffectKind.Whirl, feet);
                Strike(move with { Damage = move.Damage * actor.Melee }, actor, true);
                break;
            case CombatEventKind.Starfall:
                Starfall(move, actor);
                break;
            case CombatEventKind.Hawkshot:
                Tell(feet + new Vector2(0, -14), "HAWK SHOT!", new Color(1, 0.82f, 0.32f));
                Noise(Sound.Unleash);
                Noise(Sound.Bow);
                Jolt(2, 0.2);
                Projectile great = Launch(ProjectileKind.GreatArrow, feet + new Vector2(16 * direction, -31), new Vector2(move.Speed * direction, 0), 0, move.Damage * actor.Arrows, actor);
                great.Pierce = int.MaxValue;
                break;
            case CombatEventKind.Knives:
                Knives(move, actor);
                break;
        }
    }

    // Burning stones come down one after another about the nearest enemy ahead, aslant from behind the caster.
    private void Starfall(CombatEvent move, Fighter actor)
    {
        float direction = Direction(actor);
        Enemy? target = Ahead(actor, 320, 100);
        Vector2 ground = target?.Position ?? actor.Position + new Vector2(move.Reach * direction, 0);
        Tell(actor.Position + new Vector2(0, -14), "STARFALL!", new Color(1, 0.82f, 0.32f));
        Noise(Sound.Unleash);
        Display(EffectKind.Target, ground);

        // Under a low roof they start lower, and so arrive sooner.
        float height = Math.Clamp(level!.Clearance(ground) - 12, 48, starHeight);
        float[] spread = [0, -34, 32, -58, 60, 16];
        float flight = height / 400;
        for (int i = 0; i < spread.Length; i++)
        {
            Vector2 from = ground + new Vector2(spread[i] - (starDrift * flight * 2 * direction), -height);
            raining.Add((0.1 + (i * 0.14), ProjectileKind.Meteor, from, new Vector2(starDrift * 2 * direction, 400), 0, move.Damage * actor.Spells, actor.Id, actor.Position.X, Coating.None, actor.Mastery, 0));
        }
    }

    // Knives go out in every direction above the ground, and whoever threw them slips from sight behind them.
    private void Knives(CombatEvent move, Fighter actor)
    {
        if (actor.Id == Self)
        {
            Cloak(move, actor.Traits);
        }

        Tell(actor.Position + new Vector2(0, -14), "KNIFE DANCE!", new Color(1, 0.82f, 0.32f));
        Noise(Sound.Unleash);
        Noise(Sound.Swing);
        Display(EffectKind.Smoke, actor.Position);
        foreach (float degrees in new float[] { 4, 14, 40, 70, 110, 140, 166, 176 })
        {
            Vector2 way = Vector2.FromAngle(-Mathf.DegToRad(degrees));
            Projectile knife = Launch(ProjectileKind.Knife, actor.Position + new Vector2(0, -28), way * move.Speed, knifeFall, move.Damage * actor.Melee, actor);
            knife.Coating = actor.Coating;
        }
    }

    // Water carries lightning on to everyone else who is wet and near.
    private void Conduct(Enemy from, Enemy? leapt, float damage, float ward, MasterySet mastery)
    {
        foreach (Enemy near in Living.Where(enemy => enemy != from && enemy != leapt && enemy.Brain!.Wet && enemy.Position.DistanceTo(from.Position) <= chainReach).ToList())
        {
            Display(EffectKind.Lightning, near.Position);
            Wound(near, new Hit(damage, HitKind.Lightning, from.Position.X), ward, mastery);
        }
    }

    // Lightning that chains goes on from whoever it struck to the nearest other.
    private Enemy? Leap(Enemy from, float damage, float ward, MasterySet mastery)
    {
        Enemy? next = Living.Where(enemy => enemy != from && enemy.Position.DistanceTo(from.Position) <= chainReach).MinBy(enemy => enemy.Position.DistanceTo(from.Position));
        if (next is not null)
        {
            Display(EffectKind.Lightning, next.Position);
            Wound(next, new Hit(damage, HitKind.Lightning, ward), ward, mastery);
        }

        return next;
    }

    private void MountStrike(CombatEvent move, Fighter actor)
    {
        Vector2 feet = actor.Position;
        Rect2 front = new Rect2(feet.X, feet.Y - 62, (move.Reach + 10) * Direction(actor), 64).Abs();
        List<Enemy> struck = [.. Living.Where(enemy => enemy.Body.Intersects(front))];
        Noise(Sound.HeavySwing);
        foreach (Enemy enemy in struck)
        {
            Wound(enemy, new Hit(move.Damage, move.Hit, feet.X, 18), feet.X, actor.Mastery);
        }

        Reach(front, actor);

        if (struck.Count > 0)
        {
            Noise(Sound.HeavyHit);
            Weigh(actor, 0.08f, 2);
        }

        MakeNoise(feet, 130);
    }

    // Anyone in the way of a galloping mount is ridden down, once per pass.
    private void Trample(IReadOnlyList<Fighter> fighters, double delta)
    {
        foreach ((Enemy Enemy, int Rider) pass in trampled.Keys.ToList())
        {
            trampled[pass] -= delta;
            if (trampled[pass] <= 0)
            {
                trampled.Remove(pass);
            }
        }

        foreach (Fighter rider in fighters.Where(rider => rider is { Mounted: true, Galloping: true, Away: false } && Math.Abs(rider.Velocity.X) >= gallopImpact))
        {
            Vector2 feet = rider.Position;
            float direction = Math.Sign(rider.Velocity.X);
            Rect2 path = new Rect2(feet.X - (10 * direction), feet.Y - 36, 46 * direction, 38).Abs();
            foreach (Urn urn in level!.Urns.Where(urn => urn.Body.Intersects(path)).ToList())
            {
                Smash(urn, rider.Id);
            }

            foreach (Keg keg in level.Kegs.Where(keg => keg.Body.Intersects(path)).ToList())
            {
                Kindle(keg, rider.Id, feet.X);
            }

            foreach (Enemy enemy in Living.Where(enemy => !trampled.ContainsKey((enemy, rider.Id)) && enemy.Body.Intersects(path)).ToList())
            {
                trampled[(enemy, rider.Id)] = 1;
                Tell(Over(enemy, 28), "TRAMPLED", new Color(1, 0.75f, 0.4f));
                Wound(enemy, new Hit(rider.TrampleDamage * (rider.Traits.Has(Trait.ThunderCharge) ? 1.5f : 1), rider.TrampleHit, feet.X, 22), feet.X, rider.Mastery);
                Noise(Sound.HeavyHit);
                Weigh(rider, 0, 2);
            }
        }
    }

    private void Strike(CombatEvent move, Fighter actor, bool around = false)
    {
        Vector2 feet = actor.Position;
        float direction = Direction(actor);
        float top = actor.Mounted ? 66 : 50;
        Rect2 swing = new Rect2(feet.X - (6 * direction), feet.Y - top, (move.Reach + 6) * direction, top + 2).Abs();
        if (around || (move.Hit == HitKind.Finisher && actor.Traits.Has(Trait.Whirlwind)))
        {
            swing = swing.Merge(new Rect2(feet.X - (move.Reach * direction), feet.Y - top, move.Reach * direction, top + 2).Abs());
        }

        bool landed = false;
        bool heavy = move.Hit is HitKind.Heavy or HitKind.Finisher;
        Noise(heavy ? Sound.HeavySwing : Sound.Swing);

        // A warrior's blow carries the weight of a gallop, and a spear couched like a lance carries most.
        bool charging = actor.Mounted && actor.Style == PlayStyle.Warrior && Math.Abs(actor.Velocity.X) >= gallopImpact;
        bool lance = charging && actor.Weapon is Weapon.Spear or Weapon.Halberd;
        foreach (Enemy enemy in Living.Where(enemy => enemy.Body.Intersects(swing)).ToList())
        {
            float damage = move.Damage;
            IEnemyBrain brain = enemy.Brain!;
            bool behind = Behind(actor, enemy);
            if (actor.Style == PlayStyle.Rogue && brain.Unaware)
            {
                damage *= actor.Traits.Has(Trait.Ambusher) ? 6 : 4;
                Tell(Over(enemy, 14), "SNEAK ATTACK!", new Color(1, 0.45f, 0.45f));
            }
            else if (actor.Style == PlayStyle.Rogue && behind)
            {
                damage *= actor.Traits.Has(Trait.Cutthroat) ? 2.5f : 1.5f;
                Tell(Over(enemy, 14), "BACKSTAB", new Color(1, 0.7f, 0.5f));
            }
            else if (brain.Helpless)
            {
                damage *= 1.5f;
            }

            HitKind kind = move.Hit;
            if (charging)
            {
                damage *= (lance ? 2.2f : 1.6f) * (actor.Traits.Has(Trait.ThunderCharge) ? 1.5f : 1);
                kind = lance ? HitKind.Heavy : kind;
                Tell(Over(enemy, 14), lance ? "LANCE!" : "CHARGE!", new Color(1, 0.8f, 0.3f));
            }

            float knockback = kind switch { HitKind.Heavy => 22, HitKind.Finisher => 14, _ => 5 };
            Wound(enemy, new Hit(damage, kind, feet.X, knockback, Coating: actor.Coating), feet.X, actor.Mastery);
            heavy |= kind == HitKind.Heavy;
            landed = true;
        }

        if (landed)
        {
            Noise(heavy ? Sound.HeavyHit : Sound.Hit);
            Weigh(actor, heavy ? 0.09f : 0.05f, heavy ? 2 : 0);
            if (!around)
            {
                Stir(actor.Id, heavy ? heavyVigor : swingVigor);
            }
        }

        Reach(swing, actor);

        // A blade also knocks arrows, bolts of light and web out of the air.
        foreach (Projectile arrow in projectiles.Where(p => p.Kind is ProjectileKind.EnemyArrow or ProjectileKind.Mote or ProjectileKind.Web or ProjectileKind.Glob or ProjectileKind.Snowball or ProjectileKind.Cinder && swing.HasPoint(p.Position)).ToList())
        {
            Display(EffectKind.Spark, arrow.Position);
            Noise(Sound.Block);
            Remove(arrow);
        }

        foreach (Projectile seed in projectiles.Where(p => p.Kind == ProjectileKind.Seed && swing.Grow(4).HasPoint(p.Position)).ToList())
        {
            Return(seed, actor);
        }

        // A bomb is sent flying back the way the blade is swung, even one lying at the feet.
        Rect2 low = new(swing.Position, swing.Size + new Vector2(0, 8));
        foreach (Projectile bomb in projectiles.Where(p => p.Kind == ProjectileKind.Bomb && low.Grow(4).HasPoint(p.Position)).ToList())
        {
            Bat(bomb, actor);
        }

        // Fighting is loud, though a knife much less so.
        if (landed || actor.Style == PlayStyle.Warrior)
        {
            MakeNoise(feet, actor.Style == PlayStyle.Rogue ? 45 : 130);
        }
    }

    private void Wound(Enemy enemy, Hit hit, float from, MasterySet mastery = default)
    {
        // Judged by where the player stands, so that nothing sent from safety counts.
        if (enemy.Warded(from))
        {
            Tell(Over(enemy), "WARDED", new Color(0.45f, 0.95f, 0.82f));
            return;
        }

        // A briar is dry wood and sap: fire takes to it.
        if (enemy.Kind == EnemyKind.Briar && hit.Kind is HitKind.Fire or HitKind.Burn)
        {
            hit = hit with { Damage = hit.Damage * 2 };
            if (hit.Kind == HitKind.Fire)
            {
                Tell(Over(enemy, 14), "SCORCHED", new Color(1, 0.65f, 0.25f));
            }
        }

        // What is well known is hurt more by whoever knows it.
        hit = enemy.Brain!.Meet(hit with { Damage = hit.Damage * mastery.Share(enemy.Kind) });

        // Turned away altogether, it is not even a blow to count.
        bool nothing = hit.Glanced && hit.Damage <= 0;
        if (nothing)
        {
            // Flames that find an ember already burning tick away unremarked.
            if (hit.Kind != HitKind.Burn)
            {
                Tell(Over(enemy, 14), "NO EFFECT", new Color(1, 0.65f, 0.25f));
            }
        }
        else if (hit.Glanced)
        {
            Tell(Over(enemy, 14), "TINK", new Color(0.75f, 0.8f, 0.9f));
            Noise(Sound.Block);
        }

        bool upright = !enemy.Brain.Helpless;
        bool hidden = enemy.Brain.Disguised;
        bool bare = enemy.Brain.Bared;
        bool died = enemy.Take(hit);
        if (hidden && !enemy.Brain.Disguised)
        {
            Unmask(enemy);
        }

        if (!died && upright && enemy.Kind == EnemyKind.Shieldbearer && enemy.Brain.State == EnemyState.Staggered)
        {
            Tell(Over(enemy, 14), "GUARD BROKEN", new Color(1, 0.8f, 0.3f));
        }

        if (!died && upright && enemy.Kind == EnemyKind.Shellback && enemy.Brain.State == EnemyState.Staggered)
        {
            Tell(Over(enemy, 14), "FLIPPED", new Color(1, 0.8f, 0.3f));
            Display(EffectKind.Dust, enemy.Position);
        }

        // Flames only tick away: no blow landed.
        bool burn = hit.Kind == HitKind.Burn;
        if (!burn)
        {
            Display(EffectKind.Spark, enemy.Position + new Vector2(0, -28));
        }

        string amount = Mathf.RoundToInt(hit.Damage).ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (!nothing)
        {
            Tell(Over(enemy), amount, died ? new Color(1, 0.8f, 0.3f) : burn ? new Color(1, 0.6f, 0.25f) : Colors.White);
        }

        if (hit.Reaction == Reaction.Conduct)
        {
            Tell(Over(enemy, 14), "CONDUCTED", new Color(0.7f, 0.85f, 1));
        }
        else if (hit.Reaction == Reaction.Steam)
        {
            Tell(Over(enemy, 14), "STEAM", new Color(0.9f, 0.92f, 0.95f));
            Display(EffectKind.Poof, enemy.Position + new Vector2(0, -20), new Color(0.88f, 0.9f, 0.92f));
        }

        if (hit.Reaction == Reaction.Shatter)
        {
            Shatter(enemy, from);
        }
        else if (hit.Reaction == Reaction.Thaw)
        {
            Tell(Over(enemy, 14), "THAWED", new Color(0.85f, 0.92f, 1));
            Display(EffectKind.Poof, enemy.Position + new Vector2(0, -20), new Color(0.88f, 0.92f, 0.96f));
        }

        if (!died)
        {
            Afflict(enemy, hit, from);
            if (!bare && enemy.Brain.Bared)
            {
                bool slag = enemy.Kind == EnemyKind.Colossus;
                Tell(Over(enemy, 14), slag ? "CRUST COOLS" : "ICE MELTS", slag ? new Color(0.65f, 0.85f, 1) : new Color(1, 0.65f, 0.25f));
                Display(EffectKind.Shards, enemy.Position + new Vector2(0, -34), slag ? new Color(0.3f, 0.2f, 0.2f) : new Color(0.65f, 0.86f, 1));
            }
        }
        else
        {
            Color scraps = enemy.Kind switch
            {
                EnemyKind.Skeleton or EnemyKind.Shieldbearer => new Color(0.92f, 0.89f, 0.78f),
                EnemyKind.Bat => new Color(0.55f, 0.35f, 0.65f),
                EnemyKind.BarrowKing => new Color(0.95f, 0.75f, 0.3f),
                EnemyKind.Slime => new Color(0.44f, 0.82f, 0.35f),
                EnemyKind.Briar => new Color(0.75f, 0.25f, 0.42f),
                EnemyKind.Shellback => new Color(0.66f, 0.3f, 0.14f),
                EnemyKind.Mimic => new Color(0.62f, 0.38f, 0.14f),
                EnemyKind.Wisp => new Color(0.38f, 0.9f, 0.88f),
                EnemyKind.Spider => new Color(0.5f, 0.38f, 0.62f),
                EnemyKind.SlimeQueen => new Color(0.31f, 0.82f, 0.66f),
                EnemyKind.Golem => new Color(0.58f, 0.57f, 0.6f),
                EnemyKind.EmberSlime => new Color(0.96f, 0.5f, 0.16f),
                EnemyKind.FrostWolf or EnemyKind.Imp => new Color(0.9f, 0.95f, 1),
                EnemyKind.Troll => new Color(0.55f, 0.82f, 0.95f),
                EnemyKind.Toad => new Color(0.5f, 0.64f, 0.22f),
                EnemyKind.Drowned => new Color(0.55f, 0.7f, 0.56f),
                EnemyKind.Gulper => new Color(0.46f, 0.5f, 0.26f),
                EnemyKind.Sapper => new Color(0.45f, 0.66f, 0.3f),
                EnemyKind.Warden => new Color(0.86f, 0.66f, 0.24f),
                EnemyKind.CinderHound or EnemyKind.PyreImp => new Color(1, 0.52f, 0.14f),
                EnemyKind.Colossus => new Color(0.5f, 0.2f, 0.14f),
                _ => new Color(0.55f, 0.36f, 0.25f),
            };
            Display(EffectKind.Poof, enemy.Position + new Vector2(0, -20), scraps);
            Noise(Sound.EnemyDeath);
            if (enemy.Brain.Stats.Boss)
            {
                Fell(enemy);
            }

            if (enemy.Brain.Champion == Champion.Volatile)
            {
                Vector2 heart = enemy.Position + new Vector2(0, -20);
                swelling.Add((swellFor, heart, from));
                Tell(Over(enemy, 28), "IT SWELLS!", enemy.Livery);
                Display(EffectKind.Swell, heart);
            }

            // Everyone in the level has a share in it.
            Stir(Self, killVigor);
            EnemyDefeated?.Invoke(enemy);
        }
    }

    // What a blow leaves behind. Fire that has just melted ice finds nothing dry enough to light.
    private void Afflict(Enemy enemy, Hit hit, float from)
    {
        if (hit.Reaction != Reaction.Thaw && (hit.Kind == HitKind.Fire || hit.Coating == Coating.Cinder))
        {
            enemy.Brain!.Ignite(from);
        }
        else if (hit.Coating == Coating.Rime && enemy.Brain!.Chill())
        {
            Tell(Over(enemy, 14), "FROZEN", new Color(0.7f, 0.9f, 1));
            Noise(Sound.Frost);
        }
    }

    // Ice broken by a heavy blow flies into whoever stands near.
    private void Shatter(Enemy broken, float from)
    {
        Tell(Over(broken, 14), "SHATTER!", new Color(0.7f, 0.9f, 1));
        Display(EffectKind.Shards, broken.Position + new Vector2(0, -24), new Color(0.55f, 0.8f, 0.95f));
        Noise(Sound.Frost);
        foreach (Enemy near in Living.Where(enemy => enemy != broken && enemy.Position.DistanceTo(broken.Position) <= splinterReach).ToList())
        {
            Wound(near, new Hit(splinterDamage, HitKind.Light, broken.Position.X), from);
        }
    }

    private void Unmask(Enemy enemy)
    {
        bool drowned = enemy.Kind == EnemyKind.Drowned;
        Tell(Over(enemy, 14), drowned ? "IT RISES!" : "MIMIC!", drowned ? new Color(0.7f, 0.9f, 0.7f) : new Color(1, 0.8f, 0.3f));
        Noise(drowned ? Sound.Squelch : Sound.Chest);
        Display(drowned ? EffectKind.Poof : EffectKind.Dust, enemy.Position, drowned ? new Color(0.22f, 0.32f, 0.24f) : null);
    }

    // What walks by night comes out as it falls and is gone with the day, though the fallen lie where they fell.
    private void Haunt()
    {
        bool dark = Night >= 0.5f;
        foreach (Enemy enemy in level!.Enemies.Where(enemy => enemy.Nocturnal && enemy.Started && enemy.Sleeping == dark && enemy.Brain!.Alive).ToList())
        {
            if (dark)
            {
                enemy.Emerge(level);
            }
            else
            {
                enemy.Vanish();
            }

            Display(EffectKind.Poof, enemy.Position + new Vector2(0, -18), new Color(0.38f, 0.9f, 0.88f));
        }
    }

    // A boss goes with more of a show than the rest.
    private void Fell(Enemy boss)
    {
        Noise(Sound.Victory);
        Jolt(5, 0.8);
        Display(EffectKind.Flash, boss.Position);
        foreach (Vector2 offset in new[] { new Vector2(-22, -48), new Vector2(18, -34), new Vector2(0, -60) })
        {
            Display(EffectKind.Poof, boss.Position + offset, new Color(0.4f, 0.9f, 0.8f));
        }
    }

    private void Execute(Fighter actor)
    {
        Enemy? target = doomed.TryGetValue(actor.Id, out Enemy? held) && held.Brain!.Alive ? held : Executable(actor);
        if (target is null)
        {
            return;
        }

        bool assassin = actor.Traits.Has(Trait.Assassin);
        float damage = target.Kind switch
        {
            // A champion takes more than one thrust, as the great do.
            _ when target.Brain!.Champion != Champion.None => assassin ? target.Brain.Health : target.Brain.Stats.Health * 0.6f,
            EnemyKind.Brute or EnemyKind.Golem => assassin ? target.Brain!.Health : target.Brain!.Stats.Health * 0.6f,
            EnemyKind.BarrowKing or EnemyKind.SlimeQueen or EnemyKind.Troll or EnemyKind.Gulper or EnemyKind.Warden or EnemyKind.Colossus => target.Brain!.Stats.Health * (assassin ? 0.3f : 0.2f),
            _ => target.Brain!.Health,
        };
        Display(EffectKind.Flash, target.Position);
        Tell(Over(target, 14), "EXECUTED", new Color(1, 0.3f, 0.3f));
        Wound(target, new Hit(damage, HitKind.Execution, actor.Position.X), actor.Position.X);
        Stir(actor.Id, executionVigor);
        Noise(Sound.HeavyHit);
        Weigh(actor, 0.12f, 3);
        doomed.Remove(actor.Id);
    }

    private Enemy? Executable(Fighter actor)
        => actor.Mounted ? null : Living
            .Where(enemy => enemy.Kind != EnemyKind.Dummy)
            .Where(enemy => Math.Abs(enemy.Position.X - actor.Position.X) <= 42 && Math.Abs(enemy.Position.Y - actor.Position.Y) <= 24)
            .Where(enemy => (enemy.Position.X >= actor.Position.X) == actor.FacingRight)
            .Where(enemy => Open(actor, enemy))
            .MinBy(enemy => Math.Abs(enemy.Position.X - actor.Position.X));

    // Reeling or frozen, or not yet aware and either approached from behind or from concealment.
    // A prompt to execute a disguised one would give it away.
    private bool Open(Fighter actor, Enemy enemy) => enemy.Brain!.Helpless || (enemy.Brain.Unaware && !enemy.Brain.Disguised && (Behind(actor, enemy) || actor.Concealed));

    private bool Behind(Fighter actor, Enemy enemy) => enemy.Brain!.FacingRight == actor.Position.X < enemy.Position.X;

    private void MarkExecution(Fighter local, IPlayerCombat combat)
    {
        // A dagger still on its way out does not hide the chance it is being taken out for.
        Enemy? open = local.Style == PlayStyle.Rogue && (!combat.Busy || combat.Switching) ? Executable(local) : null;
        player!.CanExecute = open is not null;
        foreach (Enemy enemy in Foes)
        {
            bool marked = enemy == open;
            if (enemy.Marked != marked)
            {
                enemy.Marked = marked;
                enemy.QueueRedraw();
            }
        }
    }

    private Enemy? Ahead(Fighter actor, float reach, float height)
        => Living
            .Where(enemy => (enemy.Position.X - actor.Position.X) * Direction(actor) is float distance && distance >= -8 && distance <= reach)
            .Where(enemy => Math.Abs(enemy.Position.Y - actor.Position.Y) <= height)
            .MinBy(enemy => Math.Abs(enemy.Position.X - actor.Position.X));

    private void Volley(CombatEvent move, Fighter actor)
    {
        Enemy? target = Ahead(actor, 400, 130);
        Vector2 ground = target?.Position ?? actor.Position + new Vector2(move.Reach * Direction(actor), 0);
        Display(EffectKind.Target, ground);
        int arrows = actor.Traits.Has(Trait.ArrowStorm) ? 22 : 14;
        for (int i = 0; i < arrows; i++)
        {
            // A fixed scatter, so that a volley covers its ground evenly.
            float x = ((i * 37) % 121) - 60;
            raining.Add((0.45 + (i * 0.06), ProjectileKind.Arrow, ground + new Vector2(x - (24 * Direction(actor)), -230 - ((i * 11) % 30)), new Vector2(52 * Direction(actor), 480), 300, move.Damage, actor.Id, actor.Position.X, actor.Coating, actor.Mastery, rainVigor));
        }
    }

    private void Rain(double delta)
    {
        for (int i = raining.Count - 1; i >= 0; i--)
        {
            (double Wait, ProjectileKind Kind, Vector2 From, Vector2 Velocity, float Fall, float Damage, int Owner, float Ward, Coating Coating, MasterySet Mastery, float Vigor) due = raining[i];
            due.Wait -= delta;
            if (due.Wait > 0)
            {
                raining[i] = due;
                continue;
            }

            raining.RemoveAt(i);
            Projectile fallen = Launch(due.Kind, due.From, due.Velocity, due.Fall, due.Damage, due.Owner, due.Ward);
            fallen.Coating = due.Coating;
            fallen.Mastery = due.Mastery;
            fallen.Vigor = due.Vigor;
        }
    }

    private Projectile Launch(ProjectileKind kind, Vector2 from, Vector2 velocity, float fall, float damage, Fighter actor)
    {
        Projectile projectile = Launch(kind, from, velocity, fall, damage, actor.Id, actor.Position.X);
        projectile.Traits = actor.Traits;
        projectile.Mastery = actor.Mastery;

        // Oil is for edges and arrowheads: what else is thrown or cast carries none.
        projectile.Coating = kind is ProjectileKind.Arrow or ProjectileKind.GreatArrow ? actor.Coating : Coating.None;
        projectile.Vigor = kind is ProjectileKind.Arrow or ProjectileKind.Firebolt ? shotVigor : 0;
        return projectile;
    }

    private Projectile Launch(ProjectileKind kind, Vector2 from, Vector2 velocity, float fall, float damage, int owner = 0, float ward = 0)
    {
        Projectile projectile = Make(kind, from, velocity, fall, damage);
        projectile.Id = ++launched;
        projectile.Shooter = owner;
        projectile.Ward = ward;
        projectile.Origin = from;
        projectiles.Add(projectile);
        return projectile;
    }

    private Projectile Make(ProjectileKind kind, Vector2 from, Vector2 velocity, float fall, float damage)
    {
        Projectile projectile = new() { Kind = kind, Position = from, Velocity = velocity, Fall = fall, Damage = damage };
        // A flask is drawn as the stone, larger in hue of clay and flame, or of water.
        ProjectileKind look = kind is ProjectileKind.Flask or ProjectileKind.Water ? ProjectileKind.Stone : kind;
        if (kind is ProjectileKind.Arrow or ProjectileKind.EnemyArrow)
        {
            projectile.Shaft = Shaft(look);
        }
        else if (kind is not (ProjectileKind.GreatArrow or ProjectileKind.Meteor or ProjectileKind.Knife or ProjectileKind.Shockwave or ProjectileKind.Quake or ProjectileKind.Seed or ProjectileKind.ReturnedSeed or ProjectileKind.Mote or ProjectileKind.Web or ProjectileKind.Snare or ProjectileKind.Glob or ProjectileKind.Snowball or ProjectileKind.Rime or ProjectileKind.Wash or ProjectileKind.Bomb or ProjectileKind.Cinder or ProjectileKind.Magma))
        {
            projectile.AddChild(new Sprite2D { Texture = art.GetValueOrDefault(look), Hframes = kind == ProjectileKind.Firebolt ? 4 : 1, Modulate = kind switch { ProjectileKind.Flask => new Color(2, 0.9f, 0.4f), ProjectileKind.Water => new Color(0.7f, 1.4f, 2.4f), _ => Colors.White } });
        }

        if (kind is ProjectileKind.Mote or ProjectileKind.Firebolt or ProjectileKind.Shockwave or ProjectileKind.Glob or ProjectileKind.Meteor or ProjectileKind.Cinder or ProjectileKind.Magma)
        {
            Glow light = new() { Name = "Glow", Radius = 30, Cold = kind is not (ProjectileKind.Firebolt or ProjectileKind.Meteor or ProjectileKind.Cinder or ProjectileKind.Magma) };
            projectile.AddChild(light);
        }

        AddChild(projectile);
        projectile.GetNodeOrNull<Glow>("Glow")?.Shine(Night);
        projectile.ResetPhysicsInterpolation();
        return projectile;
    }

    // Read once for each kind, since reading a texture back can stall the frame.
    private Image? Shaft(ProjectileKind kind)
    {
        if (!shafts.TryGetValue(kind, out Image? shaft) && art.GetValueOrDefault(kind)?.GetImage() is Image read)
        {
            shaft = shafts[kind] = read;
        }

        return shaft;
    }

    private void AdvanceProjectiles(IReadOnlyList<Fighter> fighters, double delta)
    {
        foreach (Projectile projectile in projectiles.ToList())
        {
            Vector2 before = projectile.Position;
            projectile.Fly(delta);
            if (projectile.Kind == ProjectileKind.Bomb)
            {
                Tick(projectile, before, fighters);
                continue;
            }

            // Fast shots are tested along their path, so that they cannot pass through anyone between steps.
            for (int i = 1; i <= 3; i++)
            {
                if (Land(projectile, before.Lerp(projectile.Position, i / 3f), fighters))
                {
                    break;
                }
            }

            if (projectiles.Contains(projectile) && projectile.Spent)
            {
                Remove(projectile);
            }
        }
    }

    // A bomb comes to rest where it lands and goes off when its fuse is out; one batted back goes off against whoever it meets.
    private void Tick(Projectile bomb, Vector2 before, IReadOnlyList<Fighter> fighters)
    {
        bool met = bomb.Shooter != 0 && Living.Any(enemy => enemy.Body.HasPoint(bomb.Position));
        if (met || bomb.Age >= bombFuse)
        {
            Remove(bomb);
            Detonate(fighters, bomb.Position, bombReach, bomb.Damage, bombOnEnemies, bomb.Shooter, bomb.Shooter == 0 ? bomb.Position.X : bomb.Ward);
            return;
        }

        if (bomb.Position.Y > level!.KillHeight)
        {
            Remove(bomb);
            return;
        }

        if (bomb.Fall > 0 && level.Solid(bomb.Position + new Vector2(0, 3)))
        {
            // Off a wall it drops straight down; on a floor it stays.
            bool wall = level.Solid(new Vector2(bomb.Position.X, before.Y + 3)) && !level.Solid(before + new Vector2(0, 3));
            bomb.Position = before;
            bomb.Velocity = wall ? new Vector2(0, bomb.Velocity.Y) : Vector2.Zero;
            bomb.Fall = wall ? bomb.Fall : 0;
        }
    }

    private void Bat(Projectile bomb, Fighter actor)
    {
        bomb.Velocity = new Vector2(Direction(actor) * 190, -170);
        bomb.Fall = 600;
        bomb.Shooter = actor.Id;
        bomb.Ward = actor.Position.X;
        bomb.Traits = actor.Traits;
        bomb.Mastery = actor.Mastery;
        bomb.Age = Math.Min(bomb.Age, bombFuse - 0.9);
        bomb.Position += new Vector2(0, -6);
        Display(EffectKind.Spark, bomb.Position);
        Tell(bomb.Position + new Vector2(0, -14), "BATTED BACK", new Color(1, 0.9f, 0.45f));
        Noise(Sound.Parry);
    }

    private bool Land(Projectile projectile, Vector2 point, IReadOnlyList<Fighter> fighters)
    {
        if (projectile.Kind is ProjectileKind.Shockwave or ProjectileKind.Quake or ProjectileKind.Rime or ProjectileKind.Wash or ProjectileKind.Magma)
        {
            return Sweep(projectile, point, fighters);
        }

        if (projectile.Kind is ProjectileKind.EnemyArrow or ProjectileKind.Seed or ProjectileKind.Mote or ProjectileKind.Web or ProjectileKind.Glob or ProjectileKind.Snowball or ProjectileKind.Cinder)
        {
            // A stray arrow of an enemy's catches a fuse as well as anyone's.
            if (projectile.Kind == ProjectileKind.EnemyArrow && level!.Kegs.FirstOrDefault(keg => keg.State == KegState.Standing && keg.Body.HasPoint(point)) is Keg mark)
            {
                Kindle(mark, 0, point.X);
                Impact(projectile, point, null, fighters);
                return true;
            }

            if (fighters.FirstOrDefault(fighter => !fighter.Evading && !fighter.Away && fighter.Body.HasPoint(point)) is Fighter hit)
            {
                Remove(projectile);
                HitKind blow = projectile.Kind switch
                {
                    ProjectileKind.Web => HitKind.Web,
                    ProjectileKind.Glob => HitKind.Venom,
                    ProjectileKind.Snowball => HitKind.Snow,
                    ProjectileKind.Cinder => HitKind.Fire,
                    _ => HitKind.Arrow,
                };
                Harm(hit, new Hit(projectile.Damage, blow, point.X - Math.Sign(projectile.Velocity.X)), null);
                return true;
            }
        }
        else
        {
            Enemy? target = Living.FirstOrDefault(enemy => enemy.Body.HasPoint(point) && !projectile.Passed.Contains(enemy));
            if (target is not null && projectile.Pierce > 0)
            {
                projectile.Pierce--;
                projectile.Passed.Add(target);
                Pierce(projectile, point, target, fighters.FirstOrDefault(fighter => fighter.Id == projectile.Shooter)?.Position.X ?? projectile.Ward);
            }
            else if (target is not null)
            {
                Impact(projectile, point, target, fighters);
                return true;
            }

            // The great arrow goes through whatever else it meets and flies on, stopping only at stone.
            if (projectile.Kind == ProjectileKind.GreatArrow)
            {
                Reach(new Rect2(point - new Vector2(10, 6), new Vector2(20, 12)), fighters.FirstOrDefault(fighter => fighter.Id == projectile.Shooter) ?? Local());
                if (level!.Solid(point) || point.Y > level.KillHeight)
                {
                    Impact(projectile, point, null, fighters);
                    return true;
                }

                return false;
            }

            // Whatever carries flame sets off the gas it passes through, and flies on.
            if (projectile.Kind is ProjectileKind.Firebolt or ProjectileKind.Meteor || projectile.Kind == ProjectileKind.Flask || projectile.Coating == Coating.Cinder)
            {
                foreach (GasVent vent in level!.Vents.Where(vent => vent.Cloud.HasPoint(point)).ToList())
                {
                    Flare(vent, projectile.Shooter, fighters.FirstOrDefault(fighter => fighter.Id == projectile.Shooter)?.Position.X ?? projectile.Ward);
                }
            }

            if (level!.Urns.FirstOrDefault(urn => urn.Whole && urn.Mark.HasPoint(point)) is Urn pot)
            {
                Smash(pot, projectile.Shooter);
                Impact(projectile, point, null, fighters);
                return true;
            }

            // Water only wets a keg, which its bursting sees to.
            if (projectile.Kind != ProjectileKind.Water && level.Kegs.FirstOrDefault(keg => keg.State != KegState.Gone && keg.Mark.HasPoint(point)) is Keg powder && (powder.State == KegState.Standing || projectile.Kind is ProjectileKind.Firebolt or ProjectileKind.Flask))
            {
                float from = fighters.FirstOrDefault(fighter => fighter.Id == projectile.Shooter)?.Position.X ?? projectile.Ward;
                Kindle(powder, projectile.Shooter, from, projectile.Kind is ProjectileKind.Firebolt or ProjectileKind.Flask);
                Impact(projectile, point, null, fighters);
                return true;
            }

            if (level.Chimes.FirstOrDefault(chime => chime.Idle && chime.Body.HasPoint(point)) is Chime bell)
            {
                Ring(bell);
                Impact(projectile, point, null, fighters);
                return true;
            }

            if (level.Dripstones.FirstOrDefault(drip => drip.Up && drip.Body.HasPoint(point)) is Dripstone spike)
            {
                spike.Fall();
                Impact(projectile, point, null, fighters);
                return true;
            }
        }

        if (level!.Solid(point) || point.Y > level.KillHeight)
        {
            Impact(projectile, point, null, fighters);
            return true;
        }

        return false;
    }

    private bool Sweep(Projectile wave, Vector2 point, IReadOnlyList<Fighter> fighters)
    {
        Rect2 front = new(point.X - 8, point.Y - 14, 16, 13);
        if (fighters.FirstOrDefault(fighter => !fighter.Evading && !fighter.Away && fighter.Body.Intersects(front)) is Fighter hit)
        {
            Remove(wave);
            Harm(hit, new Hit(wave.Damage, HitKind.Heavy, point.X - Math.Sign(wave.Velocity.X)), null);
            return true;
        }

        if (level!.Solid(point + new Vector2(Math.Sign(wave.Velocity.X) * 8, -10)))
        {
            Display(EffectKind.Dust, point);
            Remove(wave);
            return true;
        }

        return false;
    }

    private void Impact(Projectile projectile, Vector2 point, Enemy? target, IReadOnlyList<Fighter> fighters)
    {
        Remove(projectile);
        float from = fighters.FirstOrDefault(fighter => fighter.Id == projectile.Shooter)?.Position.X ?? projectile.Ward;
        switch (projectile.Kind)
        {
            case ProjectileKind.Flask:
                Noise(Sound.Explosion);
                Jolt(3, 0.25);
                Display(EffectKind.Burst, point);
                Display(EffectKind.Burst, point + new Vector2(18, -8));
                Display(EffectKind.Burst, point + new Vector2(-18, -6));
                foreach (Enemy enemy in Living.Where(enemy => enemy.Body.Grow(30).HasPoint(point)).ToList())
                {
                    Wound(enemy, new Hit(projectile.Damage, HitKind.Fire, point.X - Math.Sign(projectile.Velocity.X), 12), from, projectile.Mastery);
                }

                Burst(point, 30, projectile.Shooter, from);
                MakeNoise(point, 170);
                break;
            case ProjectileKind.Water:
                Noise(Sound.Squelch);
                Color water = new(0.55f, 0.8f, 0.98f);
                Display(EffectKind.Spark, point, water);
                Display(EffectKind.Shards, point + new Vector2(0, -6), water);
                foreach (Enemy enemy in Living.Where(enemy => !enemy.Warded(from) && enemy.Body.Grow(splashReach).HasPoint(point)).ToList())
                {
                    enemy.Brain!.Soak();
                    if (enemy.Brain.Wet)
                    {
                        Tell(Over(enemy, 14), "SOAKED", water);
                    }
                }

                foreach (Keg keg in level!.Kegs.Where(keg => keg.Body.Grow(splashReach).HasPoint(point)).ToList())
                {
                    if (keg.Snuff())
                    {
                        Tell(keg.Position + new Vector2(0, -20), "SNUFFED", water);
                    }
                }

                foreach (Projectile bomb in projectiles.Where(p => p.Kind == ProjectileKind.Bomb && p.Position.DistanceTo(point) <= splashReach + 12).ToList())
                {
                    Douse(bomb);
                }

                MakeNoise(point, 80);
                break;
            case ProjectileKind.Snare:
                Noise(Sound.Smoke);
                Display(EffectKind.Poof, point, new Color(0.9f, 0.93f, 0.97f));
                foreach (Enemy enemy in Living.Where(enemy => !enemy.Warded(from) && enemy.Body.Grow(30).HasPoint(point)).ToList())
                {
                    bool hidden = enemy.Brain!.Disguised;
                    enemy.Brain.Snare(projectile.Damage);
                    if (!hidden)
                    {
                        Tell(Over(enemy, 14), "SNARED", new Color(0.85f, 0.9f, 1));
                    }
                }

                MakeNoise(point, 100);
                break;
            case ProjectileKind.Snowball:
                Noise(Sound.Frost);
                Display(EffectKind.Poof, point, new Color(0.93f, 0.97f, 1));
                break;
            case ProjectileKind.Glob:
                Noise(Sound.Squelch);
                Display(EffectKind.Poof, point, new Color(0.31f, 0.82f, 0.66f));
                break;
            case ProjectileKind.Stone:
                Noise(Sound.ArrowHit);
                Display(EffectKind.Spark, point);
                MakeNoise(point, 170);
                break;
            case ProjectileKind.Firebolt:
                Noise(Sound.Explosion);
                Display(EffectKind.Burst, point);
                float blaze = projectile.Traits.Has(Trait.Wildfire) ? 44 : 18;
                foreach (Enemy enemy in Living.Where(enemy => enemy == target || enemy.Body.Grow(blaze).HasPoint(point)).ToList())
                {
                    Wound(enemy, new Hit(projectile.Damage, HitKind.Fire, point.X - Math.Sign(projectile.Velocity.X), 6), from, projectile.Mastery);
                }

                Burst(point, blaze, projectile.Shooter, from);
                if (target is not null)
                {
                    Stir(projectile.Shooter, projectile.Vigor);
                }

                break;
            case ProjectileKind.Meteor:
                Noise(Sound.Explosion);
                Jolt(2, 0.18);
                Display(EffectKind.Burst, point);
                Display(EffectKind.Shards, point, new Color(1, 0.55f, 0.15f));
                foreach (Enemy enemy in Living.Where(enemy => enemy == target || enemy.Body.Grow(starReach).HasPoint(point)).ToList())
                {
                    Wound(enemy, new Hit(projectile.Damage, HitKind.Fire, point.X - Math.Sign(projectile.Velocity.X), 8), from, projectile.Mastery);
                }

                Burst(point, starReach, projectile.Shooter, from);
                MakeNoise(point, 170);
                break;
            case ProjectileKind.ReturnedSeed:
                Noise(Sound.ArrowHit);
                Display(EffectKind.Spark, point);
                if (target is not null)
                {
                    Wound(target, new Hit(projectile.Damage, HitKind.Heavy, point.X - Math.Sign(projectile.Velocity.X)), from, projectile.Mastery);
                }

                break;
            default:
                if (target is not null)
                {
                    Pierce(projectile, point, target, from);
                }
                else
                {
                    Noise(Sound.ArrowHit);
                }

                break;
        }
    }

    private void Douse(Projectile bomb)
    {
        Tell(bomb.Position + new Vector2(0, -14), "SNUFFED", new Color(0.7f, 0.9f, 1));
        Display(EffectKind.Poof, bomb.Position, new Color(0.75f, 0.78f, 0.85f));
        Remove(bomb);
    }

    private void Pierce(Projectile arrow, Vector2 point, Enemy target, float from)
    {
        Noise(Sound.ArrowHit);
        float damage = arrow.Damage * (target.Brain!.Unaware ? 1.5f : 1);
        bool great = arrow.Kind == ProjectileKind.GreatArrow;
        Stir(arrow.Shooter, arrow.Vigor);
        Wound(target, new Hit(damage, great ? HitKind.Heavy : HitKind.Arrow, point.X - Math.Sign(arrow.Velocity.X), great ? 22 : 4, Coating: arrow.Coating), from, arrow.Mastery);
    }

    // What a swing reaches besides whoever is in its way.
    private void Reach(Rect2 swing, Fighter actor)
    {
        foreach (Urn urn in level!.Urns.Where(urn => urn.Body.Intersects(swing)).ToList())
        {
            Smash(urn, actor.Id);
        }

        foreach (Keg keg in level.Kegs.Where(keg => keg.Body.Intersects(swing)).ToList())
        {
            Kindle(keg, actor.Id, actor.Position.X);
        }

        if (actor.Coating == Coating.Cinder)
        {
            foreach (GasVent vent in level.Vents.Where(vent => vent.Cloud.Intersects(swing)).ToList())
            {
                Flare(vent, actor.Id, actor.Position.X);
            }
        }

        foreach (Dripstone drip in level.Dripstones.Where(drip => drip.Body.Intersects(swing)).ToList())
        {
            drip.Fall();
        }

        foreach (Chime chime in level.Chimes.Where(chime => chime.Body.Intersects(swing)).ToList())
        {
            Ring(chime);
        }
    }

    // What fire bursting somewhere does to the things standing about.
    private void Burst(Vector2 at, float radius, int owner, float from)
    {
        foreach (Urn urn in level!.Urns.Where(urn => urn.Body.Grow(radius).HasPoint(at)).ToList())
        {
            Smash(urn, owner);
        }

        foreach (Keg keg in level.Kegs.Where(keg => keg.Body.Grow(radius).HasPoint(at)).ToList())
        {
            Kindle(keg, owner, from, true);
        }

        foreach (GasVent vent in level.Vents.Where(vent => vent.Cloud.Grow(radius).HasPoint(at)).ToList())
        {
            Flare(vent, owner, from);
        }

        foreach (Chime chime in level.Chimes.Where(chime => chime.Body.Grow(radius).HasPoint(at)).ToList())
        {
            Ring(chime);
        }
    }

    private void Kindle(Keg keg, int lighter, float from, bool quick = false)
    {
        if (keg.Light(lighter, from, quick))
        {
            Noise(Sound.Fire);
            Tell(keg.Position + new Vector2(0, -20), "FUSE LIT", new Color(1, 0.65f, 0.25f));
        }
    }

    private void AdvanceKegs(IReadOnlyList<Fighter> fighters, double delta)
    {
        foreach (Keg keg in level!.Kegs)
        {
            if (keg.Advance(delta))
            {
                Blast(keg, fighters);
            }
        }
    }

    // A blast spares nobody near it. A guard turned to it takes some of the weight, and a dodge through it all.
    private void Blast(Keg keg, IReadOnlyList<Fighter> fighters)
    {
        Vector2 heart = keg.Heart;
        Display(EffectKind.Shards, heart, new Color(0.64f, 0.2f, 0.14f));
        Display(EffectKind.Dust, keg.Position);
        Detonate(fighters, heart, blastReach, blastDamage, blastOnEnemies, keg.Lighter, keg.Ward);
    }

    // The cloud goes up the moment flame touches it.
    private void Flare(GasVent vent, int lighter, float from)
    {
        if (!vent.Ignite())
        {
            return;
        }

        Tell(vent.Position + new Vector2(0, -26), "THE GAS CATCHES", new Color(0.8f, 1, 0.35f));
        Display(EffectKind.Poof, vent.Heart, new Color(0.75f, 0.95f, 0.3f));
        Detonate([Local(), .. Others], vent.Heart, gasReach, gasOnFighters, gasOnEnemies, lighter, from);
    }

    // An explosion spares nobody near it, and sets off whatever else is ready to go.
    private void Detonate(IReadOnlyList<Fighter> fighters, Vector2 heart, float radius, float onFighters, float onEnemies, int lighter, float ward)
    {
        Noise(Sound.Explosion);
        Jolt(4, 0.35);
        Display(EffectKind.Blast, heart);
        foreach (Fighter fighter in fighters.Where(fighter => !fighter.Away && !fighter.Down && fighter.Body.Grow(radius - 12).HasPoint(heart)).ToList())
        {
            Harm(fighter, new Hit(onFighters, HitKind.Heavy, heart.X), null);
        }

        foreach (Enemy enemy in Living.Where(enemy => enemy.Body.Grow(radius - 12).HasPoint(heart)).ToList())
        {
            Wound(enemy, new Hit(onEnemies, HitKind.Fire, heart.X, 20), ward);
            if (enemy.Brain!.Alive && !enemy.Brain.Stats.Boss && !enemy.Warded(ward))
            {
                enemy.Brain.Stagger(1);
            }
        }

        foreach (Dripstone drip in level!.Dripstones.Where(drip => drip.Body.Grow(radius).HasPoint(heart)).ToList())
        {
            drip.Fall();
        }

        Burst(heart, radius - 12, lighter, ward);
        MakeNoise(heart, 240);
    }

    // Bog water is only felt underfoot, and a leap out of it has already been blunted.
    private void Wade()
    {
        bool bogged = player!.IsOnFloor() && !Boons.Wading && level!.BogAt(player.Position);
        if (bogged && !player.Bogged)
        {
            Sounds?.Play(Sound.Squelch);
        }

        player.Bogged = bogged || (player.Bogged && !player.IsOnFloor());
    }

    // Each player breathes for themselves: a moment in the gas does nothing, but lingering in it poisons.
    private void Breathe(double delta)
    {
        bool choking = !Away && player!.Combat?.Defeated != true && level!.Vents.Any(vent => vent.State == VentState.Gathered && vent.Cloud.Intersects(player.Body));
        if (!choking)
        {
            breath = 0;
            choked = false;
            return;
        }

        breath += delta;
        if (breath < gasHold)
        {
            return;
        }

        breath = 0;
        if (Boons.PoisonProof)
        {
            return;
        }

        // It is said once for each stay in the gas, while the poison is renewed for as long as the stay lasts.
        if (!choked)
        {
            Say(player!.Position + new Vector2(0, -14), "POISONED", new Color(0.6f, 0.95f, 0.4f));
            choked = true;
        }

        Poisoned?.Invoke();
    }

    // Each machine keeps the spikes' time, which the simulating one corrects, and hears those close by.
    private void Keep(double delta)
    {
        trapClock += delta;
        foreach (Lift lift in level!.Lifts)
        {
            lift.Keep(trapClock);
        }

        foreach (Spikes trap in level!.Traps)
        {
            if (trap.Keep(trapClock) && Math.Abs(player!.Position.X - trap.Position.X) <= spikeEarshot)
            {
                Sounds?.Play(Sound.Block);
            }
        }

        foreach (FlameVent vent in level!.Flames)
        {
            if (vent.Keep(trapClock) && Math.Abs(player!.Position.X - vent.Position.X) <= spikeEarshot)
            {
                Sounds?.Play(Sound.Fire);
            }
        }
    }

    // Each eruption catches whoever stands in it, once. What was born in the fire stands in it unharmed.
    private void Scorch(IReadOnlyList<Fighter> fighters)
    {
        foreach (FlameVent vent in level!.Flames.Where(vent => vent.State == FlameState.Burning))
        {
            Rect2 column = vent.Column;
            int round = vent.Round(trapClock);
            foreach (Fighter fighter in fighters.Where(fighter => !fighter.Away && !fighter.Down && !fighter.Evading && fighter.Body.Intersects(column)).ToList())
            {
                if (!scorched.TryGetValue((vent, fighter.Id), out int last) || last != round)
                {
                    scorched[(vent, fighter.Id)] = round;
                    Harm(fighter, new Hit(flameDamage, HitKind.Flame, vent.Position.X), null);
                }
            }

            foreach (Enemy enemy in Living.Where(enemy => !enemy.Brain!.Unaware && !enemy.Brain.Stats.FireBorn && enemy.Body.Intersects(column)).ToList())
            {
                if (!scorchedEnemies.TryGetValue((vent, enemy), out int last) || last != round)
                {
                    scorchedEnemies[(vent, enemy)] = round;
                    Wound(enemy, new Hit(flameOnEnemies, HitKind.Fire, vent.Position.X), vent.Position.X);
                }
            }
        }
    }

    // Each rise catches whoever stands on it, once. The dead on their rounds step round their own traps; one in
    // pursuit does not watch where it puts its feet, and so can be led onto them.
    private void Gore(IReadOnlyList<Fighter> fighters)
    {
        foreach (Spikes trap in level!.Traps.Where(trap => trap.State == SpikeState.Up))
        {
            Rect2 teeth = trap.Teeth;
            int round = trap.Round(trapClock);
            foreach (Fighter fighter in fighters.Where(fighter => !fighter.Away && !fighter.Down && !fighter.Evading && fighter.Position.Y > trap.Position.Y - 10 && fighter.Body.Intersects(teeth)).ToList())
            {
                if (!gored.TryGetValue((trap, fighter.Id), out int last) || last != round)
                {
                    gored[(trap, fighter.Id)] = round;
                    Harm(fighter, new Hit(spikeDamage, HitKind.Crush, trap.Position.X), null);
                }
            }

            foreach (Enemy enemy in Living.Where(enemy => !enemy.Brain!.Unaware && !enemy.Brain.Stats.Flies && !enemy.Brain.Stats.Hangs && enemy.Position.Y > trap.Position.Y - 10 && enemy.Body.Intersects(teeth)).ToList())
            {
                if (!goredEnemies.TryGetValue((trap, enemy), out int last) || last != round)
                {
                    goredEnemies[(trap, enemy)] = round;
                    Tell(Over(enemy, 14), "SPIKED", new Color(0.85f, 0.88f, 0.95f));
                    Wound(enemy, new Hit(spikeOnEnemies, HitKind.Finisher, trap.Position.X), trap.Position.X);
                }
            }
        }
    }

    // Breaking pots is heard by whatever is about.
    private void Smash(Urn urn, int owner)
    {
        if (!urn.Smash())
        {
            return;
        }

        Display(EffectKind.Shards, urn.Position + new Vector2(0, -10), urn.Clay);
        Noise(Sound.Shatter);
        MakeNoise(urn.Position, 90);
        Smashed?.Invoke(urn, owner);
    }

    // Walking under a loose spike shakes it free, unless creeping; what it comes down on takes the weight.
    private void AdvanceDripstones(IReadOnlyList<Fighter> fighters, double delta)
    {
        foreach (Dripstone drip in level!.Dripstones)
        {
            if (drip.State == DripState.Hanging && fighters.Any(fighter => Disturbs(fighter, drip)))
            {
                drip.Loosen();
                Display(EffectKind.Dust, drip.Position + new Vector2(0, 8));
            }

            drip.Advance(delta);
            if (drip.State != DripState.Falling)
            {
                continue;
            }

            Rect2 point = drip.Point;
            List<Fighter> hit = [.. fighters.Where(fighter => !fighter.Away && !fighter.Down && !fighter.Evading && fighter.Body.Intersects(point))];
            List<Enemy> struck = [.. Living.Where(enemy => enemy.Body.Intersects(point))];
            if (hit.Count == 0 && struck.Count == 0 && !level.Covered(drip.Tip) && drip.Tip.Y <= level.KillHeight)
            {
                continue;
            }

            Display(EffectKind.Shards, drip.Tip + new Vector2(0, -6), new Color(0.64f, 0.49f, 0.39f));
            Display(EffectKind.Dust, drip.Tip);
            Noise(Sound.Shatter);
            MakeNoise(drip.Tip, 130);
            drip.Shatter();
            foreach (Fighter fighter in hit)
            {
                Harm(fighter, new Hit(crushDamage, HitKind.Crush, point.GetCenter().X), null);
            }

            foreach (Enemy enemy in struck)
            {
                Wound(enemy, new Hit(crushOnEnemies, HitKind.Heavy, point.GetCenter().X, 8), point.GetCenter().X);
            }
        }
    }

    private bool Disturbs(Fighter fighter, Dripstone drip)
        => !fighter.Away
            && !fighter.Down
            && fighter.Stance is Stance.Walking or Stance.Sprinting
            && Math.Abs(fighter.Position.X - drip.Position.X) <= underDrip
            && fighter.Position.Y > drip.Tip.Y;

    // Each machine throws its own player up, and only shows the others being thrown.
    private void Bounce(double delta)
    {
        Vector2 feet = player!.Position;
        foreach (Springcap cap in level!.Springcaps)
        {
            if (player.Velocity.Y >= 0 && cap.Catches(feet.X, feetBefore, feet.Y))
            {
                player.Bounce();
                cap.Squash();
                Sounds?.Play(Sound.Spring);
                Show(EffectKind.Dust, new Vector2(feet.X, cap.Surface + 4));
            }
            else if (Others.Any(other => cap.Throws(other.Position, other.Velocity)))
            {
                cap.Squash();
            }

            cap.Advance(delta);
        }

        feetBefore = feet.Y;
    }

    // Each machine works its own ledges from where it sees everyone standing, so nothing need be said about them.
    private void Creak(double delta)
    {
        foreach (Crumble ledge in level!.Crumbles)
        {
            bool trodden = (player!.IsOnFloor() && ledge.Bears(player.Position))
                || Others.Any(other => !other.Away && Math.Abs(other.Velocity.Y) < 1 && ledge.Bears(other.Position));
            if (trodden && ledge.Tread())
            {
                Sounds?.Play(Sound.Crack);
            }

            bool obstructed = ledge.Space.Intersects(player.Body) || Others.Any(other => ledge.Space.Intersects(other.Body));
            if (ledge.Advance(delta, obstructed))
            {
                Show(EffectKind.Shards, ledge.Position + new Vector2(0, 6), new Color(0.75f, 0.88f, 1));
                Show(EffectKind.Dust, ledge.Position + new Vector2(0, 6));
                if (Math.Abs(player.Position.X - ledge.Position.X) <= spikeEarshot)
                {
                    Sounds?.Play(Sound.Shatter);
                }
            }
        }
    }

    // The first wolf to find someone calls the others near it, who need no calling of their own.
    private void Howl(Enemy wolf, Fighter target)
    {
        if (wolf.Kind is not (EnemyKind.FrostWolf or EnemyKind.CinderHound) || wolf.Brain!.State is EnemyState.Patrol or EnemyState.Suspicious or EnemyState.Dead || !howled.Add(wolf))
        {
            return;
        }

        List<Enemy> pack = [.. Living.Where(other => other.Kind == wolf.Kind && other.Brain!.Unaware && other.Position.DistanceTo(wolf.Position) <= howlReach)];
        if (pack.Count == 0)
        {
            return;
        }

        Noise(Sound.Howl);
        Tell(Over(wolf, 14), "HOWL", wolf.Kind == EnemyKind.CinderHound ? new Color(1, 0.7f, 0.35f) : new Color(0.75f, 0.88f, 1));
        foreach (Enemy other in pack)
        {
            other.Brain!.Rouse(target.Position.X);
            howled.Add(other);
        }
    }

    private void MakeNoise(Vector2 at, float radius)
    {
        foreach (Enemy enemy in Living.Where(enemy => enemy.Position.DistanceTo(at) <= radius))
        {
            enemy.Brain!.Hear(at.X);
        }
    }

    private void Remove(Projectile projectile)
    {
        projectiles.Remove(projectile);
        projectile.QueueFree();
    }

    // Whoever it can notice, the nearest of them; failing that whoever is nearest, to be searched for.
    private Fighter Quarry(Enemy enemy, IReadOnlyList<Fighter> fighters)
    {
        if (fighters.Count == 1)
        {
            return fighters[0];
        }

        List<Fighter> present = [.. fighters.Where(fighter => !fighter.Away && !fighter.Down)];
        return present.Where(fighter => Notice(enemy, fighter) > 0).MinBy(fighter => fighter.Position.DistanceTo(enemy.Position))
            ?? present.MinBy(fighter => fighter.Position.DistanceTo(enemy.Position))
            ?? fighters[0];
    }

    private float Notice(Enemy enemy, Fighter fighter)
    {
        IEnemyBrain brain = enemy.Brain!;
        // In the dark everything but a light of its own sees less far.
        float sight = brain.Stats.Sight * (enemy.Kind == EnemyKind.Wisp ? 1 : 1 - (nightBlindness * Night));
        return Perception!.Notice(fighter.Position - enemy.Position, brain.FacingRight, sight, fighter.Stance, fighter.Concealed || fighter.Down || fighter.Away, brain.State == EnemyState.Alert);
    }

    private void AdvanceEnemies(IReadOnlyList<Fighter> fighters, double delta)
    {
        foreach (Enemy enemy in Foes.ToList())
        {
            if (doomed.ContainsValue(enemy))
            {
                continue;
            }

            IEnemyBrain brain = enemy.Brain!;
            Fighter target = Quarry(enemy, fighters);
            Vector2 offset = target.Position - enemy.Position;
            bool hidden = brain.Disguised;
            bool quiet = target.Concealed || target.Away || target.Stance == Stance.Crouching;
            EnemyStep step = enemy.Advance(new EnemyView(target.Position.X, offset.Y, Notice(enemy, target), !target.Down && !target.Away, quiet), delta);
            if (hidden && !brain.Disguised)
            {
                Unmask(enemy);
            }

            if (step.Burns)
            {
                Wound(enemy, new Hit(burnDamage, HitKind.Burn, brain.KindledFrom), brain.KindledFrom);
                if (!brain.Alive)
                {
                    continue;
                }
            }

            // A champion is known for one when it first comes for someone.
            if (brain.Champion != Champion.None && brain.State == EnemyState.Alert && declared.Add(enemy))
            {
                Noise(Sound.Champion);
                Tell(Over(enemy, 28), $"{brain.Champion.ToString().ToUpperInvariant()} CHAMPION", enemy.Livery);
            }

            Howl(enemy, target);
            bool crushing = enemy.Kind == EnemyKind.Gulper && step.Slams;
            bool heavy = crushing || enemy.Kind is EnemyKind.Brute or EnemyKind.BarrowKing or EnemyKind.Golem or EnemyKind.Troll or EnemyKind.Warden or EnemyKind.Colossus;
            bool slimy = enemy.Kind is EnemyKind.Slime or EnemyKind.SlimeQueen;
            bool tongued = !crushing && enemy.Kind is EnemyKind.Toad or EnemyKind.Gulper;
            if (step.Strikes)
            {
                Noise(tongued ? Sound.Croak : brain.Stats.Flies ? Sound.Screech : heavy ? Sound.HeavySwing : Sound.Swing);
                foreach (Fighter struck in fighters.Where(fighter => !fighter.Away && Reaches(enemy, step, fighter)))
                {
                    HitKind blow = tongued ? HitKind.Tongue : heavy ? HitKind.Heavy : slimy ? HitKind.Venom : HitKind.Light;
                    Harm(struck, new Hit(brain.Stats.Damage, blow, enemy.Position.X), enemy);
                    if (!struck.Evading)
                    {
                        brain.Feed();
                    }
                }
            }

            if (step.Slams)
            {
                Slam(enemy, step.FacingRight);
            }

            if (step.Calls)
            {
                Call(enemy, target);
            }

            if (step.Shoots)
            {
                Shoot(enemy, step.FacingRight, target);
            }
        }

        if (!heralded && Boss is Enemy boss)
        {
            heralded = true;
            Noise(Sound.Roar);
            Tell(Over(boss, 28), boss.Title.ToUpperInvariant(), new Color(1, 0.8f, 0.3f));
        }
    }

    // A diving flyer bites whatever it passes through, whichever way it is by then facing.
    private bool Reaches(Enemy enemy, EnemyStep step, Fighter fighter)
    {
        IEnemyBrain brain = enemy.Brain!;

        // The mount's bulk can be reached from further off.
        float bulk = fighter.Mounted ? 24 : 10;

        // A belly flop lands on both sides, and nowhere near as far as the tongue goes.
        if (enemy.Kind == EnemyKind.Gulper && step.Slams)
        {
            return Math.Abs(fighter.Position.X - enemy.Position.X) <= enemy.Footing + bulk && Math.Abs(fighter.Position.Y - enemy.Position.Y) < 40;
        }

        float reach = enemy.Kind == EnemyKind.Briar ? 34 : brain.Stats.Range;
        return Math.Abs(fighter.Position.X - enemy.Position.X) <= reach + bulk
            && (brain.Stats.Flies || brain.Stats.Pounces || (fighter.Position.X >= enemy.Position.X) == step.FacingRight)
            && Math.Abs(fighter.Position.Y - enemy.Position.Y) < 40;
    }

    private void Slam(Enemy enemy, bool facingRight)
    {
        float direction = facingRight ? 1 : -1;
        Noise(Sound.Slam);
        Jolt(3, 0.25);
        Display(EffectKind.Dust, enemy.Position + new Vector2(enemy.Footing * direction, 0));
        Wave(enemy, direction);

        // Enraged, the blow sends a wave behind as well.
        if (enemy.Brain!.Enraged)
        {
            Wave(enemy, -direction);
        }
    }

    private void Wave(Enemy enemy, float direction)
        => Launch(enemy.Kind switch { EnemyKind.Golem => ProjectileKind.Quake, EnemyKind.Warden => ProjectileKind.Quake, EnemyKind.Troll => ProjectileKind.Rime, EnemyKind.Gulper => ProjectileKind.Wash, EnemyKind.Colossus => ProjectileKind.Magma, _ => ProjectileKind.Shockwave }, enemy.Position + new Vector2((enemy.Footing + 8) * direction, 0), new Vector2(170 * direction, 0), 0, enemy.Brain!.Stats.Damage * 0.75f);

    private void Call(Enemy caller, Fighter target)
    {
        Noise(Sound.Roar);
        Jolt(2, 0.4);
        string cry = caller.Kind switch { EnemyKind.SlimeQueen => "COME, MY DARLINGS!", EnemyKind.Troll => "TO ME, WHITE ONES!", EnemyKind.Gulper => "BRRRUP! BRRRUP!", EnemyKind.Warden => "WIND THE WORKS!", EnemyKind.Colossus => "WAKE, EMBERS!", _ => "RISE, MY BROOD!" };
        Tell(Over(caller, 28), cry, new Color(0.5f, 1, 0.9f));
        foreach (Enemy sleeper in level!.Enemies.Where(enemy => enemy.Sleeping && enemy.Dormant && !enemy.Ambush && enemy.Trial == 0 && enemy.Chamber == 0 && enemy.Awakens.Length == 0).ToList())
        {
            sleeper.Wake(target.Position.X);
            howled.Add(sleeper);
            Display(EffectKind.Poof, sleeper.Position + new Vector2(0, -16), new Color(0.4f, 0.9f, 0.8f));
        }
    }

    private void Rise(float toward)
    {
        if (Waiting is not Enemy boss)
        {
            return;
        }

        boss.Wake(toward);
        Noise(Sound.Squelch);
        Jolt(3, 0.6);
        foreach (Vector2 offset in new[] { new Vector2(-30, -8), new Vector2(30, -8), new Vector2(0, -34) })
        {
            Display(EffectKind.Poof, boss.Position + offset, new Color(0.31f, 0.82f, 0.66f));
        }

        Display(EffectKind.Dust, boss.Position);
    }

    // What flies at someone in the middle of a dodge passes them by without ever striking, so it is looked for here.
    private void Graze(IPlayerCombat combat)
    {
        if (!combat.Evading || Away)
        {
            return;
        }

        Rect2 body = player!.Body;
        if ((Mirrored ? reflected.Values : projectiles.AsEnumerable()).Any(shot => shot.Kind switch
        {
            ProjectileKind.Shockwave or ProjectileKind.Quake or ProjectileKind.Rime or ProjectileKind.Wash or ProjectileKind.Magma => body.Intersects(new Rect2(shot.Position.X - 8, shot.Position.Y - 14, 16, 13)),
            ProjectileKind.EnemyArrow or ProjectileKind.Seed or ProjectileKind.Mote or ProjectileKind.Web or ProjectileKind.Glob or ProjectileKind.Snowball or ProjectileKind.Cinder => body.HasPoint(shot.Position),
            _ => false,
        }))
        {
            Slip();
        }
    }

    private void Slip()
    {
        if (player?.Combat?.Slip() != true)
        {
            return;
        }

        // Only the one who dodged is told of it.
        Say(player.Position, "PERFECT DODGE", new Color(0.6f, 0.85f, 1));
        Show(EffectKind.Spark, player.Position + new Vector2(0, -28));
        Sounds?.Play(Sound.Parry);
    }

    private void Shoot(Enemy enemy, bool facingRight, Fighter target)
    {
        // A wisp throws light straight at its mark, slowly enough to be stepped round.
        if (enemy.Kind == EnemyKind.Wisp)
        {
            Vector2 heart = enemy.Position + new Vector2(facingRight ? 10 : -10, -18);
            Vector2 at = target.Position + new Vector2(0, target.Mounted ? -46 : -26);
            Noise(Sound.Frost);
            Launch(ProjectileKind.Mote, heart, (at - heart).Normalized() * 130, 0, enemy.Brain!.Stats.Damage);
            return;
        }

        // A spider's web arcs lazily, so that there is time to dodge it, block it or cut it down.
        if (enemy.Kind == EnemyKind.Spider)
        {
            Vector2 mouth = enemy.Position + new Vector2(facingRight ? 16 : -16, -10);
            Vector2 mark = target.Position + new Vector2(0, target.Mounted ? -46 : -22);
            Noise(Sound.Dodge);
            Launch(ProjectileKind.Web, mouth, Lob(mouth, mark, 150, 220, facingRight), 220, 3);
            return;
        }

        // The queen's gel goes high and takes its time, whether her mark is across the cave or over her head.
        if (enemy.Kind == EnemyKind.SlimeQueen)
        {
            Vector2 mouth = enemy.Position + new Vector2(facingRight ? 24 : -24, -20);
            Vector2 mark = target.Position + new Vector2(0, target.Mounted ? -46 : -22);
            float time = Math.Max(Math.Abs(mark.X - mouth.X) / 170, 0.55f);
            Noise(Sound.Squelch);
            Launch(ProjectileKind.Glob, mouth, new Vector2((mark.X - mouth.X) / time, ((mark.Y - mouth.Y) / time) - (300 * time / 2)), 300, enemy.Brain!.Stats.Damage * 0.7f);
            return;
        }

        // A snow imp lobs over its head, high enough to be watched coming.
        if (enemy.Kind == EnemyKind.Imp)
        {
            Vector2 hand = enemy.Position + new Vector2(facingRight ? 10 : -10, -28);
            Vector2 mark = target.Position + new Vector2(0, target.Mounted ? -46 : -24);
            Noise(Sound.Swing);
            Launch(ProjectileKind.Snowball, hand, Lob(hand, mark, 170, 300, facingRight), 300, enemy.Brain!.Stats.Damage);
            return;
        }

        // A pyre imp lobs a coal the same way, a little flatter.
        if (enemy.Kind == EnemyKind.PyreImp)
        {
            Vector2 hand = enemy.Position + new Vector2(facingRight ? 10 : -10, -28);
            Vector2 mark = target.Position + new Vector2(0, target.Mounted ? -46 : -24);
            Noise(Sound.Swing);
            Launch(ProjectileKind.Cinder, hand, Lob(hand, mark, 180, 260, facingRight), 260, enemy.Brain!.Stats.Damage);
            return;
        }

        // A sapper tosses a lit bomb at the feet of its mark.
        if (enemy.Kind == EnemyKind.Sapper)
        {
            Vector2 hand = enemy.Position + new Vector2(facingRight ? 10 : -10, -28);
            Vector2 mark = target.Position + new Vector2(0, -6);
            Noise(Sound.Swing);
            Launch(ProjectileKind.Bomb, hand, Lob(hand, mark, 150, 600, facingRight), 600, enemy.Brain!.Stats.Damage);
            return;
        }

        // A briar lobs from the mouth, slowly enough to be met with a blade; an archer shoots flat and fast.
        bool seed = enemy.Kind == EnemyKind.Briar;
        Vector2 from = enemy.Position + new Vector2(facingRight ? 14 : -14, seed ? -34 : -32);
        Vector2 to = target.Position + new Vector2(0, target.Mounted ? -46 : -26);
        float speed = seed ? 150 : 300;
        float fall = seed ? 260 : 160;
        Noise(Sound.Bow);
        Launch(seed ? ProjectileKind.Seed : ProjectileKind.EnemyArrow, from, Lob(from, to, speed, fall, facingRight), fall, enemy.Brain!.Stats.Damage);
    }

    // The velocity that carries something from one point to another while it falls.
    private Vector2 Lob(Vector2 from, Vector2 to, float speed, float fall, bool rightward)
    {
        float time = Math.Max(Math.Abs(to.X - from.X) / speed, 0.05f);
        return new Vector2(rightward ? speed : -speed, ((to.Y - from.Y) / time) - (fall * time / 2));
    }

    // A seed met with a blade flies back at whoever spat it, and is then the one's who struck it.
    private void Return(Projectile seed, Fighter actor)
    {
        float speed = 260;
        bool rightward = seed.Origin.X >= seed.Position.X;
        Launch(ProjectileKind.ReturnedSeed, seed.Position, Lob(seed.Position, seed.Origin, speed, seed.Fall, rightward), seed.Fall, seed.Damage * 3, actor);
        Display(EffectKind.Spark, seed.Position);
        Tell(seed.Position + new Vector2(0, 30), "RETURNED", new Color(1, 0.9f, 0.45f));
        Noise(Sound.Parry);
        Remove(seed);
    }

    private void Harm(Fighter target, Hit hit, Enemy? attacker)
    {
        int index = attacker is null ? -1 : IndexOf(attacker);
        if (target.Id == Self)
        {
            Hurt(hit, index);
        }
        else
        {
            Struck?.Invoke(target.Id, new Blow { Damage = hit.Damage, Hit = (int)hit.Kind, FromX = hit.FromX, Attacker = index });
        }
    }

    // The local player's own guard, gear and mount decide what a blow does to them.
    private void Hurt(Hit hit, int attacker)
    {
        if (hit.Kind is HitKind.Fire or HitKind.Flame && Boons.Fireproof)
        {
            return;
        }

        // Nothing held up in front stops what comes down from above, or up from underneath.
        bool facing = hit.Kind is not (HitKind.Crush or HitKind.Flame) && hit.FromX >= player!.Position.X == player.FacingRight;
        Vector2 at = player!.Position + new Vector2(0, -30);
        bool mounted = player.Mounted;

        // In the saddle the mount takes half of every blow that gets through.
        float share = mounted ? 0.5f : 1;
        HitOutcome outcome = player.Combat!.Receive(hit with { Damage = hit.Damage * share * Boons.Taken }, facing);
        if (mounted)
        {
            Unseat(hit, outcome);
        }

        if (outcome == HitOutcome.Ignored && player.Combat.Evading)
        {
            Slip();
        }

        switch (outcome)
        {
            case HitOutcome.Parried:
                if (attacker >= 0 && Mirrored)
                {
                    Asked?.Invoke(new Deed { Parried = attacker });
                }
                else if (attacker >= 0)
                {
                    level!.Enemies.ElementAtOrDefault(attacker)?.Brain?.Stagger(1.4);
                }

                Sounds?.Play(Sound.Parry);
                Weigh(Local(), 0.1f, 1);
                Show(EffectKind.Spark, at, new Color(1, 0.95f, 0.5f));
                Say(player.Position, "PARRY!", new Color(1, 0.9f, 0.4f));
                break;
            case HitOutcome.Blocked:
                Sounds?.Play(Sound.Block);
                Show(EffectKind.Spark, at);
                player.Shove(hit.FromX >= player.Position.X ? -90 : 90);
                break;
            case HitOutcome.GuardBroken:
                Sounds?.Play(Sound.Hurt);
                Weigh(Local(), 0.06f, 3);
                Say(player.Position, "GUARD BROKEN", new Color(1, 0.5f, 0.3f));
                player.Shove(hit.FromX >= player.Position.X ? -160 : 160);
                break;
            case HitOutcome.Rallied:
                Sounds?.Play(Sound.Parry);
                Weigh(Local(), 0.12f, 3);
                Show(EffectKind.Spark, at, new Color(1, 0.8f, 0.3f));
                Say(player.Position, "LAST STAND", new Color(1, 0.8f, 0.3f));
                break;
            case HitOutcome.Hurt:
            case HitOutcome.Died:
                Sounds?.Play(outcome == HitOutcome.Died ? Sound.Defeat : Sound.Hurt);
                Weigh(Local(), 0.06f, 3);
                Show(EffectKind.Spark, at, new Color(1, 0.3f, 0.3f));

                // A tongue drags whoever it catches in. Rock from above only knocks the wind out: a shove sideways would
                // tip people off ledges.
                float away = player.Position.X - hit.FromX;
                if (hit.Kind == HitKind.Tongue && (Boons.Anchored || Math.Abs(away) > dragFrom))
                {
                    if (!Boons.Anchored)
                    {
                        player.Shove(-Math.Sign(away) * Math.Min(Math.Abs(away) * 4.5f, 380));
                        Say(player.Position + new Vector2(0, -14), "DRAGGED", new Color(0.95f, 0.55f, 0.65f));
                    }
                }
                else if (hit.Kind is not (HitKind.Crush or HitKind.Flame))
                {
                    player.Shove(hit.FromX >= player.Position.X ? -150 : 150);
                }

                if (outcome == HitOutcome.Hurt && hit.Kind == HitKind.Venom && !Boons.PoisonProof)
                {
                    Say(player.Position + new Vector2(0, -14), "POISONED", new Color(0.6f, 0.95f, 0.4f));
                    Poisoned?.Invoke();
                }

                if (outcome == HitOutcome.Hurt && hit.Kind == HitKind.Snow)
                {
                    Say(player.Position + new Vector2(0, -14), "CHILLED", new Color(0.7f, 0.88f, 1));
                    Numbed?.Invoke();
                }

                if (outcome == HitOutcome.Hurt && hit.Kind == HitKind.Web)
                {
                    Say(player.Position + new Vector2(0, -14), "WEBBED", new Color(0.85f, 0.9f, 1));
                    Webbed?.Invoke();
                }

                break;
        }
    }

    private void Unseat(Hit hit, HitOutcome outcome)
    {
        if (outcome is not (HitOutcome.Hurt or HitOutcome.GuardBroken or HitOutcome.Rallied or HitOutcome.Died))
        {
            return;
        }

        IMount mount = player!.Mount!;
        bool bolted = mount.Take(hit.Damage * 0.5f * Boons.MountTaken, Boons.Traits);
        bool jolted = outcome == HitOutcome.GuardBroken || (hit.Kind == HitKind.Heavy && !mount.Stats.Steadfast);
        bool thrown = bolted || outcome == HitOutcome.Died || (jolted && !Boons.Traits.Has(Trait.SureSeat));
        if (!thrown)
        {
            return;
        }

        mount.Dismount();
        player.ShowMount();
        if (outcome != HitOutcome.Died)
        {
            Say(player.Position + new Vector2(0, -14), bolted ? "YOUR MOUNT BOLTED" : "UNSEATED", new Color(1, 0.55f, 0.3f));
        }
    }

    // Say, Show and Sounds are for this player alone; Tell, Display, Noise and Jolt are what happens in the
    // world, passed on to whoever mirrors it.
    private void Say(Vector2 feet, string text, Color color) => Add(new Effect { Kind = EffectKind.Text, Position = feet + new Vector2(0, -60), Text = text, Color = color });

    private void Show(EffectKind kind, Vector2 at, Color? color = null) => Add(new Effect { Kind = kind, Position = at, Color = color ?? Colors.White });

    // Words about an enemy start clear of its health bar and mark, however tall it is, so that neither is hidden just
    // as it changes. The numbers go lowest and anything said further up.
    private Vector2 Over(Enemy enemy, float further = 0) => new(enemy.Position.X, enemy.Body.Position.Y + 32 - further - (enemy.Sought ? questRoom : 0));

    private void Tell(Vector2 feet, string text, Color color)
    {
        Say(feet, text, color);
        Pass(EffectKind.Text, feet + new Vector2(0, -60), text, color);
    }

    private void Display(EffectKind kind, Vector2 at, Color? color = null)
    {
        Show(kind, at, color);
        Pass(kind, at, string.Empty, color ?? Colors.White);
    }

    private void Pass(EffectKind kind, Vector2 at, string text, Color color)
    {
        if (Shared)
        {
            Cued?.Invoke(new Cue { Picture = new Picture { Kind = (int)kind, X = at.X, Y = at.Y, Text = text, Color = color.ToRgba32() } });
        }
    }

    private void Noise(Sound sound)
    {
        Sounds?.Play(sound);
        if (Shared)
        {
            Cued?.Invoke(new Cue { Sound = (int)sound });
        }
    }

    private void Jolt(float pixels, double seconds)
    {
        player!.Shake(pixels, seconds);
        if (Shared)
        {
            Cued?.Invoke(new Cue { Shake = pixels });
        }
    }

    private void Add(Effect effect)
    {
        // Words stay readable by night, and fire gives its own light.
        if (effect.Kind is EffectKind.Text or EffectKind.Blast)
        {
            effect.Modulate = Undimmed;
        }

        AddChild(effect);
        effect.ResetPhysicsInterpolation();
        effects.Add(effect);
    }

    private void AdvanceCoins(double delta)
    {
        Vector2 collector = player!.Position + new Vector2(0, -24);
        for (int i = coins.Count - 1; i >= 0; i--)
        {
            Coin coin = coins[i];
            coin.Reach = coinReach * Boons.CoinPull;

            // One the hound has its nose to is as good as picked up.
            if (Fetcher is Vector2 nose && coin.Position.DistanceTo(nose) <= fetchReach)
            {
                coin.Reach = float.MaxValue;
            }
            if (coin.Fly(delta, level!.Solid, collector))
            {
                coins.RemoveAt(i);
                coin.QueueFree();
                Sounds?.Play(Sound.Coin);
                CoinsCollected?.Invoke(coin.Value);
            }
        }
    }

    private void AdvanceEffects(double delta)
    {
        foreach (Effect effect in effects.ToList())
        {
            effect.Advance(delta);
            if (effect.IsQueuedForDeletion())
            {
                effects.Remove(effect);
            }
        }
    }
}
