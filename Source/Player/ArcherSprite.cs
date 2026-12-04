namespace Markwardt.PixelSidescroller;

/// <summary>Stands in for a figure's sprite while it aims a bow, which no frame of its sheet can show at every angle.</summary>
internal sealed partial class ArcherSprite : Sprite2D
{
    /// <summary>Shows the aim, or hides when there is none to show.</summary>
    /// <param name="archer">The figure's pictures of aiming, or null without any.</param>
    /// <param name="pose">What the figure is doing.</param>
    /// <param name="facingRight">The way its feet, or its mount, face.</param>
    /// <param name="figure">The sprite stood in for, which is hidden meanwhile.</param>
    public void Show(IArcher? archer, PlayerPose pose, bool facingRight, Sprite2D figure)
    {
        float? aim = archer is null ? null : pose.Aim;
        Visible = aim is not null;
        figure.Visible = aim is null;
        if (aim is not float angle)
        {
            return;
        }

        // Past upright, a rider has turned in the saddle: on foot the whole figure turns instead.
        bool twisted = Math.Abs(angle) > 90;
        float elevation = twisted ? MathF.CopySign(180, angle) - angle : angle;
        Texture = archer!.Picture(new BowShot(elevation, BowAim.Stage(pose), facingRight != twisted, pose.Mounted, twisted));
        Centered = false;
        Offset = figure.Offset;
        FlipH = !facingRight;
        SelfModulate = figure.SelfModulate;
    }
}
