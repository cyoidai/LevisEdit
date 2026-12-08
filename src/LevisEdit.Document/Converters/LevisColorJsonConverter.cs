using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LevisEdit.Document.Converters;

public class LevisColorJsonConverter : JsonConverter<LevisColor>
{
    public override LevisColor Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException($"Failed to read {nameof(LevisColor)}: expected StartObject token");

        JsonConverter<Color> colorConverter = new ColorJsonConverter();

        string colorProperty = ConvertName(nameof(LevisColor.Color), options);
        string invertWhenDarkProperty = ConvertName(nameof(LevisColor.InvertWhenDark), options);

        Color color = new();
        bool invertWhenDark = false;

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
                return new LevisColor(color, invertWhenDark);
            if (reader.TokenType == JsonTokenType.PropertyName)
            {
                string? propertyName = reader.GetString();
                reader.Read();
                if (propertyName == colorProperty)
                    color = colorConverter.Read(ref reader, typeof(Color), options);
                else if (propertyName == invertWhenDarkProperty)
                    invertWhenDark = reader.GetBoolean();
                else
                    reader.Skip();
            }
        }
        throw new JsonException($"Failed to read {nameof(LevisColor)}: expected EndObject token");
    }

    public override void Write(Utf8JsonWriter writer, LevisColor value, JsonSerializerOptions options)
    {
        JsonConverter<Color> colorConverter = new ColorJsonConverter();

        writer.WriteStartObject();
        writer.WritePropertyName(ConvertName(nameof(LevisColor.Color), options));
        colorConverter.Write(writer, value.Color, options);
        writer.WriteBoolean(ConvertName(nameof(LevisColor.InvertWhenDark), options), value.InvertWhenDark);
        writer.WriteEndObject();
    }

    private static string ConvertName(string name, JsonSerializerOptions options)
    {
        return options.PropertyNamingPolicy?.ConvertName(name) ?? name;
    }
}
