using System.Drawing;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LevisEdit.Document.Converters;

/// <summary>
/// Serializes a <see cref="Color"/> as an "#AARRGGBB" hex string. The default
/// serializer writes every read-only property of <see cref="Color"/> and is
/// unable to read any of them back.
/// </summary>
public class ColorJsonConverter : JsonConverter<Color>
{
    public override Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return Color.Empty;
        if (reader.TokenType == JsonTokenType.String)
        {
            string value = reader.GetString()!;
            if (value.Length != 9 || value[0] != '#'
                || !uint.TryParse(value.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint argb))
                throw new JsonException($"Invalid color: expected a string of the form \"#AARRGGBB\"");
            return Color.FromArgb(unchecked((int)argb));
        }
        throw new JsonException($"Unable to deserialize {nameof(Color)}: expected either a string or null token, got ${reader.TokenType} instead");
    }

    public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options)
    {
        if (value.IsEmpty)
            writer.WriteNullValue();
        else
            writer.WriteStringValue($"#{value.ToArgb():X8}");
    }
}
