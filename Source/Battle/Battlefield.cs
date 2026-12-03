namespace Markwardt.PixelSidescroller;

/// <summary>
/// Where the player's moves meet the enemies: resolves blows, flies projectiles, lets enemies sense and act, and
/// notices when the player falls. It runs after the player in each physics step.
/// </summary>
internal sealed partial class Battlefield : Node2D
{
    private readonly List<Projectile> projectiles = [];
    private readonly List<Effect> effects = [];
    private readonly List<(Sprite2D Figure, double Age)> echoes = [];
    private readonly double echoSeconds = 0.24;
    private readonly List<Coin> coins = [];
    private readonly int mostCoins = 8;
    private Texture2D? coinSheet;
    private readonly List<(double Wait, Vector2 From, float Drift, float Damage)> raining = [];
    private readonly Dictionary<ProjectileKind, Texture2D> art = new();
    private readonly Dictionary<ProjectileKind, Image> shafts = new();
    private readonly Dictionary<Enemy, double> trampled = new();
    private readonly float saddleHeight = 22;
    private readonly float gallopImpact = 220;
    private readonly float strideSpeed = 170;
    private bool grounded = true;
    private float falling;
    private double stride;
    private Level? level;
    private Player? player;
    private Enemy? doomed;
    private double smoke;
    private double fallen;
    private bool reported;
    private bool heralded;
    private double echoWait;

    /// <summary>Raised once the defeated player has lain long enough to be brought back.</summary>
    public event Action? PlayerFell;

    /// <summary>Raised when the player's move uses the item at hand.</summary>
    public event Action? ItemUsed;

    /// <summary>Raised when an enemy falls.</summary>
    public event Action<Enemy>? EnemyDefeated;

    /// <summary>Gets how many coins are out and not yet picked up.</summary>
    public int Dropped => coins.Sum(coin => coin.Value);

    /// <summary>Raised as coins are picked up, with how many.</summary>
    public event Action<int>? CoinsCollected;

    /// <summary>Gets or sets what forged gear and potions add to the fight.</summary>
    public Boons Boons { get; set; } = Boons.None;

    /// <summary>Gets or sets the enemies' senses.</summary>
    [Inject]
    public IPerception? Perception { get; set; }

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
        => Living.FirstOrDefault(enemy => enemy.Kind == EnemyKind.BarrowKing
            && (enemy.Brain!.Health < enemy.Brain.Stats.Health || enemy.Brain.State is not (EnemyState.Patrol or EnemyState.Suspicious)));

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
    public void Enter(Level level, Player player)
    {
        // What was dropped is the player's, picked up or not.
        foreach (Coin coin in coins)
        {
            CoinsCollected?.Invoke(coin.Value);
            coin.QueueFree();
        }

        coins.Clear();
        this.level = level;
        this.player = player;
        foreach (Node node in projectiles.Cast<Node>().Concat(effects.Where(IsInstanceValid)))
        {
            node.QueueFree();
        }

        foreach ((Sprite2D figure, _) in echoes)
        {
            figure.QueueFree();
        }

        echoes.Clear();
        projectiles.Clear();
        effects.Clear();
        raining.Clear();
        trampled.Clear();
        doomed = null;
        smoke = 0;
        fallen = 0;
        reported = false;
        heralded = false;
        grounded = true;
        falling = 0;
        stride = 0;
        player.CanExecute = false;
        player.Concealed = false;
        level.DrawCover(false);
        foreach (Enemy enemy in level.Enemies)
        {
            enemy.Revive(level);
        }
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (Paused || level is null || player?.Combat is not IPlayerCombat combat || Perception is null)
        {
            return;
        }

        // The instant a blow lands, only the pictures of it move.
        if (player.Frozen)
        {
            AdvanceEffects(delta);
            return;
        }

        Footwork(delta);
        Echo(delta);
        smoke = Math.Max(smoke - delta, 0);
        player.Concealed = Boons.Veiled || (!player.Mounted && (smoke > 0 || (combat.Crouching && level.CoversAt(player.Position))));
        level.DrawCover(combat.Crouching);
        foreach (Enemy enemy in level.Enemies.Where(enemy => !enemy.Started))
        {
            enemy.Revive(level);
        }

        // The enemy being executed is held from the moment the move starts, so it cannot walk out of it.
        doomed = player.Pose.Kind == PoseKind.Execute ? doomed ?? Executable() : null;
        foreach (CombatEvent move in player.TakeEvents())
        {
            Apply(move);
        }

        Trample(delta);
        AdvanceEnemies(combat, delta);
        Rain(delta);
        AdvanceProjectiles(delta);
        AdvanceCoins(delta);
        AdvanceEffects(delta);
        MarkExecution(combat);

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

        float lift = player.Mounted ? saddleHeight : 0;
        Launch(ProjectileKind.Flask, player.Position + new Vector2(8 * Direction(), -32 - lift), new Vector2(220 * Direction(), -110), 600, damage);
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

    /// <summary>Makes every nearby hunter lose track of the player.</summary>
    public void Vanish()
    {
        if (player is null)
        {
            return;
        }

        Show(EffectKind.Smoke, player.Position);
        Sounds?.Play(Sound.Smoke);
        foreach (Enemy enemy in Living.Where(enemy => enemy.Position.DistanceTo(player.Position) < 260))
        {
            enemy.Brain!.Forget();
        }
    }

    /// <summary>Floats a few words up from a spot.</summary>
    /// <param name="feet">Whose feet they rise from above.</param>
    /// <param name="text">The words.</param>
    /// <param name="color">Their color.</param>
    public void Announce(Vector2 feet, string text, Color color) => Say(feet, text, color);

    private float Direction() => player!.FacingRight ? 1 : -1;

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

    // The weight of a blow: an instant's stop, and for the heavier ones a jolt.
    private void Weigh(double stop, float shake = 0)
    {
        player!.Stop(stop);
        if (shake > 0)
        {
            player.Shake(shake, 0.18);
        }
    }

    private void Apply(CombatEvent move)
    {
        Vector2 feet = player!.Position;
        float direction = Direction();

        // From the saddle everything starts higher; arrows rise further, so that they still drop onto a target.
        float lift = player.Mounted ? saddleHeight : 0;
        switch (move.Kind)
        {
            case CombatEventKind.Strike:
                Strike(move with { Damage = move.Damage * Boons.Melee });
                break;
            case CombatEventKind.Arrow:
                Sounds?.Play(Sound.Bow);
                float angle = Mathf.DegToRad(move.Angle);
                Launch(ProjectileKind.Arrow, feet + new Vector2(14 * direction, -31 - (lift * 0.8f)), new Vector2(Mathf.Cos(angle) * direction, -Mathf.Sin(angle)) * move.Speed, 230, move.Damage * Boons.Arrows);
                break;
            case CombatEventKind.Firebolt:
                Sounds?.Play(Sound.Fire);
                Launch(ProjectileKind.Firebolt, feet + new Vector2(24 * direction, -30 - (lift * 0.5f)), new Vector2(move.Speed * direction, 0), 0, move.Damage * Boons.Spells);
                break;
            case CombatEventKind.Stone:
                Sounds?.Play(Sound.Swing);
                float lob = Mathf.DegToRad(move.Angle);
                Launch(ProjectileKind.Stone, feet + new Vector2(8 * direction, -30 - lift), new Vector2(Mathf.Cos(lob) * direction, -Mathf.Sin(lob)) * move.Speed, 600, 0);
                break;
            case CombatEventKind.FrostNova:
                Show(EffectKind.Frost, feet + new Vector2(0, -24));
                Sounds?.Play(Sound.Frost);
                foreach (Enemy enemy in Living.Where(enemy => Math.Abs(enemy.Position.X - feet.X) <= move.Reach && Math.Abs(enemy.Position.Y - feet.Y) <= 60).ToList())
                {
                    Wound(enemy, new Hit(move.Damage * Boons.Spells, HitKind.Frost, feet.X));
                }

                break;
            case CombatEventKind.Lightning:
                Enemy? struck = Ahead(move.Reach, 100);
                Show(EffectKind.Lightning, struck?.Position ?? feet + new Vector2(110 * direction, 0));
                Sounds?.Play(Sound.Lightning);
                player.Shake(2, 0.18);
                if (struck is not null)
                {
                    Wound(struck, new Hit(move.Damage * Boons.Spells, HitKind.Lightning, feet.X));
                }

                break;
            case CombatEventKind.Heal:
                Show(EffectKind.Heal, feet);
                Sounds?.Play(Sound.Heal);
                break;
            case CombatEventKind.Volley:
                Sounds?.Play(Sound.Bow);
                Volley(move with { Damage = move.Damage * Boons.Arrows });
                break;
            case CombatEventKind.Smoke:
                smoke = 3;
                Show(EffectKind.Smoke, feet);
                Sounds?.Play(Sound.Smoke);
                foreach (Enemy enemy in Living.Where(enemy => enemy.Position.DistanceTo(feet) < 220))
                {
                    enemy.Brain!.Forget();
                }

                break;
            case CombatEventKind.Dodge:
                Sounds?.Play(Sound.Dodge);
                Show(EffectKind.Dust, feet);
                break;
            case CombatEventKind.Execute:
                Execute();
                break;
            case CombatEventKind.MountStrike:
                MountStrike(move);
                break;
            case CombatEventKind.UseItem:
                ItemUsed?.Invoke();
                break;
        }
    }

    private void MountStrike(CombatEvent move)
    {
        Vector2 feet = player!.Position;
        Rect2 front = new Rect2(feet.X, feet.Y - 62, (move.Reach + 10) * Direction(), 64).Abs();
        List<Enemy> struck = [.. Living.Where(enemy => enemy.Body.Intersects(front))];
        Sounds?.Play(Sound.HeavySwing);
        foreach (Enemy enemy in struck)
        {
            Wound(enemy, new Hit(move.Damage, move.Hit, feet.X, 18));
        }

        if (struck.Count > 0)
        {
            Sounds?.Play(Sound.HeavyHit);
            Weigh(0.08, 2);
        }

        MakeNoise(feet, 130);
    }

    // Anyone in the way of a galloping mount is ridden down, once per pass.
    private void Trample(double delta)
    {
        foreach (Enemy enemy in trampled.Keys.ToList())
        {
            trampled[enemy] -= delta;
            if (trampled[enemy] <= 0)
            {
                trampled.Remove(enemy);
            }
        }

        if (player?.Mount is not { Mounted: true, Galloping: true } mount || Math.Abs(player.Velocity.X) < gallopImpact)
        {
            return;
        }

        Vector2 feet = player.Position;
        float direction = Math.Sign(player.Velocity.X);
        Rect2 path = new Rect2(feet.X - (10 * direction), feet.Y - 36, 46 * direction, 38).Abs();
        foreach (Enemy enemy in Living.Where(enemy => !trampled.ContainsKey(enemy) && enemy.Body.Intersects(path)).ToList())
        {
            trampled[enemy] = 1;
            Say(enemy.Position + new Vector2(0, -28), "TRAMPLED", new Color(1, 0.75f, 0.4f));
            Wound(enemy, new Hit(mount.Stats.TrampleDamage, mount.Stats.TrampleHit, feet.X, 22));
            Sounds?.Play(Sound.HeavyHit);
            player.Shake(2, 0.18);
        }
    }

    private void Strike(CombatEvent move)
    {
        Vector2 feet = player!.Position;
        float direction = Direction();
        float top = player.Mounted ? 66 : 50;
        Rect2 swing = new Rect2(feet.X - (6 * direction), feet.Y - top, (move.Reach + 6) * direction, top + 2).Abs();
        bool landed = false;
        bool heavy = move.Hit is HitKind.Heavy or HitKind.Finisher;
        Sounds?.Play(heavy ? Sound.HeavySwing : Sound.Swing);

        // A warrior's blow carries the weight of a gallop, and a spear couched like a lance carries most.
        bool charging = player.Mounted && player.Style == PlayStyle.Warrior && Math.Abs(player.Velocity.X) >= gallopImpact;
        bool lance = charging && player.Weapon == Weapon.Spear;
        foreach (Enemy enemy in Living.Where(enemy => enemy.Body.Intersects(swing)).ToList())
        {
            float damage = move.Damage;
            IEnemyBrain brain = enemy.Brain!;
            bool behind = Behind(enemy);
            if (player.Style == PlayStyle.Rogue && brain.Unaware)
            {
                damage *= 4;
                Say(enemy.Position, "SNEAK ATTACK!", new Color(1, 0.45f, 0.45f));
            }
            else if (player.Style == PlayStyle.Rogue && behind)
            {
                damage *= 1.5f;
                Say(enemy.Position, "BACKSTAB", new Color(1, 0.7f, 0.5f));
            }
            else if (brain.Helpless)
            {
                damage *= 1.5f;
            }

            HitKind kind = move.Hit;
            if (charging)
            {
                damage *= lance ? 2.2f : 1.6f;
                kind = lance ? HitKind.Heavy : kind;
                Say(enemy.Position + new Vector2(0, -14), lance ? "LANCE!" : "CHARGE!", new Color(1, 0.8f, 0.3f));
            }

            float knockback = kind switch { HitKind.Heavy => 22, HitKind.Finisher => 14, _ => 5 };
            Wound(enemy, new Hit(damage, kind, feet.X, knockback));
            heavy |= kind == HitKind.Heavy;
            landed = true;
        }

        if (landed)
        {
            Sounds?.Play(heavy ? Sound.HeavyHit : Sound.Hit);
            Weigh(heavy ? 0.09 : 0.05, heavy ? 2 : 0);
        }

        // A blade also knocks arrows out of the air.
        foreach (Projectile arrow in projectiles.Where(p => p.Kind == ProjectileKind.EnemyArrow && swing.HasPoint(p.Position)).ToList())
        {
            Show(EffectKind.Spark, arrow.Position);
            Sounds?.Play(Sound.Block);
            Remove(arrow);
        }

        // Fighting is loud, though a knife much less so.
        if (landed || player.Style == PlayStyle.Warrior)
        {
            MakeNoise(feet, player.Style == PlayStyle.Rogue ? 45 : 130);
        }
    }

    private void Wound(Enemy enemy, Hit hit)
    {
        // Judged by where the player stands, so that nothing sent from safety counts.
        if (enemy.Warded(player!.Position.X))
        {
            Say(enemy.Position + new Vector2(0, 16), "WARDED", new Color(0.45f, 0.95f, 0.82f));
            return;
        }

        bool died = enemy.Take(hit);
        Show(EffectKind.Spark, enemy.Position + new Vector2(0, -28));
        string amount = Mathf.RoundToInt(hit.Damage).ToString(System.Globalization.CultureInfo.InvariantCulture);
        Say(enemy.Position + new Vector2(0, 16), amount, died ? new Color(1, 0.8f, 0.3f) : Colors.White);
        if (died)
        {
            Color scraps = enemy.Kind switch
            {
                EnemyKind.Skeleton => new Color(0.92f, 0.89f, 0.78f),
                EnemyKind.Bat => new Color(0.55f, 0.35f, 0.65f),
                EnemyKind.BarrowKing => new Color(0.95f, 0.75f, 0.3f),
                _ => new Color(0.55f, 0.36f, 0.25f),
            };
            Show(EffectKind.Poof, enemy.Position + new Vector2(0, -20), scraps);
            Sounds?.Play(Sound.EnemyDeath);
            if (enemy.Kind == EnemyKind.BarrowKing)
            {
                Fell(enemy);
            }

            EnemyDefeated?.Invoke(enemy);
        }
    }

    // A boss goes with more of a show than the rest.
    private void Fell(Enemy boss)
    {
        Sounds?.Play(Sound.Victory);
        player!.Shake(5, 0.8);
        Show(EffectKind.Flash, boss.Position);
        foreach (Vector2 offset in new[] { new Vector2(-22, -48), new Vector2(18, -34), new Vector2(0, -60) })
        {
            Show(EffectKind.Poof, boss.Position + offset, new Color(0.4f, 0.9f, 0.8f));
        }
    }

    private void Execute()
    {
        Enemy? target = doomed is not null && doomed.Brain!.Alive ? doomed : Executable();
        if (target is null)
        {
            return;
        }

        float damage = target.Kind switch
        {
            EnemyKind.Brute => target.Brain!.Stats.Health * 0.6f,
            EnemyKind.BarrowKing => target.Brain!.Stats.Health * 0.2f,
            _ => target.Brain!.Health,
        };
        Show(EffectKind.Flash, target.Position);
        Say(target.Position + new Vector2(0, -14), "EXECUTED", new Color(1, 0.3f, 0.3f));
        Wound(target, new Hit(damage, HitKind.Execution, player!.Position.X));
        Sounds?.Play(Sound.HeavyHit);
        Weigh(0.12, 3);
        doomed = null;
    }

    private Enemy? Executable()
        => player!.Mounted ? null : Living
            .Where(enemy => enemy.Kind != EnemyKind.Dummy)
            .Where(enemy => Math.Abs(enemy.Position.X - player!.Position.X) <= 42 && Math.Abs(enemy.Position.Y - player.Position.Y) <= 24)
            .Where(enemy => (enemy.Position.X >= player!.Position.X) == player.FacingRight)
            .Where(Open)
            .MinBy(enemy => Math.Abs(enemy.Position.X - player!.Position.X));

    // Reeling or frozen, or not yet aware and either approached from behind or from concealment.
    private bool Open(Enemy enemy) => enemy.Brain!.Helpless || (enemy.Brain.Unaware && (Behind(enemy) || player!.Concealed));

    private bool Behind(Enemy enemy) => enemy.Brain!.FacingRight == player!.Position.X < enemy.Position.X;

    private void MarkExecution(IPlayerCombat combat)
    {
        Enemy? open = player!.Style == PlayStyle.Rogue && !combat.Busy ? Executable() : null;
        player.CanExecute = open is not null;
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

    private Enemy? Ahead(float reach, float height)
        => Living
            .Where(enemy => (enemy.Position.X - player!.Position.X) * Direction() is float distance && distance >= -8 && distance <= reach)
            .Where(enemy => Math.Abs(enemy.Position.Y - player!.Position.Y) <= height)
            .MinBy(enemy => Math.Abs(enemy.Position.X - player!.Position.X));

    private void Volley(CombatEvent move)
    {
        Enemy? target = Ahead(400, 130);
        Vector2 ground = target?.Position ?? player!.Position + new Vector2(move.Reach * Direction(), 0);
        Show(EffectKind.Target, ground);
        for (int i = 0; i < 14; i++)
        {
            // A fixed scatter, so that a volley covers its ground evenly.
            float x = ((i * 37) % 121) - 60;
            raining.Add((0.45 + (i * 0.06), ground + new Vector2(x - (24 * Direction()), -230 - ((i * 11) % 30)), 52 * Direction(), move.Damage));
        }
    }

    private void Rain(double delta)
    {
        for (int i = raining.Count - 1; i >= 0; i--)
        {
            (double wait, Vector2 from, float drift, float damage) = raining[i];
            wait -= delta;
            if (wait > 0)
            {
                raining[i] = (wait, from, drift, damage);
                continue;
            }

            raining.RemoveAt(i);
            Launch(ProjectileKind.Arrow, from, new Vector2(drift, 480), 300, damage);
        }
    }

    private void Launch(ProjectileKind kind, Vector2 from, Vector2 velocity, float fall, float damage)
    {
        Projectile projectile = new() { Kind = kind, Position = from, Velocity = velocity, Fall = fall, Damage = damage };
        // A flask is drawn as the stone, larger in hue of clay and flame.
        ProjectileKind look = kind == ProjectileKind.Flask ? ProjectileKind.Stone : kind;
        if (kind is ProjectileKind.Arrow or ProjectileKind.EnemyArrow)
        {
            projectile.Shaft = Shaft(look);
        }
        else if (kind != ProjectileKind.Shockwave)
        {
            projectile.AddChild(new Sprite2D { Texture = art.GetValueOrDefault(look), Hframes = kind == ProjectileKind.Firebolt ? 4 : 1, Modulate = kind == ProjectileKind.Flask ? new Color(2, 0.9f, 0.4f) : Colors.White });
        }

        AddChild(projectile);
        projectile.ResetPhysicsInterpolation();
        projectiles.Add(projectile);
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

    private void AdvanceProjectiles(double delta)
    {
        foreach (Projectile projectile in projectiles.ToList())
        {
            Vector2 before = projectile.Position;
            projectile.Fly(delta);

            // Fast shots are tested along their path, so that they cannot pass through anyone between steps.
            for (int i = 1; i <= 3; i++)
            {
                if (Land(projectile, before.Lerp(projectile.Position, i / 3f)))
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

    private bool Land(Projectile projectile, Vector2 point)
    {
        if (projectile.Kind == ProjectileKind.Shockwave)
        {
            return Sweep(projectile, point);
        }

        if (projectile.Kind == ProjectileKind.EnemyArrow)
        {
            if (player!.Combat?.Evading != true && player.Body.HasPoint(point))
            {
                Remove(projectile);
                Harm(new Hit(projectile.Damage, HitKind.Arrow, point.X - Math.Sign(projectile.Velocity.X)), null);
                return true;
            }
        }
        else
        {
            Enemy? target = Living.FirstOrDefault(enemy => enemy.Body.HasPoint(point));
            if (target is not null)
            {
                Impact(projectile, point, target);
                return true;
            }
        }

        if (level!.Solid(point) || point.Y > level.KillHeight)
        {
            Impact(projectile, point, null);
            return true;
        }

        return false;
    }

    private bool Sweep(Projectile wave, Vector2 point)
    {
        if (player!.Combat?.Evading != true && player.Body.Intersects(new Rect2(point.X - 8, point.Y - 14, 16, 13)))
        {
            Remove(wave);
            Harm(new Hit(wave.Damage, HitKind.Heavy, point.X - Math.Sign(wave.Velocity.X)), null);
            return true;
        }

        if (level!.Solid(point + new Vector2(Math.Sign(wave.Velocity.X) * 8, -10)))
        {
            Show(EffectKind.Dust, point);
            Remove(wave);
            return true;
        }

        return false;
    }

    private void Impact(Projectile projectile, Vector2 point, Enemy? target)
    {
        Remove(projectile);
        switch (projectile.Kind)
        {
            case ProjectileKind.Flask:
                Sounds?.Play(Sound.Explosion);
                player!.Shake(3, 0.25);
                Show(EffectKind.Burst, point);
                Show(EffectKind.Burst, point + new Vector2(18, -8));
                Show(EffectKind.Burst, point + new Vector2(-18, -6));
                foreach (Enemy enemy in Living.Where(enemy => enemy.Body.Grow(30).HasPoint(point)).ToList())
                {
                    Wound(enemy, new Hit(projectile.Damage, HitKind.Fire, point.X - Math.Sign(projectile.Velocity.X), 12));
                }

                MakeNoise(point, 170);
                break;
            case ProjectileKind.Stone:
                Sounds?.Play(Sound.ArrowHit);
                Show(EffectKind.Spark, point);
                MakeNoise(point, 170);
                break;
            case ProjectileKind.Firebolt:
                Sounds?.Play(Sound.Explosion);
                Show(EffectKind.Burst, point);
                foreach (Enemy enemy in Living.Where(enemy => enemy == target || enemy.Body.Grow(18).HasPoint(point)).ToList())
                {
                    Wound(enemy, new Hit(projectile.Damage, HitKind.Fire, point.X - Math.Sign(projectile.Velocity.X), 6));
                }

                break;
            default:
                Sounds?.Play(Sound.ArrowHit);
                if (target is not null)
                {
                    float damage = projectile.Damage * (target.Brain!.Unaware ? 1.5f : 1);
                    Wound(target, new Hit(damage, HitKind.Arrow, point.X - Math.Sign(projectile.Velocity.X), 4));
                }

                break;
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

    private void AdvanceEnemies(IPlayerCombat combat, double delta)
    {
        // A mount is never inconspicuous.
        Stance stance = player!.Mounted ? (player.Mount!.Galloping ? Stance.Sprinting : Stance.Walking)
            : combat.Crouching ? Stance.Crouching
            : combat.Sprinting ? Stance.Sprinting
            : Math.Abs(player!.Velocity.X) > 20 || combat.Busy ? Stance.Walking
            : Stance.Still;

        foreach (Enemy enemy in Foes.ToList())
        {
            if (enemy == doomed)
            {
                continue;
            }

            IEnemyBrain brain = enemy.Brain!;
            Vector2 offset = player!.Position - enemy.Position;
            float notice = Perception!.Notice(offset, brain.FacingRight, brain.Stats.Sight, stance, player.Concealed || combat.Defeated, brain.State == EnemyState.Alert);
            EnemyStep step = enemy.Advance(new EnemyView(player.Position.X, offset.Y, notice, !combat.Defeated), delta);

            // The mount's bulk can be reached from further off.
            float bulk = player.Mounted ? 24 : 10;
            bool heavy = enemy.Kind is EnemyKind.Brute or EnemyKind.BarrowKing;
            if (step.Strikes)
            {
                Sounds?.Play(brain.Stats.Flies ? Sound.Screech : heavy ? Sound.HeavySwing : Sound.Swing);
            }

            // A diving flyer bites whatever it passes through, whichever way it is by then facing.
            if (step.Strikes && Math.Abs(player.Position.X - enemy.Position.X) <= brain.Stats.Range + bulk
                && (brain.Stats.Flies || (player.Position.X >= enemy.Position.X) == step.FacingRight) && Math.Abs(offset.Y) < 40)
            {
                Harm(new Hit(brain.Stats.Damage, heavy ? HitKind.Heavy : HitKind.Light, enemy.Position.X), brain);
            }

            if (step.Slams)
            {
                Slam(enemy, step.FacingRight);
            }

            if (step.Calls)
            {
                Call(enemy);
            }

            if (step.Shoots)
            {
                Shoot(enemy, step.FacingRight);
            }
        }

        if (!heralded && Boss is Enemy boss)
        {
            heralded = true;
            Sounds?.Play(Sound.Roar);
            Say(boss.Position + new Vector2(0, -30), "THE BARROW KING", new Color(1, 0.8f, 0.3f));
        }
    }

    private void Slam(Enemy enemy, bool facingRight)
    {
        float direction = facingRight ? 1 : -1;
        Sounds?.Play(Sound.Slam);
        player!.Shake(3, 0.25);
        Show(EffectKind.Dust, enemy.Position + new Vector2(30 * direction, 0));
        Wave(enemy, direction);

        // Enraged, the blow sends a wave behind as well.
        if (enemy.Brain!.Enraged)
        {
            Wave(enemy, -direction);
        }
    }

    private void Wave(Enemy enemy, float direction)
        => Launch(ProjectileKind.Shockwave, enemy.Position + new Vector2(30 * direction, 0), new Vector2(170 * direction, 0), 0, enemy.Brain!.Stats.Damage * 0.75f);

    private void Call(Enemy caller)
    {
        Sounds?.Play(Sound.Roar);
        player!.Shake(2, 0.4);
        Say(caller.Position + new Vector2(0, -30), "RISE, MY BROOD!", new Color(0.5f, 1, 0.9f));
        foreach (Enemy sleeper in level!.Enemies.Where(enemy => enemy.Sleeping).ToList())
        {
            sleeper.Wake(player.Position.X);
            Show(EffectKind.Poof, sleeper.Position + new Vector2(0, -16), new Color(0.4f, 0.9f, 0.8f));
        }
    }

    private void Shoot(Enemy enemy, bool facingRight)
    {
        Vector2 from = enemy.Position + new Vector2(facingRight ? 14 : -14, -32);
        Vector2 offset = player!.Position + new Vector2(0, player.Mounted ? -46 : -26) - from;
        float speed = 300;
        float fall = 160;
        float time = Math.Max(Math.Abs(offset.X) / speed, 0.05f);
        Sounds?.Play(Sound.Bow);
        Launch(ProjectileKind.EnemyArrow, from, new Vector2(facingRight ? speed : -speed, (offset.Y / time) - (fall * time / 2)), fall, enemy.Brain!.Stats.Damage);
    }

    private void Harm(Hit hit, IEnemyBrain? attacker)
    {
        bool facing = hit.FromX >= player!.Position.X == player.FacingRight;
        Vector2 at = player.Position + new Vector2(0, -30);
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
            Say(player.Position, "DODGED", new Color(0.6f, 0.85f, 1));
        }

        switch (outcome)
        {
            case HitOutcome.Parried:
                attacker?.Stagger(1.4);
                Sounds?.Play(Sound.Parry);
                Weigh(0.1, 1);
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
                Weigh(0.06, 3);
                Say(player.Position, "GUARD BROKEN", new Color(1, 0.5f, 0.3f));
                player.Shove(hit.FromX >= player.Position.X ? -160 : 160);
                break;
            case HitOutcome.Hurt:
            case HitOutcome.Died:
                Sounds?.Play(outcome == HitOutcome.Died ? Sound.Defeat : Sound.Hurt);
                Weigh(0.06, 3);
                Show(EffectKind.Spark, at, new Color(1, 0.3f, 0.3f));
                player.Shove(hit.FromX >= player.Position.X ? -150 : 150);
                break;
        }
    }

    private void Unseat(Hit hit, HitOutcome outcome)
    {
        if (outcome is not (HitOutcome.Hurt or HitOutcome.GuardBroken or HitOutcome.Died))
        {
            return;
        }

        IMount mount = player!.Mount!;
        bool bolted = mount.Take(hit.Damage * 0.5f * Boons.MountTaken);
        bool thrown = bolted || outcome != HitOutcome.Hurt || (hit.Kind == HitKind.Heavy && !mount.Stats.Steadfast);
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

    private void Say(Vector2 feet, string text, Color color) => Add(new Effect { Kind = EffectKind.Text, Position = feet + new Vector2(0, -60), Text = text, Color = color });

    private void Show(EffectKind kind, Vector2 at, Color? color = null) => Add(new Effect { Kind = kind, Position = at, Color = color ?? Colors.White });

    private void Add(Effect effect)
    {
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
