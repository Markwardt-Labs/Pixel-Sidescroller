namespace Markwardt.PixelSidescroller;

/// <summary>One move on the ability bar: its key, its name, and the wait before it is ready again.</summary>
internal sealed partial class AbilitySlot : Control
{
    private readonly PanelContainer face = new() { ThemeTypeVariation = "Slot", MouseFilter = MouseFilterEnum.Ignore };
    private readonly KeyHint key = new() { Alignment = BoxContainer.AlignmentMode.Center, Position = new Vector2(0, 3) };
    private readonly Label title = new() { ThemeTypeVariation = "Small", HorizontalAlignment = HorizontalAlignment.Center, Position = new Vector2(0, 15) };
    private readonly ColorRect shade = new() { Color = new Color(0.03f, 0.02f, 0.05f, 0.78f), MouseFilter = MouseFilterEnum.Ignore, Visible = false };
    private readonly Label seconds = new() { ThemeTypeVariation = "Heading", HorizontalAlignment = HorizontalAlignment.Center, Position = new Vector2(0, 13), Visible = false };
    private readonly Vector2 extent = new(38, 28);
    private double total;

    /// <summary>Creates an empty slot.</summary>
    public AbilitySlot()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = extent;
        face.Size = extent;
        key.Size = new Vector2(extent.X, 10);
        title.Size = new Vector2(extent.X, 10);
        seconds.Size = new Vector2(extent.X, 14);
        AddChild(face);
        AddChild(key);
        AddChild(title);
        AddChild(shade);
        AddChild(seconds);
    }

    /// <summary>Gets the key shown.</summary>
    public string Key => key.Cap;

    /// <summary>Gets the move's name.</summary>
    public string Title => title.Text;

    /// <summary>Gets the whole seconds left to wait, as shown; empty when ready.</summary>
    public string Waiting => seconds.Visible ? seconds.Text : string.Empty;

    /// <summary>Sets which move the slot stands for.</summary>
    /// <param name="cap">Its key.</param>
    /// <param name="move">Its name.</param>
    public void Assign(string cap, string move)
    {
        if (key.Cap != cap || title.Text != move)
        {
            key.Cap = cap;
            title.Text = move;
            total = 0;
        }
    }

    /// <summary>Shades the slot for the share of the wait still to go.</summary>
    /// <param name="remaining">Seconds until the move is ready.</param>
    public void Cool(double remaining)
    {
        bool waiting = remaining > 0;
        shade.Visible = waiting;
        seconds.Visible = waiting;

        // The count takes the name's place while it runs.
        title.Visible = !waiting;
        if (!waiting)
        {
            total = 0;
            return;
        }

        // The longest wait seen since the move was last ready is taken as the whole of it.
        total = Math.Max(total, remaining);
        float height = (extent.Y - 2) * (float)(remaining / total);
        shade.Position = new Vector2(1, extent.Y - 1 - height);
        shade.Size = new Vector2(extent.X - 2, height);
        seconds.Text = Math.Ceiling(remaining).ToString();
    }
}
