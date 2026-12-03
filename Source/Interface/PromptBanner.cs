namespace Markwardt.PixelSidescroller;

/// <summary>What is on offer where the player stands, or a passing remark, centred near the bottom of the view.</summary>
internal sealed partial class PromptBanner : Control
{
    private readonly PanelContainer pill = new() { ThemeTypeVariation = "Pill", MouseFilter = MouseFilterEnum.Ignore };
    private readonly KeyHint hint = new() { TextStyle = "Strong" };

    /// <summary>Gets the key shown, which is empty for a remark.</summary>
    public string Key => hint.Cap;

    /// <summary>Gets the words shown.</summary>
    public string Message => hint.Text;

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        pill.AddChild(hint);
        pill.Resized += Center;
        AddChild(pill);
        Resized += Center;
    }

    /// <summary>Sets what the banner says.</summary>
    /// <param name="key">The key that takes up the offer, or empty for none.</param>
    /// <param name="message">The words.</param>
    public void Say(string key, string message)
    {
        if (hint.Cap == key && hint.Text == message)
        {
            return;
        }

        hint.Cap = key;
        hint.Text = message;
        pill.ResetSize();
        Center();
    }

    private void Center() => pill.Position = new Vector2(Mathf.Round((Size.X - pill.Size.X) / 2), 0);
}
