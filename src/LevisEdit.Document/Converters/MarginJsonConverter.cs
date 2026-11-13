using System.Text.Json;
using System.Text.Json.Serialization;

namespace LevisEdit.Document.Converters;

public class MarginJsonConverter : JsonConverter<Margin>
{
    public override Margin Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException($"Failed to read {nameof(Margin)}: expected StartObject token");

        string topName = ConvertName(nameof(Margin.Top), options);
        string bottomName = ConvertName(nameof(Margin.Bottom), options);
        string leftName = ConvertName(nameof(Margin.Left), options);
        string rightName = ConvertName(nameof(Margin.Right), options);

        double top = 0;
        double bottom = 0;
        double left = 0;
        double right = 0;

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
                return new Margin(top, bottom, left, right);
            if (reader.TokenType == JsonTokenType.PropertyName)
            {
                string? propertyName = reader.GetString();
                reader.Read();
                if (propertyName == topName)
                    top = reader.GetDouble();
                else if (propertyName == bottomName)
                    bottom = reader.GetDouble();
                else if (propertyName == leftName)
                    left = reader.GetDouble();
                else if (propertyName == rightName)
                    right = reader.GetDouble();
                else
                    reader.Skip();
            }
        }
        throw new JsonException($"Failed to read {nameof(Margin)}: expected EndObject token");
    }

    public override void Write(Utf8JsonWriter writer, Margin value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber(ConvertName(nameof(Margin.Top), options), value.Top);
        writer.WriteNumber(ConvertName(nameof(Margin.Bottom), options), value.Bottom);
        writer.WriteNumber(ConvertName(nameof(Margin.Left), options), value.Left);
        writer.WriteNumber(ConvertName(nameof(Margin.Right), options), value.Right);
        writer.WriteEndObject();
    }

    private static string ConvertName(string name, JsonSerializerOptions options)
    {
        return options.PropertyNamingPolicy?.ConvertName(name) ?? name;
    }
}
