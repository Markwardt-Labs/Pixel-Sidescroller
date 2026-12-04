namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Fights in the real Wilds scene with scripted input.</summary>
internal sealed class BattlefieldTests(Node testScene) : TestClass(testScene)
{
    private readonly HashSet<string> down = [];
    private readonly HashSet<string> tapped = [];
    private Level level = null!;
    private Player player = null!;
    private Battlefield field = null!;
    private Vitals vitals = null!;
    private float move;
    private int falls;
    private Mount mount = null!;

    /// <summary>Loads the Wilds with the player's input under the test's control.</summary>
    [Setup]
    public async Task Load()
    {
        down.Clear();
        tapped.Clear();
        move = 0;
        falls = 0;
        vitals = new Vitals();
        level = GD.Load<PackedScene>("res://Scenes/Wilds.tscn").Instantiate<Level>();
        foreach (Enemy enemy in level.Enemies)
        {
            enemy.Brain = new EnemyBrain();
        }

        player = GD.Load<PackedScene>("res://Scenes/Player.tscn").Instantiate<Player>();
        Mock<IInputAxis> axis = new Mock<IInputAxis>();
        axis.Setup(a => a.Value).Returns(() => move);
        player.Move = axis.Object;
        player.Jump = Input("jump");
        player.Attack = Input("attack");
        player.Secondary = Input("secondary");
        player.Special = Input("special");
        player.Extra = Input("extra");
        player.Sprint = Input("sprint");
        player.Crouch = Input("crouch");
        player.AimUp = Input("up");
        player.Motor = new PlayerMotor(new PlayerSettings());
        player.Animator = new PlayerAnimator();
        player.Combat = new PlayerCombat(vitals);
        mount = new Mount();
        player.Mount = mount;
        player.MountAnimator = new MountAnimator();
        player.MountAttack = Input("mount_attack");
        field = new Battlefield { Perception = new Perception() };
        field.PlayerFell += () => falls++;
        TestScene.AddChild(level);
        TestScene.AddChild(player);
        TestScene.AddChild(field);
        field.Enter(level, player);
        player.Respawn(level.GetNode<Marker2D>("Checkpoints/Entry").Position);
        await Frames(20);
    }

    /// <summary>Removes the scene.</summary>
    [Cleanup]
    public void Unload()
    {
        field.Free();
        player.Free();
        level.Free();
    }

    /// <summary>Every enemy starts at its post on ground it can walk, and bushes and grass give cover.</summary>
    [Test]
    public async Task PlacesEnemiesOnGroundAndKeepsThemThere()
    {
        List<Enemy> enemies = [.. level.Enemies];
        enemies.Count.ShouldBe(18);
        await Frames(240);

        foreach (Enemy enemy in enemies.Where(enemy => !enemy.Nocturnal))
        {
            (float minimum, float maximum) = level.GroundSpan(enemy.Position);
            maximum.ShouldBeGreaterThan(minimum, enemy.Name);
            enemy.Position.X.ShouldBeInRange(minimum, maximum, enemy.Name);
            TileMapLayer terrain = level.GetNode<TileMapLayer>("Terrain");
            terrain.GetCellSourceId(terrain.LocalToMap(enemy.Position + new Vector2(0, 8))).ShouldBeGreaterThanOrEqualTo(0, enemy.Name);
        }

        Sprite2D grass = level.GetNode<Node>("Cover").GetChildren().Cast<Sprite2D>().First();
        level.CoversAt(grass.Position).ShouldBeTrue();
        level.CoversAt(grass.Position + new Vector2(200, 0)).ShouldBeFalse();
        level.Solid(new Vector2(100, 100)).ShouldBeFalse();
        level.Solid(new Vector2(100, 380)).ShouldBeTrue();
    }

    /// <summary>A warrior's blows wound the enemy in front.</summary>
    [Test]
    public async Task WoundsWithASword()
    {
        Enemy target = First();
        await Approach(target, -30, right: true);
        for (int i = 0; i < 3; i++)
        {
            await Tap("attack", 22);
        }

        target.Brain!.Health.ShouldBeLessThan(target.Brain.Stats.Health - 20);
    }

    /// <summary>Stabbing the unaware is a sneak attack worth several stabs.</summary>
    [Test]
    public async Task SneakAttacksTheUnaware()
    {
        Enemy target = First();
        player.Style = PlayStyle.Rogue;
        down.Add("crouch");
        await Approach(target, 26, right: false);

        await Tap("attack", 20);

        target.Brain!.Health.ShouldBe(target.Brain.Stats.Health - 36);
    }

    /// <summary>From behind an unaware enemy the rogue is offered an execution, which kills.</summary>
    [Test]
    public async Task ExecutesFromBehind()
    {
        Enemy target = First();
        player.Style = PlayStyle.Rogue;
        down.Add("crouch");
        await Approach(target, 30, right: false);
        player.CanExecute.ShouldBeTrue();
        target.Marked.ShouldBeTrue();
        down.Clear();

        await Tap("special", 70);

        target.Brain!.Alive.ShouldBeFalse();
        player.CanExecute.ShouldBeFalse();
    }

    /// <summary>Face to face there is no execution and no backstab.</summary>
    [Test]
    public async Task OffersNoExecutionFromTheFront()
    {
        Enemy target = First();
        player.Style = PlayStyle.Rogue;
        down.Add("crouch");

        await Approach(target, -34, right: true);

        player.CanExecute.ShouldBeFalse();
    }

    /// <summary>Skeletons walk up and hit an idle player; a player who blocks loses far less.</summary>
    [Test]
    public async Task IsAttackedAndCanBlock()
    {
        Enemy target = First();
        await Approach(target, -60, right: true);
        await Frames(150);
        float hurt = vitals.Max - vitals.Health;
        hurt.ShouldBeGreaterThan(0);

        vitals.Restore();
        player.Combat!.Reset();
        field.Enter(level, player);
        await Approach(target, -40, right: true);
        down.Add("secondary");
        await Frames(150);

        (vitals.Max - vitals.Health).ShouldBeLessThan(hurt);
    }

    /// <summary>Crouching in tall grass goes unnoticed where standing would not.</summary>
    [Test]
    public async Task HidesInTallGrass()
    {
        Enemy target = First();
        Sprite2D grass = level.GetNode<Node>("Cover").GetChildren().Cast<Sprite2D>().First();
        player.Style = PlayStyle.Rogue;
        down.Add("crouch");
        player.Respawn(new Vector2(grass.Position.X, target.Position.Y));
        await Frames(180);

        player.Concealed.ShouldBeTrue();
        target.Brain!.Unaware.ShouldBeTrue();
        level.GetNode<Node2D>("Cover").ZIndex.ShouldBeGreaterThan(player.ZIndex);
        down.Clear();
        player.Respawn(new Vector2(target.Position.X - 70, target.Position.Y));
        await Frames(90);
        level.GetNode<Node2D>("Cover").ZIndex.ShouldBe(0);
        target.Brain.Unaware.ShouldBeFalse();
    }

    /// <summary>Smoke makes hunters lose the player.</summary>
    [Test]
    public async Task VanishesInSmoke()
    {
        Enemy target = First();
        player.Style = PlayStyle.Rogue;
        await Approach(target, -90, right: true);
        await Frames(60);
        target.Brain!.Unaware.ShouldBeFalse();

        await Tap("extra", 30);

        player.Concealed.ShouldBeTrue();
        target.Brain.Unaware.ShouldBeTrue();
    }

    /// <summary>A thrown stone draws an enemy toward where it lands.</summary>
    [Test]
    public async Task LuresWithAStone()
    {
        Enemy target = First();
        player.Style = PlayStyle.Rogue;
        down.Add("crouch");
        await Approach(target, 150, right: false);

        await Tap("secondary", 70);

        target.Brain!.State.ShouldBe(EnemyState.Suspicious);
    }

    /// <summary>Fire bolts and lightning strike at a distance, and frost freezes what is near.</summary>
    [Test]
    public async Task HurtsWithMagic()
    {
        Enemy target = First();
        player.Style = PlayStyle.Mage;
        await Approach(target, -110, right: true);
        await Tap("attack", 40);
        float afterFire = target.Brain!.Health;
        afterFire.ShouldBeLessThan(target.Brain.Stats.Health);

        await Tap("special", 45);
        target.Brain.Health.ShouldBeLessThan(afterFire);

        field.Enter(level, player);
        player.Respawn(target.Position + new Vector2(-60, 0));
        await Frames(10);
        await Tap("secondary", 30);
        target.Brain.State.ShouldBe(EnemyState.Frozen);
    }

    /// <summary>A drawn arrow flies across the distance and lands.</summary>
    [Test]
    public async Task ShootsFromAfar()
    {
        Enemy target = First();
        player.Style = PlayStyle.Ranger;
        await Approach(target, -150, right: true);
        down.Add("attack");
        tapped.Add("attack");
        await Frames(2);
        tapped.Clear();
        await Frames(55);
        down.Clear();
        await Frames(45);

        target.Brain!.Health.ShouldBeLessThan(target.Brain.Stats.Health);
    }

    /// <summary>A volley rains on the enemy ahead.</summary>
    [Test]
    public async Task RainsAVolley()
    {
        Enemy target = First();
        player.Style = PlayStyle.Ranger;
        await Approach(target, -200, right: true);

        await Tap("special", 150);

        target.Brain!.Health.ShouldBeLessThan(target.Brain.Stats.Health - 15);
    }

    /// <summary>A bandit's arrows reach the player.</summary>
    [Test]
    public async Task IsShotByBandits()
    {
        Enemy bandit = level.Enemies.First(enemy => enemy.Kind == EnemyKind.Bandit);
        player.Respawn(bandit.Position + new Vector2(-150, 0));

        await Frames(240);

        vitals.Health.ShouldBeLessThan(vitals.Max);
    }

    /// <summary>A defeated player is reported once, and entering again revives the enemies.</summary>
    [Test]
    public async Task ReportsDefeatAndRevives()
    {
        Enemy target = First();
        target.Take(new Hit(1000, HitKind.Light, 0));
        vitals.Damage(99);
        player.Combat!.Receive(new Hit(50, HitKind.Light, 0), true);

        await Frames(150);

        falls.ShouldBe(1);
        field.Enter(level, player);
        target.Brain!.Alive.ShouldBeTrue();
    }

    /// <summary>A blow that lands is heard, stops everything for an instant, and a death leaves a puff.</summary>
    [Test]
    public async Task GivesBlowsWeight()
    {
        List<Sound> heard = [];
        Sounds sounds = new();
        sounds.Played += heard.Add;
        field.Sounds = sounds;
        Enemy target = First();
        await Approach(target, -30, right: true);
        target.Take(new Hit(target.Brain!.Health - 1, HitKind.Light, 0));
        heard.Clear();

        tapped.Add("attack");
        bool froze = false;
        for (int i = 0; i < 30; i++)
        {
            await Frames(1);
            tapped.Clear();
            froze |= player.Frozen;
        }

        froze.ShouldBeTrue();
        heard.ShouldContain(Sound.Swing);
        heard.ShouldContain(Sound.Hit);
        heard.ShouldContain(Sound.EnemyDeath);
        field.GetChildren().OfType<Effect>().ShouldContain(effect => effect.Kind == EffectKind.Poof);
    }

    /// <summary>Jumping and coming down are heard and kick up dust.</summary>
    [Test]
    public async Task KicksUpDust()
    {
        List<Sound> heard = [];
        Sounds sounds = new();
        sounds.Played += heard.Add;
        field.Sounds = sounds;

        down.Add("jump");
        tapped.Add("jump");
        HashSet<Effect> dust = [];
        for (int i = 0; i < 80; i++)
        {
            await Frames(1);
            tapped.Clear();
            if (i == 20)
            {
                down.Clear();
            }

            dust.UnionWith(field.GetChildren().OfType<Effect>().Where(effect => effect.Kind == EffectKind.Dust));
        }

        heard.ShouldBe([Sound.Jump, Sound.Land]);
        dust.Count.ShouldBe(2);
    }

    /// <summary>Spells, arrows and smoke each have their own sound.</summary>
    [Test]
    public async Task SoundsEachMove()
    {
        List<Sound> heard = [];
        Sounds sounds = new();
        sounds.Played += heard.Add;
        field.Sounds = sounds;
        player.Style = PlayStyle.Mage;
        foreach (string key in new[] { "attack", "secondary", "special", "extra" })
        {
            vitals.Restore();
            await Tap(key, 60);
        }

        heard.ShouldContain(Sound.Fire);
        heard.ShouldContain(Sound.Frost);
        heard.ShouldContain(Sound.Lightning);
        heard.ShouldContain(Sound.Heal);
        field.Vanish();
        heard.ShouldContain(Sound.Smoke);
    }

    /// <summary>Nothing moves while the fight is paused.</summary>
    [Test]
    public async Task StandsStillWhenPaused()
    {
        Enemy target = First();
        field.Paused = true;
        float before = target.Position.X;

        await Frames(60);

        target.Position.X.ShouldBe(before);
    }

    /// <summary>The mount's own attack wounds what is in front of it.</summary>
    [Test]
    public async Task AttacksWithTheMount()
    {
        Enemy target = First();
        await Saddle(MountKind.Horse, target, -52);

        await Tap("mount_attack", 45);

        target.Brain!.Health.ShouldBeLessThanOrEqualTo(target.Brain.Stats.Health - 22);
    }

    /// <summary>A saddle swing reaches an enemy on the ground.</summary>
    [Test]
    public async Task StrikesDownFromTheSaddle()
    {
        Enemy target = First();
        await Saddle(MountKind.Horse, target, -44);

        await Tap("attack", 24);

        target.Brain!.Health.ShouldBeLessThanOrEqualTo(target.Brain.Stats.Health - 11);
    }

    /// <summary>Galloping through an enemy rides them down once.</summary>
    [Test]
    public async Task TramplesAtTheGallop()
    {
        Enemy target = First();
        await Saddle(MountKind.Boar, target, -150);
        down.Add("sprint");
        move = 1;

        await Frames(60);

        player.Position.X.ShouldBeGreaterThan(target.Position.X);
        target.Brain!.Health.ShouldBe(target.Brain.Stats.Health - mount.Stats.TrampleDamage);
    }

    /// <summary>A blow struck at the gallop hits far harder, and a spear hardest of all.</summary>
    [Test]
    public async Task ChargesWithALance()
    {
        Enemy target = First();
        player.Weapon = Weapon.Spear;
        await Saddle(MountKind.Horse, target, -190);
        down.Add("sprint");
        move = 1;
        for (int i = 0; i < 90 && player.Position.X < target.Position.X - 74; i++)
        {
            await Frames(1);
        }

        await Tap("attack", 30);

        // A standing spear thrust does about 10; the couched charge does more than twice that, on top of any trample.
        target.Brain!.Health.ShouldBeLessThan(target.Brain.Stats.Health - 20);
    }

    /// <summary>A halberd is couched as a spear is.</summary>
    [Test]
    public async Task ChargesWithAHalberd()
    {
        Enemy target = First();
        player.Weapon = Weapon.Halberd;
        await Saddle(MountKind.Horse, target, -190);
        down.Add("sprint");
        move = 1;
        for (int i = 0; i < 90 && player.Position.X < target.Position.X - 82; i++)
        {
            await Frames(1);
        }

        await Tap("attack", 30);

        target.Brain!.Health.ShouldBeLessThan(target.Brain.Stats.Health - 20);
    }

    /// <summary>Arrows and fire bolts loosed from the saddle still strike enemies on the ground.</summary>
    [Test]
    public async Task ShootsFromTheSaddle()
    {
        Enemy target = First();
        player.Style = PlayStyle.Mage;
        await Saddle(MountKind.Horse, target, -110);
        await Tap("attack", 40);
        float afterFire = target.Brain!.Health;
        afterFire.ShouldBeLessThan(target.Brain.Stats.Health);

        field.Enter(level, player);
        player.Style = PlayStyle.Ranger;
        await Approach(target, -120, right: true);
        down.Add("attack");
        tapped.Add("attack");
        await Frames(2);
        tapped.Clear();
        await Frames(55);
        down.Clear();
        await Frames(40);

        target.Brain.Health.ShouldBeLessThan(target.Brain.Stats.Health);
    }

    /// <summary>An arrow leaves the bow along the line it points, straight up or back from the saddle alike.</summary>
    [Test]
    public void LoosesAlongTheAim()
    {
        Vector2 feet = player.Position + new Vector2(0, -60);

        (Vector2 From, Vector2 Way) Loose(float angle, bool mounted = false)
        {
            Fighter archer = new() { Id = 2, Position = feet, FacingRight = true, Mounted = mounted, Seat = mounted ? new Vector2(-3, -16) : Vector2.Zero };
            List<Projectile> before = [.. field.GetChildren().OfType<Projectile>()];
            field.Perform(archer, new Deed { Move = new Move { Kind = (int)CombatEventKind.Arrow, Angle = angle, Speed = 300, Hit = (int)HitKind.Arrow } });
            Projectile arrow = field.GetChildren().OfType<Projectile>().Except(before).Single();
            return (arrow.Position - feet, arrow.Velocity.Normalized());
        }

        (Vector2 level, Vector2 ahead) = Loose(0);
        (level, ahead).ShouldBe((new Vector2(15, -32), Vector2.Right));
        (Vector2 above, Vector2 up) = Loose(90);
        above.DistanceTo(new Vector2(-3, -50)).ShouldBeLessThan(0.01f);
        up.DistanceTo(Vector2.Up).ShouldBeLessThan(0.01f);
        (Vector2 behind, Vector2 back) = Loose(180, mounted: true);
        behind.DistanceTo(new Vector2(-24, -52)).ShouldBeLessThan(0.01f);
        back.DistanceTo(Vector2.Left).ShouldBeLessThan(0.01f);
    }

    /// <summary>The mount takes half of each blow, and a heavy one throws the rider from all but a boar.</summary>
    [Test]
    public async Task SharesBlowsAndCanBeUnseated()
    {
        Enemy brute = level.Enemies.First(enemy => enemy.Kind == EnemyKind.Brute);
        await Saddle(MountKind.Horse, brute, -50);
        for (int i = 0; i < 200 && mount.Mounted; i++)
        {
            await Frames(1);
        }

        mount.Mounted.ShouldBeFalse();
        mount.Health.ShouldBe(mount.Stats.Health - 15, 0.5);
        vitals.Health.ShouldBe(vitals.Max - 15);
        player.GetNode<Sprite2D>("Mount").Visible.ShouldBeFalse();

        vitals.Restore();
        player.Combat!.Reset();
        field.Enter(level, player);
        await Saddle(MountKind.Boar, brute, -50);
        await Frames(100);

        mount.Mounted.ShouldBeTrue();
        mount.Health.ShouldBeLessThan(mount.Stats.Health);
    }

    /// <summary>With a Sure Seat even a brute does not throw the rider from a horse.</summary>
    [Test]
    public async Task KeepsASureSeat()
    {
        Enemy brute = level.Enemies.First(enemy => enemy.Kind == EnemyKind.Brute);
        field.Boons = new Boons { Traits = TraitSet.Of(Trait.SureSeat) };
        await Saddle(MountKind.Horse, brute, -50);
        for (int i = 0; i < 200 && mount.Health >= mount.Stats.Health; i++)
        {
            await Frames(1);
        }

        mount.Health.ShouldBeLessThan(mount.Stats.Health);
        mount.Mounted.ShouldBeTrue();
    }

    /// <summary>A Last Stand is called out, and the player fights on.</summary>
    [Test]
    public async Task CallsOutALastStand()
    {
        player.Traits = TraitSet.Of(Trait.LastStand);
        List<Sound> heard = [];
        Sounds sounds = new();
        sounds.Played += heard.Add;
        field.Sounds = sounds;
        await Frames(2);

        field.Suffer(new Blow { Damage = 500, Hit = (int)HitKind.Light, FromX = player.Position.X - 20, Attacker = -1 });
        await Frames(90);

        heard.ShouldContain(Sound.Parry);
        vitals.Health.ShouldBe(25);
        falls.ShouldBe(0);
    }

    /// <summary>A mount worn out by blows bolts from under its rider.</summary>
    [Test]
    public async Task LosesAMountThatBolts()
    {
        Enemy target = First();
        await Saddle(MountKind.Horse, target, -40);
        mount.Take(88);

        await Frames(150);

        mount.Mounted.ShouldBeFalse();
        mount.Away.ShouldBeGreaterThan(0);
    }

    /// <summary>There is no execution from horseback, and a mounted player is a bigger target.</summary>
    [Test]
    public async Task OffersNoExecutionFromTheSaddle()
    {
        Enemy target = First();
        player.Style = PlayStyle.Rogue;
        await Saddle(MountKind.Wolf, target, 30);
        player.Motor!.Face(false);
        await Frames(5);

        player.CanExecute.ShouldBeFalse();
        player.Body.Size.ShouldBe(new Vector2(40, 66));
        player.GetNode<Sprite2D>("Mount").Visible.ShouldBeTrue();
        player.GetNode<Sprite2D>("Sprite").Offset.Y.ShouldBeLessThan(-PlayerSheet.Feet.Y);
    }

    /// <summary>Boons raise what is dealt and lower what is taken.</summary>
    [Test]
    public async Task AppliesBoons()
    {
        Enemy target = First();
        field.Boons = new Boons { Melee = 2, Taken = 0.5f };
        await Approach(target, -30, right: true);

        await Tap("attack", 24);

        target.Brain!.Health.ShouldBe(target.Brain.Stats.Health - 22);
        await Frames(200);
        float lost = vitals.Max - vitals.Health;
        (lost % (target.Brain.Stats.Damage / 2)).ShouldBe(0);
    }

    /// <summary>A thrown flask bursts on the enemy ahead, and a defeat is reported once.</summary>
    [Test]
    public async Task ThrowsFireAndReportsTheFallen()
    {
        Enemy target = First();
        List<Enemy> fallen = [];
        field.EnemyDefeated += fallen.Add;
        await Approach(target, -90, right: true);

        field.ThrowFlask(40);
        await Frames(40);
        target.Brain!.Health.ShouldBe(target.Brain.Stats.Health - 40);

        field.ThrowFlask(40);
        await Frames(40);
        target.Brain.Alive.ShouldBeFalse();
        fallen.ShouldBe([target]);
    }

    /// <summary>A veil hides even a standing player, and vanishing makes hunters give up.</summary>
    [Test]
    public async Task HidesBehindAVeil()
    {
        Enemy target = First();
        await Approach(target, -90, right: true);
        await Frames(80);
        target.Brain!.Unaware.ShouldBeFalse();

        field.Boons = new Boons { Veiled = true };
        field.Vanish();
        await Frames(30);

        player.Concealed.ShouldBeTrue();
        target.Brain.Unaware.ShouldBeTrue();
    }

    /// <summary>Another player's blow is carried out here, and they are told how it felt.</summary>
    [Test]
    public void CarriesOutAnotherPlayersBlow()
    {
        Enemy target = First();
        List<int> weighed = [];
        List<Cue> cues = [];
        field.Weighed += (actor, _) => weighed.Add(actor);
        field.Cued += cues.Add;
        field.Shared = true;
        Fighter other = Beside(target, -24);

        field.Perform(other, Struck(20));

        target.Brain!.Health.ShouldBeLessThan(target.Brain.Stats.Health);
        weighed.ShouldContain(2);
        cues.ShouldContain(cue => cue.WhatCase == Cue.WhatOneofCase.Sound);
        float health = target.Brain.Health;
        field.Perform(other, new Deed { Move = new Move { Kind = 999 } });
        field.Perform(other, new Deed { Move = new Move { Kind = (int)CombatEventKind.UseItem } });
        target.Brain.Health.ShouldBe(health);
    }

    /// <summary>Enemies hunt whoever they notice, and their blows on another player are passed on.</summary>
    [Test]
    public async Task HuntsAnotherPlayer()
    {
        Enemy target = First();
        List<(int Victim, Blow Blow)> struck = [];
        field.Struck += (victim, blow) => struck.Add((victim, blow));
        field.Shared = true;
        field.Others = [Beside(target, -40)];

        await Frames(200);

        struck.ShouldNotBeEmpty();
        (struck[0].Victim, struck[0].Blow.Attacker).ShouldBe((2, field.IndexOf(target)));
        vitals.Health.ShouldBe(vitals.Max);
    }

    /// <summary>A mirrored level only shows what it is told, and asks for the local player's moves.</summary>
    [Test]
    public async Task MirrorsWhatTheSimulatorReports()
    {
        Enemy target = First();
        List<Deed> asked = [];
        field.Asked += asked.Add;
        field.Shared = true;
        field.Mirrored = true;
        Vector2 before = target.Position;
        await Approach(target, -30, right: true);
        await Tap("attack", 75);
        field.ThrowFlask(12);
        field.Vanish();

        target.Position.ShouldBe(before);
        target.Brain!.Health.ShouldBe(target.Brain.Stats.Health);
        asked.Select(deed => deed.WhatCase).Distinct().ShouldBe([Deed.WhatOneofCase.Move, Deed.WhatOneofCase.Flask, Deed.WhatOneofCase.Vanish]);

        WorldUpdate world = field.Capture();
        EnemyUpdate update = world.Enemies.First(enemy => enemy.Index == field.IndexOf(target));
        update.X = before.X + 20;
        update.Health = 9;
        update.State = (int)EnemyState.Alert;
        world.Projectiles.Add(new ProjectileUpdate { Id = 5, Kind = (int)ProjectileKind.Stone, X = 100, Y = 100 });
        field.Reflect(world);

        (target.Position.X, target.Brain.Health, target.Brain.State).ShouldBe((before.X + 20, 9, EnemyState.Alert));
        field.GetChildren().OfType<Projectile>().Count().ShouldBe(1);
        world.Projectiles.Clear();
        field.Reflect(world);
        await Frames(2);
        field.GetChildren().OfType<Projectile>().ShouldBeEmpty();

        field.Mirrored = false;
        await Frames(60);
        target.Position.X.ShouldNotBe(before.X + 20);
        target.Brain.Health.ShouldBe(9);
    }

    /// <summary>A blow passed on from elsewhere lands on the local player, unless they are out of the fight.</summary>
    [Test]
    public async Task TakesABlowFromTheSimulator()
    {
        Blow blow = new() { Damage = 10, Hit = (int)HitKind.Light, FromX = player.Position.X - 20, Attacker = -1 };
        field.Away = true;
        field.Suffer(blow);
        vitals.Health.ShouldBe(vitals.Max);

        field.Away = false;
        field.Suffer(blow);

        vitals.Health.ShouldBe(vitals.Max - 10);
        await Frames(30);
        field.Feel(new Feedback { Stop = 0.1f });
        await Frames(1);
        player.Frozen.ShouldBeTrue();
    }

    /// <summary>A share of another's kill, and what they heard, arrive here too.</summary>
    [Test]
    public void RewardsAndReplays()
    {
        List<Enemy> fallen = [];
        List<Sound> heard = [];
        Sounds sounds = new();
        sounds.Played += heard.Add;
        field.Sounds = sounds;
        field.EnemyDefeated += fallen.Add;

        field.Reward(field.IndexOf(First()));
        field.Reward(500);
        field.Replay(new Cue { Sound = (int)Sound.Hit });
        field.Replay(new Cue { Picture = new Picture { Kind = (int)EffectKind.Spark, X = 10, Y = 10 } });
        field.Replay(new Cue { Shake = 3 });

        fallen.ShouldBe([First()]);
        heard.ShouldBe([Sound.Hit]);
        field.GetChildren().OfType<Effect>().ShouldContain(effect => effect.Kind == EffectKind.Spark);
    }

    /// <summary>Starting over among others who are still fighting leaves the enemies as they are.</summary>
    [Test]
    public void KeepsTheFightForOthers()
    {
        Enemy target = First();
        target.Take(new Hit(5, HitKind.Light, 0));
        float health = target.Brain!.Health;

        field.Enter(level, player, true);
        target.Brain.Health.ShouldBe(health);

        field.Enter(level, player);
        target.Brain.Health.ShouldBe(target.Brain.Stats.Health);
    }

    private Fighter Beside(Enemy target, float offset)
    {
        Vector2 at = target.Position + new Vector2(offset, 0);
        return new Fighter { Id = 2, Position = at, FacingRight = offset < 0, Stance = Stance.Walking, Body = new Rect2(at.X - 7, at.Y - 42, 14, 42) };
    }

    private Deed Struck(float damage)
        => new() { Move = new Move { Kind = (int)CombatEventKind.Strike, Damage = damage, Reach = 40, Hit = (int)HitKind.Light } };

    /// <summary>Only an enemy close by that has noticed the player for certain keeps them from setting out.</summary>
    [Test]
    public async Task KnowsWhenSomeoneIsHunted()
    {
        Enemy target = First();
        field.Hunted(player.Position).ShouldBeFalse();

        await Approach(target, -30, right: true);
        await Tap("attack", 22);
        await Frames(40);

        target.Brain!.Unaware.ShouldBeFalse();
        field.Hunted(player.Position).ShouldBeTrue();
        field.Hunted(player.Position + new Vector2(2000, 0)).ShouldBeFalse();
    }

    /// <summary>Using an item raises the event the game answers.</summary>
    [Test]
    public async Task ReportsItemUse()
    {
        int uses = 0;
        field.ItemUsed += () => uses++;
        player.Quick = QuickKind.Drink;
        player.UseItem = Input("use");
        await Frames(5);

        await Tap("use", 45);

        uses.ShouldBe(1);
    }

    /// <summary>Scattered coins find their way to the player, and any left behind are theirs on leaving.</summary>
    [Test]
    public async Task ScattersCoinsToThePlayer()
    {
        int collected = 0;
        field.CoinsCollected += coins => collected += coins;

        field.Scatter(player.Position + new Vector2(0, -20), 20);
        field.GetChildren().OfType<Coin>().Count().ShouldBe(8);
        await Frames(90);

        collected.ShouldBe(20);
        field.Scatter(player.Position + new Vector2(600, -20), 5);
        field.Enter(level, player);
        collected.ShouldBe(25);
    }

    private async Task Saddle(MountKind kind, Enemy target, float offset)
    {
        mount.Choose(kind);
        mount.Ride();
        await Approach(target, offset, right: true);
    }

    private Enemy First() => level.Enemies.First();

    private IInput Input(string name)
    {
        Mock<IInput> input = new Mock<IInput>();
        input.Setup(i => i.IsPressed()).Returns(() => down.Contains(name));
        input.Setup(i => i.IsJustPressed()).Returns(() => tapped.Contains(name));
        return input.Object;
    }

    // Puts the player beside an enemy, facing as asked, once they have landed.
    private async Task Approach(Enemy target, float offset, bool right)
    {
        player.Respawn(target.Position + new Vector2(offset, 0));
        player.Motor!.Face(right);
        await Frames(12);
    }

    private async Task Tap(string name, int then)
    {
        tapped.Add(name);
        down.Add(name);
        await Frames(1);
        await Frames(1);
        tapped.Remove(name);
        if (name != "crouch")
        {
            down.Remove(name);
        }

        await Frames(then);
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
