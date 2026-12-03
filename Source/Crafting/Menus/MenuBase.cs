namespace Markwardt.PixelSidescroller;

/// <summary>A list of lines with one highlighted.</summary>
internal interface IMenu
{
    /// <summary>Gets the heading.</summary>
    string Title { get; }

    /// <summary>Gets a line shown under the heading.</summary>
    string Header { get; }

    /// <summary>Gets what the last choice led to.</summary>
    string Status { get; }

    /// <summary>Gets the lines, in order.</summary>
    IReadOnlyList<MenuRow> Rows { get; }

    /// <summary>Gets the highlighted line.</summary>
    int Selected { get; }

    /// <summary>Starts afresh at the first line.</summary>
    void Open();

    /// <summary>Highlights a line.</summary>
    /// <param name="index">Its index; ignored when there is no such line.</param>
    void Select(int index);

    /// <summary>Moves the highlight, wrapping at the ends.</summary>
    /// <param name="step">Lines to move; negative is up.</param>
    void Move(int step);

    /// <summary>Chooses the highlighted line.</summary>
    /// <returns>Whether the menu stays open.</returns>
    bool Accept();
}

/// <inheritdoc cref="IMenu" />
internal abstract class MenuBase : IMenu
{
    /// <inheritdoc />
    public abstract string Title { get; }

    /// <inheritdoc />
    public virtual string Header => string.Empty;

    /// <inheritdoc />
    public string Status { get; private set; } = string.Empty;

    /// <inheritdoc />
    public abstract IReadOnlyList<MenuRow> Rows { get; }

    /// <inheritdoc />
    public int Selected { get; private set; }

    /// <inheritdoc />
    public virtual void Open()
    {
        Selected = 0;
        Status = string.Empty;
    }

    /// <inheritdoc />
    public void Select(int index)
    {
        if (index >= 0 && index < Rows.Count)
        {
            Selected = index;
        }
    }

    /// <inheritdoc />
    public void Move(int step) => Selected = Rows.Count > 0 ? Mathf.PosMod(Selected + step, Rows.Count) : 0;

    /// <inheritdoc />
    public bool Accept()
    {
        if (Rows.Count == 0)
        {
            return true;
        }

        MenuRow row = Rows[Math.Min(Selected, Rows.Count - 1)];
        if (!row.Enabled)
        {
            Status = "You cannot do that yet.";
            return true;
        }

        if (row.Choose is null)
        {
            return false;
        }

        Status = row.Choose();

        // Choosing can change how many lines there are.
        Selected = Math.Max(Math.Min(Selected, Rows.Count - 1), 0);
        return !row.Closes;
    }

    /// <summary>Lists what a cost calls for against what is carried.</summary>
    /// <param name="workshop">Names and pictures the materials.</param>
    /// <param name="satchel">What is carried.</param>
    /// <param name="cost">How many of each material.</param>
    /// <returns>One entry for each material.</returns>
    protected IReadOnlyList<MenuNeed> Needs(IWorkshop workshop, ISatchel satchel, IReadOnlyDictionary<string, int> cost)
        => [.. cost.Select(pair => new MenuNeed { Name = workshop.Book.Items[pair.Key].Name, Icon = workshop.Book.Items[pair.Key].Icon, Have = satchel.Count(pair.Key), Need = pair.Value })];
}
