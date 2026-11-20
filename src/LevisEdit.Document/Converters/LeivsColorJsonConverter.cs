using System.Text.Json;
using System.Text.Json.Serialization;

namespace LevisEdit.Document.Converters;

public class LevisColorJsonConverter : JsonConverter<LevisColor>
{
    public override LevisColor Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        throw new NotImplementedException();
    }

    public override void Write(Utf8JsonWriter writer, LevisColor value, JsonSerializerOptions options)
    {
        throw new NotImplementedException();
    }
}
