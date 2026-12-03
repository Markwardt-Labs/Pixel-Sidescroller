namespace Markwardt.PixelSidescroller;

/// <summary>A key drawn as a key cap, beside what pressing it does.</summary>
internal sealed partial class KeyHint : HBoxContainer
{
    private readonly PanelContainer face = new() { ThemeTypeVariation = "KeyCap", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private readonly Label key = new() { ThemeTypeVariation = "KeyLabel", HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(4, 0) };
    private readonly Label action = new() { ThemeTypeVariation = "Muted" };

    /// <summary>Creates an empty hint.</summary>
    public KeyHint()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 3);
        face.AddChild(key);
        AddChild(face);
        AddChild(action);
    }

    /// <summary>Gets or sets the key's name; empty shows no key cap.</summary>
    public string Cap
    {
        get => key.Text;
        set
        {
            key.Text = value;
            face.Visible = value.Length > 0;
        }
    }

    /// <summary>Gets or sets what the key does; empty shows the key cap alone.</summary>
    public string Text
    {
        get => action.Text;
        set
        {
            action.Text = value;
            action.Visible = value.Length > 0;
        }
    }

    /// <summary>Gets or sets the theme variation of the words.</summary>
    public StringName TextStyle
    {
        get => action.ThemeTypeVariation;
        set => action.ThemeTypeVariation = value;
    }
}
