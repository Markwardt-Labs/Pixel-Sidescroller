namespace Markwardt.PixelSidescroller;

/// <summary>
/// The mark over a head. An exclamation mark means a quest starts there or is after whoever wears it; a question mark
/// that there is one to report to them, or one of theirs still under way.
/// </summary>
internal sealed partial class QuestBadge : Node2D
{
    private readonly StyleBoxFlat face = new() { AntiAliasingSize = 0.35f };
    private QuestState state;
    private bool objective;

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

            Visible = Shows;
        }
    }

    /// <summary>Gets or sets whether a quest under way is after whoever wears it.</summary>
    public bool Objective
    {
        get => objective;
        set
        {
            if (objective != value)
            {
                objective = value;
                QueueRedraw();
            }

            Visible = Shows;
        }
    }

    /// <summary>Gets the sign drawn.</summary>
    public string Sign => Objective || State == QuestState.Offered ? "!" : "?";

    private bool Shows => Objective || State is QuestState.Offered or QuestState.Active or QuestState.Ready;

    /// <inheritdoc />
    public override void _Draw()
    {
        if (!Shows)
        {
            return;
        }

        Color color = ThemeDB.GetProjectTheme().GetColor(!Objective && State == QuestState.Active ? "faint" : "gold", "Palette");
        face.BgColor = new Color(0.05f, 0.03f, 0.07f, 0.92f);
        face.BorderColor = color;
        face.SetBorderWidthAll(1);
        face.SetCornerRadiusAll(7);
        DrawStyleBox(face, new Rect2(-7, -14, 14, 14));
        DrawString(ThemeDB.GetProjectTheme().GetFont("font", "Strong"), new Vector2(-7, -3.5f), Sign, HorizontalAlignment.Center, 14, 11, color);
    }
}
