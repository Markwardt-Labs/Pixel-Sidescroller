namespace Markwardt.PixelSidescroller;

/// <summary>
/// The traits tab: a row of paths, the tree of the one shown and a card telling of the trait selected. Only what has
/// been discovered is shown. The paths are stepped into from the tab bar, and the tree from them, so that the keys that
/// turn tabs can pass by.
/// </summary>
internal sealed partial class TraitsPage : Control
{
    private readonly List<Button> paths = [];
    private readonly List<(Button Face, Label Name, Label State)> nodes = [];
    private readonly Vector2 box = new(130, 30);

    // The middle of the top of each node, in the order of a path's traits: the root lowest, its crown highest.
    private readonly Vector2[] places = [new(204, 262), new(126, 206), new(126, 150), new(282, 206), new(282, 150), new(204, 94)];
    private readonly Dictionary<TraitPath, string> about = new()
    {
        [TraitPath.Warrior] = "Counts while you fight as a warrior.",
        [TraitPath.Mage] = "Counts while you fight as a mage.",
        [TraitPath.Ranger] = "Counts while you fight as a ranger.",
        [TraitPath.Rogue] = "Counts while you fight as a rogue.",
        [TraitPath.Rider] = "Always counts.",
        [TraitPath.Wayfarer] = "Always counts.",
    };
    private TraitPath? seen;
    private int place;
    private int branch = -1;
    private int shownPoints;
    private Label header = null!;
    private Label subject = null!;
    private Label standing = null!;
    private Label detail = null!;
    private Label needs = null!;
    private Label status = null!;
    private Label along = null!;
    private Button action = null!;
    private Label empty = null!;
    private Control card = null!;
    private Control body = null!;

    /// <summary>Raised when the keys move elsewhere on the page, or what they would do there changes.</summary>
    public event Action? Stepped;

    /// <summary>Gets or sets the traits.</summary>
    public ITraits? Traits { get; set; }

    /// <summary>Gets or sets where sound effects are asked for.</summary>
    public ISounds? Sounds { get; set; }

    /// <summary>Gets where the keys are.</summary>
    public TraitFocus Focus { get; private set; }

    /// <summary>Gets whether any trait has been discovered, to step into.</summary>
    public bool Stocked => Discovered().Count > 0;

    /// <summary>Gets the path shown.</summary>
    public TraitPath Path => seen ?? TraitPath.Warrior;

    /// <summary>Gets the trait selected in the tree, if the keys are in it.</summary>
    public Trait? Selected => Focus == TraitFocus.Tree && Traits is not null ? Traits.Of(Path)[place] : null;

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        header = Text("TraitsHeader", "Muted", new Vector2(56, 49), new Vector2(528, 12));
        empty = Text("TraitsEmpty", "Muted", new Vector2(56, 70), new Vector2(528, 12));
        empty.Text = "Nothing here yet.";
        this.Add(new ColorRect { Color = new Color(GetThemeColor("brass", "Palette"), 0.7f), Position = new Vector2(52, 63), Size = new Vector2(536, 0.67f), MouseFilter = MouseFilterEnum.Ignore });
        foreach (TraitPath path in Enum.GetValues<TraitPath>())
        {
            Button button = this.Add(new Button { Name = $"{path}Path", FocusMode = FocusModeEnum.None });
            button.Size = new Vector2(87, 18);
            button.Pressed += () => Pick(path);
            paths.Add(button);
        }

        for (int i = 0; i < places.Length; i++)
        {
            nodes.Add(Node(i));
        }

        BuildCard();
    }

    /// <summary>Shows the traits, not yet stepped into. The path shown is the one last seen, or at first that of the way of fighting.</summary>
    /// <param name="style">The way of fighting in use.</param>
    public void Present(PlayStyle style)
    {
        seen ??= (TraitPath)style;
        if (Discovered() is { Count: > 0 } open && !open.Contains(Path))
        {
            seen = open[0];
        }

        Focus = TraitFocus.None;
        place = 0;
        Refresh();
    }

    /// <summary>Steps onto the row of paths from outside the page.</summary>
    /// <returns>Whether the keys were outside it.</returns>
    public bool Enter()
    {
        if (!Stocked || Focus != TraitFocus.None)
        {
            return false;
        }

        Focus = TraitFocus.Paths;
        Refresh();
        return true;
    }

    /// <summary>
    /// Moves up or down: into the paths from above, into the tree at its lowest trait from them, then up the tree, whose
    /// top leads back to the paths as does going down past its bottom.
    /// </summary>
    /// <param name="step">Negative is up.</param>
    public void Move(int step)
    {
        if (Traits is null)
        {
            return;
        }

        bool up = step < 0;
        if (Focus == TraitFocus.None)
        {
            if (up || !Enter())
            {
                return;
            }
        }
        else if (Focus == TraitFocus.Paths)
        {
            Focus = up ? TraitFocus.None : TraitFocus.Tree;
            place = Lowest();
        }
        else if (Above(up) is int next)
        {
            place = next;
        }
        else
        {
            Focus = TraitFocus.Paths;
        }

        Remember();
        Sounds?.Play(Sound.MenuMove);
        Refresh();
    }

    /// <summary>Turns to the path beside the one shown, or in the tree to the other branch.</summary>
    /// <param name="step">Negative is left.</param>
    public void Change(int step)
    {
        if (Focus == TraitFocus.Paths)
        {
            List<TraitPath> open = [.. Discovered()];
            seen = open[Mathf.PosMod(open.IndexOf(Path) + step, open.Count)];
            branch = -1;
        }
        else if (Focus == TraitFocus.Tree)
        {
            if (Beside(step) is not int next)
            {
                return;
            }

            place = next;
            Remember();
        }
        else
        {
            return;
        }

        Sounds?.Play(Sound.MenuMove);
        Refresh();
    }

    /// <summary>Trains or gives up the trait selected, or steps further in.</summary>
    public void Use()
    {
        if (Traits is null)
        {
            return;
        }

        if (Selected is not Trait trait)
        {
            Move(1);
            return;
        }

        bool done = Traits.Trained(trait) ? Traits.Untrain(trait) : Traits.Train(trait);
        Sounds?.Play(done ? Sound.MenuSelect : Sound.MenuMove);
        Refresh();
    }

    /// <summary>Shows points gained while the page is up.</summary>
    public void Watch()
    {
        if (Traits is not null && Traits.Points != shownPoints)
        {
            Refresh();
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (!Stocked)
        {
            return;
        }

        IReadOnlyList<Trait> tree = Traits!.Of(Path);
        Color lit = GetThemeColor("brass", "Palette");
        Color dim = new(GetThemeColor("faint", "Palette"), 0.6f);

        // Up from a trait to the one that needs it, with one turn between them.
        for (int i = 0; i < places.Length; i++)
        {
            foreach (Trait needed in Traits.Info(tree[i]).Requires.Where(needed => Traits.Known(needed) && Traits.Known(tree[i])))
            {
                Vector2 from = places[tree.ToList().IndexOf(needed)];
                Vector2 to = places[i] + new Vector2(0, box.Y);
                float turn = (from.Y + to.Y) / 2;
                Color ink = Traits.Trained(needed) ? lit : dim;
                DrawLine(from, new Vector2(from.X, turn), ink, 2);
                DrawLine(new Vector2(from.X, turn), new Vector2(to.X, turn), ink, 2);
                DrawLine(new Vector2(to.X, turn), to, ink, 2);
            }
        }
    }

    private IReadOnlyList<TraitPath> Discovered()
        => Traits is null ? [] : [.. Enum.GetValues<TraitPath>().Where(path => Traits.Of(path).Any(Traits.Known))];

    // The places in the tree shown that have a trait to see.
    private IEnumerable<int> Filled()
    {
        IReadOnlyList<Trait> tree = Traits!.Of(Path);
        return Enumerable.Range(0, tree.Count).Where(index => Traits.Known(tree[index]));
    }

    private TraitInfo At(int index) => Traits!.Info(Traits.Of(Path)[index]);

    private int Lowest() => Filled().OrderBy(index => At(index).Tier).ThenBy(index => At(index).Branch == -branch ? 1 : 0).First();

    // The nearest trait up or down, on the branch last on where there is a choice.
    private int? Above(bool up)
    {
        int tier = At(place).Tier;
        return Filled()
            .Where(index => up ? At(index).Tier > tier : At(index).Tier < tier)
            .OrderBy(index => Math.Abs(At(index).Tier - tier))
            .ThenBy(index => At(index).Branch == -branch ? 1 : 0)
            .Select(index => (int?)index)
            .FirstOrDefault();
    }

    // The trait to the left or right nearest in height.
    private int? Beside(int step)
    {
        TraitInfo here = At(place);
        return Filled()
            .Where(index => Math.Sign(At(index).Branch - here.Branch) == Math.Sign(step))
            .OrderBy(index => Math.Abs(At(index).Tier - here.Tier))
            .ThenBy(index => Math.Abs(At(index).Branch - here.Branch))
            .Select(index => (int?)index)
            .FirstOrDefault();
    }

    private void Remember()
    {
        if (At(place).Branch is int side and not 0)
        {
            branch = side;
        }
    }

    private void Pick(TraitPath path)
    {
        Sounds?.Play(Sound.MenuMove);
        seen = path;
        branch = -1;
        Focus = TraitFocus.Paths;
        Refresh();
    }

    private void Point(int index)
    {
        if (Focus != TraitFocus.Tree || place != index)
        {
            Focus = TraitFocus.Tree;
            place = index;
            Remember();
            Refresh();
        }
    }

    private void Refresh()
    {
        if (Traits is null)
        {
            return;
        }

        shownPoints = Traits.Points;
        header.Text = shownPoints switch { 0 => "No trait points to spend.", 1 => "1 trait point to spend.", _ => $"{shownPoints} trait points to spend." };
        List<TraitPath> open = [.. Discovered()];
        empty.Visible = open.Count == 0;
        foreach (Control part in new Control[] { card, subject, standing, body, action })
        {
            part.Visible = open.Count > 0;
        }

        foreach (TraitPath path in Enum.GetValues<TraitPath>())
        {
            int trained = Traits.Of(path).Count(Traits.Trained);
            Button button = paths[(int)path];
            button.Visible = open.Contains(path);
            button.Position = new Vector2(Mathf.Round(52 + (Math.Max(open.IndexOf(path), 0) * 89.8f)), 68);
            button.Text = trained > 0 ? $"{path} ({trained})" : path.ToString();
            button.ThemeTypeVariation = path != Path ? "Button" : Focus == TraitFocus.Paths ? "Primary" : "RowSelected";
        }

        if (open.Count == 0)
        {
            Focus = TraitFocus.None;
            nodes.ForEach(node => node.Face.Visible = false);
        }
        else
        {
            if (!open.Contains(Path))
            {
                seen = open[0];
            }

            if (Focus == TraitFocus.Tree && !Filled().Contains(place))
            {
                place = Lowest();
            }

            IReadOnlyList<Trait> tree = Traits.Of(Path);
            for (int i = 0; i < nodes.Count; i++)
            {
                nodes[i].Face.Visible = Traits.Known(tree[i]);
                ShowNode(i, tree[i]);
            }

            if (Selected is Trait selected)
            {
                ShowTrait(selected);
            }
            else
            {
                ShowPath();
            }
        }

        QueueRedraw();
        Stepped?.Invoke();
    }

    private void ShowNode(int index, Trait trait)
    {
        (Button button, Label name, Label state) = nodes[index];
        TraitInfo info = Traits!.Info(trait);
        bool trained = Traits.Trained(trait);
        bool open = !trained && info.Requires.All(Traits.Trained);
        bool selected = Selected == trait;
        name.Text = info.Name;
        name.AddThemeColorOverride("font_color", GetThemeColor(trained ? "gold" : open ? "ink" : "faint", "Palette"));
        state.Text = trained ? "Trained" : !open ? "Locked" : info.Cost == 1 ? "1 point" : $"{info.Cost} points";
        state.AddThemeColorOverride("font_color", GetThemeColor(trained ? "good" : open && info.Cost <= Traits.Points ? "ink" : "faint", "Palette"));

        // Solid, unlike a panel, so the lines of the tree end at its edge.
        StyleBoxFlat face = (StyleBoxFlat)button.GetThemeStylebox("normal");
        face.BgColor = trained ? new Color(0.376f, 0.298f, 0.227f) : open ? new Color(0.275f, 0.224f, 0.314f) : new Color(0.141f, 0.122f, 0.169f);
        face.BorderColor = selected ? GetThemeColor("gold", "Palette") : trained ? GetThemeColor("brass", "Palette") : new Color(0.322f, 0.267f, 0.361f);
        face.SetBorderWidthAll(selected ? 2 : 1);
        face.SetExpandMarginAll(selected ? 1 : 0);
        button.QueueRedraw();
    }

    private void ShowPath()
    {
        subject.Text = Path.ToString();
        standing.Text = string.Empty;
        detail.Text = about[Path];
        needs.Visible = false;
        along.Visible = false;
        action.Visible = false;
        status.Text = string.Empty;
    }

    private void ShowTrait(Trait trait)
    {
        TraitInfo info = Traits!.Info(trait);
        bool trained = Traits.Trained(trait);
        bool open = info.Requires.All(Traits.Trained);
        string cost = info.Cost == 1 ? "Costs 1 point" : $"Costs {info.Cost} points";
        subject.Text = info.Name;
        standing.Text = (int)info.Path <= (int)TraitPath.Rogue ? $"{cost}. Counts as a {info.Path.ToString().ToLowerInvariant()}." : $"{cost}. Always counts.";
        detail.Text = info.Description;
        needs.Visible = info.Requires.Count > 0;
        string[] named = [.. info.Requires.Where(Traits.Known).Select(other => Traits.Info(other).Name)];
        string[] wanted = named.Length < info.Requires.Count ? [.. named, "something not yet learned"] : named;
        needs.Text = $"Needs {string.Join(" and ", wanted)}";
        needs.AddThemeColorOverride("font_color", GetThemeColor(open ? "good" : "bad", "Palette"));
        IReadOnlyList<Trait> dependents = trained ? Traits.Dependents(trait) : [];
        along.Visible = dependents.Count > 0;
        along.Text = $"Also gives up {string.Join(", ", dependents.Select(other => Traits.Info(other).Name))}.";
        status.Text = trained ? "Trained" : !open ? "Locked" : info.Cost > Traits.Points ? "Not enough points" : string.Empty;
        status.AddThemeColorOverride("font_color", GetThemeColor("gold", "Palette"));
        action.Visible = true;
        action.Text = trained ? "Untrain" : "Train";
        action.Disabled = !trained && !Traits.CanTrain(trait);
    }

    private (Button, Label, Label) Node(int index)
    {
        Vector2 corner = places[index] - new Vector2(box.X / 2, 0);
        Button button = new() { Name = $"Node{index}", Position = corner, FocusMode = FocusModeEnum.None };

        // One box of its own for every state, repainted as the trait stands.
        StyleBoxFlat face = new() { AntiAliasingSize = 0.35f };
        face.SetCornerRadiusAll(3);
        foreach (string state in new[] { "normal", "hover", "pressed" })
        {
            button.AddThemeStyleboxOverride(state, face);
        }

        // Pointed at only by moving the mouse, so one left resting there does not take the keys from the tab bar.
        button.GuiInput += input =>
        {
            if (input is InputEventMouseMotion)
            {
                Point(index);
            }
        };
        button.Pressed += () =>
        {
            Point(index);
            Use();
        };
        this.Add(button);
        button.Size = box;
        Label name = button.Add(new Label { Name = "Name", ThemeTypeVariation = "Strong", Position = new Vector2(0, 5), HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore });
        name.Size = new Vector2(box.X, 12);
        Label standingLine = button.Add(new Label { Name = "State", ThemeTypeVariation = "Small", Position = new Vector2(0, 18), HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore });
        standingLine.Size = new Vector2(box.X, 10);
        return (button, name, standingLine);
    }

    private void BuildCard()
    {
        card = this.Add(new PanelContainer { ThemeTypeVariation = "Card", Position = new Vector2(362, 92), Size = new Vector2(226, 224), MouseFilter = MouseFilterEnum.Ignore });
        subject = Text("TraitSubject", "Heading", new Vector2(372, 98), new Vector2(206, 16));
        standing = Text("TraitStanding", "Small", new Vector2(372, 116), new Vector2(206, 10));
        VBoxContainer lines = this.Add(new VBoxContainer { Position = new Vector2(372, 132), Size = new Vector2(206, 154), MouseFilter = MouseFilterEnum.Ignore });
        lines.AddThemeConstantOverride("separation", 6);
        body = lines;
        detail = lines.Add(new Label { Name = "TraitDetail", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        needs = lines.Add(new Label { Name = "TraitNeeds", ThemeTypeVariation = "Small", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        status = lines.Add(new Label { Name = "TraitStatus", ThemeTypeVariation = "Strong", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        along = lines.Add(new Label { Name = "TraitAlong", ThemeTypeVariation = "Small", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        action = this.Add(new Button { Name = "TraitAct", ThemeTypeVariation = "Primary", Position = new Vector2(372, 292), FocusMode = FocusModeEnum.None });
        action.Size = new Vector2(206, 18);
        action.Pressed += Use;
    }

    private Label Text(string name, string variation, Vector2 position, Vector2 size)
    {
        Label label = this.Add(new Label { Name = name, ThemeTypeVariation = variation, Position = position, MouseFilter = MouseFilterEnum.Ignore });
        label.Size = size;
        return label;
    }
}
