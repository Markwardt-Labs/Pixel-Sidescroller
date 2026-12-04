namespace Markwardt.PixelSidescroller;

/// <summary>The wardrobe's choices of looks, which gear is no part of: which line is selected and what each is set to.</summary>
internal interface ICustomizer
{
    /// <summary>Gets the appearance as currently chosen.</summary>
    Appearance Appearance { get; }

    /// <summary>Gets the selected line.</summary>
    CustomizerField Selected { get; }

    /// <summary>Gets every line, in order.</summary>
    IReadOnlyList<CustomizerRow> Rows { get; }

    /// <summary>Starts choosing from an appearance, with the first line selected.</summary>
    /// <param name="appearance">The appearance now worn.</param>
    void Open(Appearance appearance);

    /// <summary>Selects a line.</summary>
    /// <param name="field">The line.</param>
    void Select(CustomizerField field);

    /// <summary>Moves the selection up or down, wrapping at the ends.</summary>
    /// <param name="step">Lines to move; negative is up.</param>
    void Move(int step);

    /// <summary>Moves the selected line to another choice, wrapping at the ends.</summary>
    /// <param name="step">Choices to move; negative goes back.</param>
    /// <returns>Whether the appearance changed.</returns>
    bool Change(int step);

    /// <summary>Sets the selected line to one of its choices.</summary>
    /// <param name="index">The choice's place, as in <see cref="CustomizerRow.Index"/>; ignored when there is no such choice.</param>
    /// <returns>Whether the appearance changed.</returns>
    bool Pick(int index);

    /// <summary>Acts on the selected line: picks everything at random, or takes its next choice.</summary>
    void Accept();
}

/// <inheritdoc cref="ICustomizer" />
internal sealed class Customizer(IPalette palette) : ICustomizer
{
    private readonly Random random = new();

    /// <inheritdoc />
    public Appearance Appearance { get; private set; } = new();

    /// <inheritdoc />
    public CustomizerField Selected { get; private set; }

    /// <inheritdoc />
    public IReadOnlyList<CustomizerRow> Rows =>
    [
        Row(CustomizerField.Body, "Body", Appearance.Body),
        Row(CustomizerField.OutfitColor, "Outfit color", Appearance.OutfitColor, palette.Of),
        Row(CustomizerField.TrimColor, "Trim color", Appearance.TrimColor, palette.Of),
        Row(CustomizerField.Skin, "Skin", Appearance.Skin, palette.Of),
        Row(CustomizerField.Hair, "Hairstyle", Appearance.Hair),
        Row(CustomizerField.HairColor, "Hair color", Appearance.HairColor, palette.Of),
        new CustomizerRow { Field = CustomizerField.Randomize, Label = "Randomize" },
    ];

    /// <inheritdoc />
    public void Open(Appearance appearance)
    {
        Appearance = appearance;
        Selected = CustomizerField.Body;
    }

    /// <inheritdoc />
    public void Select(CustomizerField field) => Selected = field;

    /// <inheritdoc />
    public void Move(int step) => Selected = Cycle(Selected, step);

    /// <inheritdoc />
    public bool Change(int step)
    {
        Appearance before = Appearance;
        Appearance = Selected switch
        {
            CustomizerField.Body => before with { Body = Cycle(before.Body, step) },
            CustomizerField.OutfitColor => before with { OutfitColor = Cycle(before.OutfitColor, step) },
            CustomizerField.TrimColor => before with { TrimColor = Cycle(before.TrimColor, step) },
            CustomizerField.Skin => before with { Skin = Cycle(before.Skin, step) },
            CustomizerField.Hair => before with { Hair = Cycle(before.Hair, step) },
            CustomizerField.HairColor => before with { HairColor = Cycle(before.HairColor, step) },
            _ => before,
        };

        return Appearance != before;
    }

    /// <inheritdoc />
    public bool Pick(int index)
    {
        CustomizerRow row = Rows[(int)Selected];
        return index >= 0 && index < row.Count && index != row.Index && Change(index - row.Index);
    }

    /// <inheritdoc />
    public void Accept()
    {
        if (Selected == CustomizerField.Randomize)
        {
            Appearance = Appearance with
            {
                Body = AnyOf<BodyType>(),
                OutfitColor = AnyOf<ClothColor>(),
                TrimColor = AnyOf<ClothColor>(),
                Skin = AnyOf<SkinTone>(),
                Hair = AnyOf<HairStyle>(),
                HairColor = AnyOf<HairColor>(),
            };
        }
        else
        {
            Change(1);
        }
    }

    private CustomizerRow Row<T>(CustomizerField field, string label, T value)
        where T : struct, Enum
    {
        T[] values = Enum.GetValues<T>();
        return new() { Field = field, Label = label, Value = value.ToString(), Index = Array.IndexOf(values, value), Count = values.Length };
    }

    private CustomizerRow Row<T>(CustomizerField field, string label, T value, Func<T, Color> color)
        where T : struct, Enum
        => Row(field, label, value) with { Swatch = color(value), Swatches = [.. Enum.GetValues<T>().Select(color)] };

    private T Cycle<T>(T value, int step)
        where T : struct, Enum
    {
        T[] values = Enum.GetValues<T>();
        return values[Mathf.PosMod(Array.IndexOf(values, value) + step, values.Length)];
    }

    private T AnyOf<T>()
        where T : struct, Enum
    {
        T[] values = Enum.GetValues<T>();
        return values[random.Next(values.Length)];
    }
}
