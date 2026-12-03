namespace Markwardt.PixelSidescroller;

/// <summary>Reads whole numbers that Godot has written back out as fractions.</summary>
internal sealed class WholeNumberConverter : JsonConverter<int>
{
    /// <inheritdoc />
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        double value = reader.GetDouble();
        return value == Math.Truncate(value) ? (int)value : throw new JsonException($"{value} is not a whole number.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options) => writer.WriteNumberValue(value);
}
