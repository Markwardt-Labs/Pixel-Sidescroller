namespace Markwardt.PixelSidescroller.Tests;

/// <summary>Checks putting the weapon away and taking it out: the moves, the frames shown and the sheet's layout.</summary>
internal sealed class SheatheTests(Node testScene) : TestClass(testScene)
{
    private readonly double step = 1.0 / 60;
    private PlayerCombat combat = null!;

    /// <summary>Starts rested, with the weapon in hand.</summary>
    [Setup]
    public void Rest() => combat = new PlayerCombat(new Vitals());

    /// <summary>One press puts the weapon away part way through the move, and another takes it out.</summary>
    [Test]
    public void PutsAwayAndTakesOutWithTheKey()
    {
        CombatStep first = Run(new PlayerCommand { SheathePressed = true });

        (first.Pose.Kind, combat.Switching, combat.Sheathed, combat.WillBeSheathed).ShouldBe((PoseKind.Sheathe, true, false, true));
        first.Movement.CanJump.ShouldBeTrue();

        Wait(0.25);
        (combat.Switching, combat.Sheathed).ShouldBe((true, true));
        Wait(0.2);
        (combat.Switching, combat.Busy, combat.Sheathed).ShouldBe((false, false, true));

        Run(new PlayerCommand { SheathePressed = true }).Pose.Kind.ShouldBe(PoseKind.Unsheathe);
        combat.Sheathed.ShouldBeTrue();
        Wait(0.15);
        (combat.Switching, combat.Sheathed).ShouldBe((true, false));
        Wait(0.2);
        (combat.Switching, combat.Sheathed).ShouldBe((false, false));
    }

    /// <summary>Attacking with the weapon away takes it out first and then strikes.</summary>
    [Test]
    public void DrawsBeforeStriking()
    {
        combat.Restore(true);

        CombatStep started = Run(new PlayerCommand { AttackPressed = true });
        List<PoseKind> poses = Poses(0.5);

        started.Pose.Kind.ShouldBe(PoseKind.Unsheathe);
        poses.Distinct().Take(2).ShouldBe([PoseKind.Unsheathe, PoseKind.Strike]);
        combat.Sheathed.ShouldBeFalse();
    }

    /// <summary>An attack made while the weapon is going away turns the hand back, and still lands.</summary>
    [Test]
    public void TurnsBackToStrike()
    {
        Run(new PlayerCommand { SheathePressed = true });
        Wait(0.1);

        CombatStep turned = Run(new PlayerCommand { AttackPressed = true });
        List<PoseKind> poses = Poses(0.4);

        turned.Pose.Kind.ShouldBe(PoseKind.Unsheathe);
        poses.ShouldContain(PoseKind.Strike);
        combat.Sheathed.ShouldBeFalse();
    }

    /// <summary>Pressing the key again part way turns the hand back the way it came.</summary>
    [Test]
    public void ReversesPartWay()
    {
        Run(new PlayerCommand { SheathePressed = true });
        Wait(0.1);
        CombatStep before = Run(default);

        CombatStep turned = Run(new PlayerCommand { SheathePressed = true });

        turned.Pose.Kind.ShouldBe(PoseKind.Unsheathe);
        turned.Pose.Progress.ShouldBeGreaterThan(1 - before.Pose.Progress - 0.01f);
        Wait(0.4);
        (combat.Busy, combat.Sheathed).ShouldBe((false, false));
    }

    /// <summary>One weapon is changed for another by putting the first away and taking the second out.</summary>
    [Test]
    public void ExchangesOneWeaponForAnother()
    {
        combat.Exchange();

        List<PoseKind> poses = Poses(0.9);

        poses.Distinct().ShouldBe([PoseKind.Sheathe, PoseKind.Unsheathe, PoseKind.None]);
        combat.Sheathed.ShouldBeFalse();

        combat.Restore(true);
        combat.Exchange();
        (combat.Switching, combat.Sheathed).ShouldBe((false, true));
    }

    /// <summary>A move begun before the new weapon was ready is not broken off to change over.</summary>
    [Test]
    public void LetsAMoveUnderWayFinish()
    {
        Run(new PlayerCommand { AttackPressed = true });

        combat.Exchange();

        Run(default).Pose.Kind.ShouldBe(PoseKind.Strike);
    }

    /// <summary>Asking for it to be stowed or brought out works as soon as it can, even part way through.</summary>
    [Test]
    public void StowsAndUnstowsOnRequest()
    {
        combat.Stow();
        combat.WillBeSheathed.ShouldBeTrue();
        Wait(0.5);
        combat.Sheathed.ShouldBeTrue();

        combat.Unstow();
        Run(default).Pose.Kind.ShouldBe(PoseKind.Unsheathe);
        combat.Stow();
        Run(default).Pose.Kind.ShouldBe(PoseKind.Sheathe);
        Wait(0.5);
        combat.Sheathed.ShouldBeTrue();

        combat.Reset();
        combat.Sheathed.ShouldBeTrue();
    }

    /// <summary>A warrior with empty hands has nothing to change over, and punches straight away.</summary>
    [Test]
    public void IgnoresEmptyHands()
    {
        CombatSituation bare = new(PlayStyle.Warrior, Weapon.None, true);

        combat.Step(new PlayerCommand { SheathePressed = true }, bare, step).Pose.Kind.ShouldBe(PoseKind.None);
        combat.Restore(true);
        combat.Step(new PlayerCommand { AttackPressed = true }, bare, step).Pose.Kind.ShouldBe(PoseKind.Strike);
    }

    /// <summary>A dodge needs no weapon, and breaks off changing it over.</summary>
    [Test]
    public void LeavesTheWeaponWhereItIsToDodge()
    {
        combat.Restore(true);
        Run(new PlayerCommand { DodgePressed = true }).Pose.Kind.ShouldBe(PoseKind.Dodge);
        Wait(1);
        combat.Sheathed.ShouldBeTrue();

        Run(new PlayerCommand { SheathePressed = true });
        Run(new PlayerCommand { DodgePressed = true }).Pose.Kind.ShouldBe(PoseKind.Dodge);
        combat.Switching.ShouldBeFalse();
    }

    /// <summary>A rogue keeps low and slow while changing weapons.</summary>
    [Test]
    public void KeepsLowWhileChanging()
    {
        CombatSituation rogue = new(PlayStyle.Rogue, Weapon.Sword, true);

        CombatStep result = combat.Step(new PlayerCommand { SheathePressed = true, Crouch = true }, rogue, step);

        (result.Pose.Kind, result.Pose.Variant, result.Movement.CanJump).ShouldBe((PoseKind.Sheathe, 1, false));
        result.Movement.SpeedFactor.ShouldBeLessThan(1);
    }

    /// <summary>The picture follows the move's progress and the legs follow what the player is doing.</summary>
    [Test]
    public void PicksFramesForWhatTheLegsDo()
    {
        PlayerAnimator animator = new();
        PlayerPose taking = new(PoseKind.Unsheathe, 0.1f, 0);
        int Show(PlayerPose pose, float speed = 0, bool onFloor = true) => animator.Update(new Vector2(speed, 0), onFloor, pose, step);

        Show(taking).ShouldBe(PlayerSheet.Switching(PlayerSheet.SwitchStanding, 0));
        Show(taking with { Progress = 0.9f }).ShouldBe(PlayerSheet.Switching(PlayerSheet.SwitchStanding, 2));
        Show(new PlayerPose(PoseKind.Sheathe, 0.1f, 0)).ShouldBe(PlayerSheet.Switching(PlayerSheet.SwitchStanding, 2));
        Show(taking, 80).ShouldBe(PlayerSheet.Switching(PlayerSheet.SwitchRunning, 0));
        Show(taking, 0, false).ShouldBe(PlayerSheet.Switching(PlayerSheet.SwitchAirborne, 0));
        Show(taking with { Variant = 1 }).ShouldBe(PlayerSheet.Switching(PlayerSheet.SwitchCrouching, 0));
        Show(taking with { Variant = 1 }, 40).ShouldBe(PlayerSheet.Switching(PlayerSheet.SwitchCreeping, 0));
    }

    /// <summary>With the weapon away every other picture is its twin further down the sheet.</summary>
    [Test]
    public void ShowsTheStowedTwinOfEveryPose()
    {
        PlayerPose[] poses = [default, new(PoseKind.Crouch, 0, 0), new(PoseKind.Hurt, 0.5f, 0), new(PoseKind.Dodge, 0.2f, 0)];
        foreach (PlayerPose pose in poses)
        {
            int drawn = new PlayerAnimator().Update(Vector2.Zero, true, pose, step);
            int away = new PlayerAnimator().Update(Vector2.Zero, true, pose with { Stowed = true }, step);

            away.ShouldBe(drawn + PlayerSheet.Stowed, pose.Kind.ToString());
        }
    }

    /// <summary>Every frame of the composed sheet is made from poses that exist, and fits on the sheet.</summary>
    [Test]
    public void PlansEveryFrame()
    {
        int poses = PlayerSheet.Columns * PlayerSheet.PoseRows;

        PlayerSheet.GuardWalkStart.ShouldBe(PlayerSheet.Switching(PlayerSheet.SwitchAirborne, PlayerSheet.SwitchSteps));
        PlayerSheet.AerialStart.ShouldBe(PlayerSheet.GuardWalkStart + PlayerSheet.Columns);
        PlayerSheet.Frames.ShouldBe(PlayerSheet.AerialStart + PlayerSheet.Columns);
        PlayerSheet.Frames.ShouldBeLessThanOrEqualTo(PlayerSheet.FarSide);
        PlayerSheet.Facing(PlayerSheet.Frames - 1, false).ShouldBeLessThan(PlayerSheet.Columns * PlayerSheet.Rows);
        PlayerSheet.Facing(7, true).ShouldBe(7);
        foreach (Weapon weapon in Enum.GetValues<Weapon>())
        {
            for (int frame = 0; frame < PlayerSheet.Frames; frame++)
            {
                FramePlan plan = PlayerSheet.Plan(frame, weapon);

                plan.Pose.ShouldBeInRange(0, poses - 1);
                plan.Legs.ShouldBeInRange(0, poses - 1);
                (plan.Held ?? 0).ShouldBeInRange(0, poses - 1);
                bool switching = frame >= PlayerSheet.SwitchStart && frame < PlayerSheet.GuardWalkStart;
                // A dagger is too short to be seen trailing out of its sheath, except where the figure stays low.
                int legs = switching ? (frame - PlayerSheet.SwitchStart) / PlayerSheet.SwitchSteps : 0;
                bool low = legs >= PlayerSheet.SwitchCrouching && legs < PlayerSheet.SwitchAirborne;
                plan.Pulling.ShouldBe(!weapon.StowsOnBack && (weapon != Weapon.Dagger || low) && switching && (frame - PlayerSheet.SwitchStart) % PlayerSheet.SwitchSteps == 1);
                (plan.Held is null).ShouldBe(
                    (frame >= PlayerSheet.Stowed && frame < PlayerSheet.SwitchStart)
                    || (switching && (frame - PlayerSheet.SwitchStart) % PlayerSheet.SwitchSteps == 0));
            }
        }
    }

    /// <summary>A long weapon is held out level where its head would otherwise sink out of the frame.</summary>
    [Test]
    public void KeepsLongWeaponsInTheFrame()
    {
        foreach (int frame in new[] { 35, 47, 57 })
        {
            PlayerSheet.Plan(frame, Weapon.Hammer).Held.ShouldBe(45);
            PlayerSheet.Plan(frame, Weapon.Sword).Held.ShouldBe(frame);
        }
    }

    /// <summary>
    /// The weapon is in the right hand in every frame that holds or reaches for it: the near one facing right, and facing
    /// left the far one, with another pose standing in for each strike drawn with the near arm.
    /// </summary>
    [Test]
    public void KeepsTheWeaponInTheRightHand()
    {
        int[] near = [21, 22, 46, 54, 58, 73, 74, 75];
        foreach (Weapon weapon in Enum.GetValues<Weapon>().Where(weapon => weapon != Weapon.None))
        {
            for (int frame = 0; frame < PlayerSheet.Frames; frame++)
            {
                FramePlan right = PlayerSheet.Plan(frame, weapon, true);
                FramePlan left = PlayerSheet.Plan(frame, weapon, false);

                // Only with the weapon put away is neither hand on it or reaching for it.
                right.NearHanded.ShouldBe(frame < PlayerSheet.Stowed || frame >= PlayerSheet.SwitchStart, $"{weapon} {frame}");
                right.Behind.ShouldBeFalse($"{weapon} {frame}");
                left.NearHanded.ShouldBeFalse($"{weapon} {frame}");
                if (left.Held is not null)
                {
                    near.ShouldNotContain(left.Pose, $"{weapon} {frame}");
                }
            }
        }

        foreach (int pose in near)
        {
            int frame = pose < PlayerSheet.Stowed ? pose : PlayerSheet.AerialStart + (pose % PlayerSheet.Columns);
            PlayerSheet.Plan(frame, Weapon.Sword, true).Pose.ShouldBe(pose);
            PlayerSheet.Plan(frame, Weapon.None, false).Pose.ShouldBe(pose);
        }
    }

    /// <summary>The back bends a little walking and creeping, further sprinting, and not otherwise.</summary>
    [Test]
    public void BendsTheBackOnTheMove()
    {
        int Lean(int row) => PlayerSheet.Lean(row * PlayerSheet.Columns);

        new[] { Lean(PlayerSheet.IdleRow), Lean(PlayerSheet.AttackRow), Lean(PlayerSheet.GuardRow) }.ShouldBe([0, 0, 0]);
        new[] { Lean(PlayerSheet.RunRow), Lean(PlayerSheet.CarryRow), Lean(PlayerSheet.CrouchRow) }.ShouldBe([1, 1, 1]);
        Lean(PlayerSheet.SprintRow).ShouldBe(2);
    }

    /// <summary>Only the sword and dagger hang at the hip.</summary>
    [Test]
    public void SlingsLargeWeaponsOnTheBack()
        => Enum.GetValues<Weapon>().Where(weapon => weapon.StowsOnBack)
            .ShouldBe([Weapon.Axe, Weapon.Spear, Weapon.Hammer, Weapon.Staff, Weapon.Bow, Weapon.Greatsword, Weapon.Greataxe, Weapon.Halberd]);

    /// <summary>The other hand is engaged with the weapon out, and not while it is away or on its way to or from there.</summary>
    [Test]
    public void EngagesTheOtherHandOnlyWithTheWeaponOut()
    {
        bool Braced(int frame) => PlayerSheet.Plan(frame, Weapon.Sword, true, true).Braced;

        new[] { Braced(0), Braced(PlayerSheet.GuardWalkStart), Braced(PlayerSheet.AerialStart) }.ShouldBe([true, true, true]);
        Braced(PlayerSheet.Stowed).ShouldBeFalse();
        Enumerable.Range(0, PlayerSheet.SwitchSteps).Select(picture => Braced(PlayerSheet.Switching(PlayerSheet.SwitchStanding, picture))).ShouldBe([false, false, true]);
    }

    /// <summary>A shield alone makes a figure two-sided: facing right its hands are the other way about.</summary>
    [Test]
    public void TurnsAShieldedFigureEitherWay()
    {
        PlayerSheet.Plan(0, Weapon.None, true, true).NearHanded.ShouldBeTrue();
        PlayerSheet.Plan(0, Weapon.None, true).NearHanded.ShouldBeFalse();
        PlayerSheet.Plan(21, Weapon.None, false, true).Pose.ShouldNotBe(21);
        PlayerSheet.Plan(21, Weapon.None, false).Pose.ShouldBe(21);
    }

    /// <summary>A haft held in both hands is not carried behind the body on the move.</summary>
    [Test]
    public void KeepsAGreatWeaponInFrontOnTheMove()
    {
        int running = PlayerSheet.RunRow * PlayerSheet.Columns;

        PlayerSheet.Plan(running, Weapon.Spear, false).Behind.ShouldBeTrue();
        PlayerSheet.Plan(running, Weapon.Halberd, false).Behind.ShouldBeFalse();
    }

    private CombatStep Run(PlayerCommand command) => combat.Step(command, new CombatSituation(PlayStyle.Warrior, Weapon.Sword, true), step);

    private void Wait(double seconds) => Poses(seconds);

    private List<PoseKind> Poses(double seconds)
    {
        List<PoseKind> poses = [];
        for (double t = 0; t < seconds; t += step)
        {
            poses.Add(Run(default).Pose.Kind);
        }

        return poses;
    }
}
