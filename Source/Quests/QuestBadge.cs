namespace Markwardt.PixelSidescroller;

/// <summary>The mark over a character's head: they have a quest to give, one to hear of, or one still under way.</summary>
internal sealed partial class QuestBadge : Node2D
{
    private readonly StyleBoxFlat face = new() { AntiAliasingSize = 0.35f };
    private QuestState state;

    /// <summary>Gets or sets what the character has; locked and done show nothing.</summary>
    public QuestState State
    {
        get => state;
        set
        {
            if (state != value)
            {
                state = value;
                QueueRedraw();
            }

            Visible = state is QuestState.Offered or QuestState.Active or QuestState.Ready;
        }
    }

    /// <summary>Gets the sign drawn.</summary>
    public string Sign => State == QuestState.Offered ? "!" : "?";

    /// <inheritdoc />
    public override void _Draw()
    {
        if (State is not (QuestState.Offered or QuestState.Active or QuestState.Ready))
        {
            return;
        }

        Color color = ThemeDB.GetProjectTheme().GetColor(State == QuestState.Active ? "faint" : "gold", "Palette");
        face.BgColor = new Color(0.05f, 0.03f, 0.07f, 0.92f);
        face.BorderColor = color;
        face.SetBorderWidthAll(1);
        face.SetCornerRadiusAll(7);
        DrawStyleBox(face, new Rect2(-7, -14, 14, 14));
        DrawString(ThemeDB.GetProjectTheme().GetFont("font", "Strong"), new Vector2(-7, -3.5f), Sign, HorizontalAlignment.Center, 14, 11, color);
    }
}
