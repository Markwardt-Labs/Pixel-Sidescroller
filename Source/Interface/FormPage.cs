namespace Markwardt.PixelSidescroller;

/// <summary>
/// A framed page of text fields and buttons, worked by keys or mouse. The screen that shows it passes the
/// presses on; while a field is being typed in, keys are the field's alone.
/// </summary>
internal abstract partial class FormPage : Control
{
    private readonly List<(Control Control, Action Chosen)> items = [];
    private int selected;
    private bool typing;

    /// <summary>Raised when the page is left.</summary>
    public event Action? Closed;

    /// <summary>Gets or sets where sound effects are asked for.</summary>
    [Inject]
    public ISounds? Sounds { get; set; }

    /// <summary>Gets the name of the highlighted field or button.</summary>
    public string Selected => items[selected].Control.Name;

    /// <summary>Gets whether a field is being typed in.</summary>
    public bool Typing => items.Any(item => item.Control is LineEdit box && box.HasFocus());

    /// <summary>Shows the page, with its first usable line highlighted.</summary>
    public virtual void Open()
    {
        Visible = true;
        typing = false;
        selected = Math.Max(items.FindIndex(item => Usable(item.Control)), 0);
        Highlight();
    }

    /// <summary>Hides the page and says that it was left.</summary>
    public virtual void Close()
    {
        Release();
        Visible = false;
        Closed?.Invoke();
    }

    /// <summary>Acts on what was pressed in this step.</summary>
    /// <param name="up">Whether the highlight is to move up.</param>
    /// <param name="down">Whether the highlight is to move down.</param>
    /// <param name="accept">Whether the highlighted line is chosen.</param>
    /// <param name="back">Whether the page is to be left.</param>
    public void Press(bool up, bool down, bool accept, bool back)
    {
        // The press that ends typing is still "just pressed" in the step after the field let go.
        if (Typing || typing)
        {
            typing = Typing;
            return;
        }

        if (back)
        {
            Close();
        }
        else if (up)
        {
            Move(-1);
        }
        else if (down)
        {
            Move(1);
        }
        else if (accept && Usable(items[selected].Control))
        {
            Sounds?.Play(Sound.MenuSelect);
            items[selected].Chosen();
        }
    }

    /// <summary>Frames the page and titles it.</summary>
    /// <param name="title">The title.</param>
    /// <param name="area">Where the frame goes.</param>
    protected void Frame(string title, Rect2 area)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        this.Add(new PanelContainer { ThemeTypeVariation = "Frame", Position = area.Position, Size = area.Size });
        Words("Heading", "Title", new Rect2(area.Position.X, area.Position.Y + 7, area.Size.X, 20)).Text = title;
    }

    /// <summary>Adds centred words.</summary>
    /// <param name="name">The label's name.</param>
    /// <param name="style">Its theme variation.</param>
    /// <param name="area">Where it goes.</param>
    /// <returns>The label.</returns>
    protected Label Words(string name, string style, Rect2 area)
    {
        Label label = this.Add(new Label { Name = name, ThemeTypeVariation = style, Position = area.Position, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        label.Size = area.Size;
        return label;
    }

    /// <summary>Adds a text field; fields and buttons are stepped through in the order added.</summary>
    /// <param name="name">The field's name.</param>
    /// <param name="area">Where it goes.</param>
    /// <param name="longest">The most letters it takes.</param>
    /// <returns>The field.</returns>
    protected LineEdit Field(string name, Rect2 area, int longest)
    {
        LineEdit field = this.Add(new LineEdit { Name = name, ThemeTypeVariation = "Field", Position = area.Position, MaxLength = longest, Alignment = HorizontalAlignment.Center, ContextMenuEnabled = false });
        field.Size = area.Size;
        int index = items.Count;
        field.TextSubmitted += _ =>
        {
            field.ReleaseFocus();
            Move(1);
        };
        field.GuiInput += happened =>
        {
            if (happened is InputEventKey { Pressed: true, Keycode: Key.Escape })
            {
                field.AcceptEvent();
                field.ReleaseFocus();
            }
        };
        field.FocusEntered += () => Select(index);
        items.Add((field, () =>
        {
            field.GrabFocus();
            field.Edit();
            field.CaretColumn = field.Text.Length;
        }
        ));
        return field;
    }

    /// <summary>Adds a button.</summary>
    /// <param name="name">The button's name.</param>
    /// <param name="text">What it says.</param>
    /// <param name="area">Where it goes.</param>
    /// <param name="chosen">What choosing it does.</param>
    /// <returns>The button.</returns>
    protected Button Option(string name, string text, Rect2 area, Action chosen)
    {
        Button button = this.Add(new Button { Name = name, Text = text, Position = area.Position, FocusMode = FocusModeEnum.None });
        button.Size = area.Size;
        int index = items.Count;
        button.MouseEntered += () => Select(index);
        button.Pressed += () =>
        {
            Release();
            Select(index);
            Sounds?.Play(Sound.MenuSelect);
            chosen();
        };
        items.Add((button, chosen));
        return button;
    }

    /// <summary>Draws the highlight anew, moving it off a line that can no longer be used.</summary>
    protected void Highlight()
    {
        if (items.Count > 0 && !Usable(items[selected].Control))
        {
            selected = Math.Max(items.FindIndex(item => Usable(item.Control)), 0);
        }

        for (int i = 0; i < items.Count; i++)
        {
            Control control = items[i].Control;
            StringName style = control is LineEdit ? i == selected ? "FieldSelected" : "Field" : i == selected ? "RowSelected" : "Button";
            if (control.ThemeTypeVariation != style)
            {
                control.ThemeTypeVariation = style;
            }
        }
    }

    private bool Usable(Control control) => control is Button { Disabled: false } or LineEdit { Editable: true };

    private void Release()
    {
        foreach (LineEdit field in items.Select(item => item.Control).OfType<LineEdit>().Where(field => field.HasFocus()))
        {
            field.ReleaseFocus();
        }
    }

    private void Select(int index)
    {
        if (Usable(items[index].Control))
        {
            selected = index;
            Highlight();
        }
    }

    private void Move(int step)
    {
        for (int i = 0; i < items.Count; i++)
        {
            selected = Mathf.PosMod(selected + step, items.Count);
            if (Usable(items[selected].Control))
            {
                break;
            }
        }

        Sounds?.Play(Sound.MenuMove);
        Highlight();
    }
}
