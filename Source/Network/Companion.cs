namespace Markwardt.PixelSidescroller;

/// <summary>Another player, drawn as their own machine reports them.</summary>
internal sealed partial class Companion : Node2D
{
    private readonly float snap = 96;
    private Sprite2D steed = null!;
    private Sprite2D figure = null!;
    private Label name = null!;
    private Vector2 target;
    private double age;
    private int dressings;
    private (Appearance Look, Weapon Held)? wearing;
    private Texture2D? onFoot;
    private Texture2D? riding;
    private Hound? hound;
    private ArcherSprite aiming = null!;
    private IArcher? archer;

    /// <summary>Gets or sets which player this is.</summary>
    public int Player { get; set; }

    /// <summary>Gets or sets what composes the character's picture.</summary>
    public IOutfitter? Outfitter { get; set; }

    /// <summary>Gets or sets where the sheet of a mount is found.</summary>
    public Func<MountKind, Texture2D?>? MountArt { get; set; }

    /// <summary>Gets or sets where the hound's sheet is found.</summary>
    public Func<Texture2D?>? HoundArt { get; set; }

    /// <summary>Gets or sets how they look.</summary>
    public Appearance Appearance { get; set; } = new();

    /// <summary>Gets the latest report of them, once there has been one.</summary>
    public PlayerUpdate? State { get; private set; }

    /// <summary>Gets the level they are in, once known.</summary>
    public Location? Location => State is null ? null : (Location)State.Location;

    /// <summary>Gets the name shown over them.</summary>
    public string Title => Player == 1 ? "Host" : $"Player {Player}";

    /// <inheritdoc />
    public override void _Ready()
    {
        steed = this.Add(new Sprite2D { Name = "Mount", Centered = false, Offset = -MountSheet.Feet, Hframes = MountSheet.Columns, Vframes = MountSheet.Rows, Visible = false });
        figure = this.Add(new Sprite2D { Name = "Sprite", Centered = false, Offset = -PlayerSheet.Feet, Hframes = PlayerSheet.Columns, Vframes = PlayerSheet.Rows });
        aiming = this.Add(new ArcherSprite { Name = "Aiming", Visible = false });
        name = this.Add(new Label { Name = "Title", Text = Title, ThemeTypeVariation = "Overlay", HorizontalAlignment = HorizontalAlignment.Center, Size = new Vector2(64, 10), MouseFilter = Control.MouseFilterEnum.Ignore });
        Visible = false;
    }

    /// <summary>Takes a new report; one with anything impossible in it is ignored.</summary>
    /// <param name="update">The report.</param>
    public void Apply(PlayerUpdate update)
    {
        if (!Enum.IsDefined((Location)update.Location) || !Enum.IsDefined((PlayStyle)update.Style) || !Enum.IsDefined((Weapon)update.Worn)
            || !float.IsFinite(update.X + update.Y + update.VelocityX + update.VelocityY + update.OffsetX + update.OffsetY))
        {
            return;
        }

        // Someone who has just arrived, or been put elsewhere, is not seen sliding there.
        bool jumped = State is null || State.Location != update.Location || new Vector2(update.X, update.Y).DistanceTo(Position) > snap;
        State = update;
        target = new Vector2(update.X, update.Y);
        age = 0;
        if (jumped)
        {
            Position = target;
            ResetPhysicsInterpolation();
        }

        Picture();
        Redress();
        Heel(jumped);
    }

    /// <summary>Draws them anew after their appearance changed.</summary>
    public void Redress()
    {
        if (State is not null && Outfitter is not null && wearing != (Appearance, (Weapon)State.Worn))
        {
            wearing = (Appearance, (Weapon)State.Worn);
            Dress((Appearance with { Weapon = (Weapon)State.Worn }).Fitted());
        }
    }

    /// <summary>Gets them as the fight sees them.</summary>
    /// <returns>The fighter, or null before there has been a report.</returns>
    public Fighter? Describe()
    {
        if (State is not PlayerUpdate state)
        {
            return null;
        }

        float width = Sane(state.BodyWidth, 64);
        float height = Sane(state.BodyHeight, 96);
        return new Fighter
        {
            Id = Player,
            Position = target,
            Velocity = new Vector2(state.VelocityX, state.VelocityY),
            FacingRight = state.FacingRight,
            Mounted = state.Mounted,

            // Where the rider is drawn tells where the saddle has them.
            Seat = state.Mounted ? new Vector2(Math.Clamp(Finite(state.OffsetX) + PlayerSheet.Feet.X, -32, 32), Math.Clamp(Finite(state.OffsetY) + PlayerSheet.Feet.Y, -64, 0)) : Vector2.Zero,
            Galloping = state.Galloping,
            Stance = Enum.IsDefined((Stance)state.Stance) ? (Stance)state.Stance : Stance.Still,
            Style = (PlayStyle)state.Style,
            Weapon = Enum.IsDefined((Weapon)state.Weapon) ? (Weapon)state.Weapon : Weapon.Sword,
            Concealed = state.Concealed,
            Down = state.Down,
            Away = state.Away,
            Evading = state.Evading,
            Executing = state.Executing,
            Body = new Rect2(target.X - (width / 2), target.Y - height, width, height),
            Traits = new TraitSet(state.Traits),
            Mastery = new MasterySet(state.Mastery),
            Coating = Enum.IsDefined((Coating)state.Coating) ? (Coating)state.Coating : Coating.None,
            Melee = Sane(state.Melee, 5),
            Arrows = Sane(state.Arrows, 5),
            Spells = Sane(state.Spells, 5),
            TrampleDamage = Sane(state.TrampleDamage, 200),
            TrampleHit = Enum.IsDefined((HitKind)state.TrampleHit) ? (HitKind)state.TrampleHit : HitKind.Light,
        };
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (State is null)
        {
            return;
        }

        // Carried on a little way between reports, which come less often than steps and are sometimes lost.
        age = Math.Min(age + delta, 0.1);
        Vector2 expected = target + (new Vector2(State.VelocityX, State.VelocityY) * (float)age);
        Position = Position.Lerp(expected, 0.45f);
        Picture();
        if (hound is { Visible: true })
        {
            hound.Follow(Position, Math.Abs(State.VelocityY) < 1, delta);
        }
    }

    // Their hound keeps its own way behind them, so it stands apart from them in the level.
    private void Heel(bool jumped)
    {
        bool owned = State!.Hound;
        if (owned && hound is null && HoundArt?.Invoke() is Texture2D sheet)
        {
            hound = this.Add(new Hound { Name = "Hound", Sheet = sheet, Trail = new Trail(), TopLevel = true });
            hound.Place(Position);
        }

        if (hound is not null)
        {
            hound.Visible = owned;
            if (jumped)
            {
                hound.Place(Position);
            }
        }
    }

    private float Finite(float value) => float.IsFinite(value) ? value : 0;

    private float Sane(float value, float most) => float.IsFinite(value) ? Math.Clamp(value, 0, most) : 0;

    private async void Dress(Appearance held)
    {
        // Reports can change faster than art loads; only the latest one is worn.
        int dressing = ++dressings;
        Texture2D dressed = await Outfitter!.Dress(held);
        Texture2D seated = await Outfitter.DressRider(held);
        IArcher? armed = await Outfitter.Arm(held);
        if (dressing == dressings && IsInstanceValid(this))
        {
            onFoot = dressed;
            riding = seated;
            archer = armed;
            Picture();
        }
    }

    private void Picture()
    {
        PlayerUpdate state = State!;
        bool mounted = state.Mounted && Enum.IsDefined((MountKind)state.Mount);
        figure.Texture = mounted ? riding : onFoot;
        figure.Frame = PlayerSheet.Facing(Math.Clamp(state.Frame, 0, PlayerSheet.FarSide - 1), state.FacingRight);
        figure.FlipH = !state.FacingRight;
        figure.Offset = new Vector2(Math.Clamp(state.OffsetX, -128, 128), Math.Clamp(state.OffsetY, -192, 64));
        steed.Visible = mounted;
        if (mounted)
        {
            steed.Texture = MountArt?.Invoke((MountKind)state.Mount);
            steed.Frame = Math.Clamp(state.MountFrame, 0, (MountSheet.Columns * MountSheet.Rows) - 1);
            steed.FlipH = !state.FacingRight;
        }

        // Their bow is drawn where they say it points. The stage is told apart as <see cref="BowAim.Stage"/> counts it.
        PlayerPose pose = state.Aiming && float.IsFinite(state.Aim)
            ? new PlayerPose(state.Draw >= 3 ? PoseKind.Loose : PoseKind.Draw, state.Draw <= 0 ? 0 : state.Draw == 1 ? 0.5f : 1) { Aim = Math.Clamp(state.Aim, -180, 180), Mounted = mounted }
            : default;
        aiming.Show(archer, pose, state.FacingRight, figure);

        name.Position = new Vector2(-32, mounted ? -84 : -62);
        Modulate = new Color(1, 1, 1, state.Away ? 0.55f : 1);
    }
}
