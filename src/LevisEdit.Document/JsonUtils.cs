using System.Text.Json;
using System.Text.Json.Nodes;

namespace LevisEdit.Document;

public static class JsonUtils
{
    /// <summary>
    /// Gets a required property from a JSON object, throwing if it is missing
    /// or null.
    /// </summary>
    public static JsonNode GetRequired(JsonObject obj, string key)
        => obj[key] ?? throw new InvalidDataException($"Missing required property \"{key}\"");

    /// <summary>
    /// Gets a required property from a JSON object as a value of type
    /// <typeparamref name="T"/>, throwing if it is missing or of another type.
    /// </summary>
    public static T GetRequired<T>(JsonObject obj, string key)
    {
        if (GetRequired(obj, key) is JsonValue value && value.TryGetValue(out T? result))
            return result;
        throw new InvalidDataException($"Property \"{key}\" is not of type {typeof(T).Name}");
    }

    public static JsonObject AsObject(JsonNode? node, string description)
        => node as JsonObject ?? throw new InvalidDataException($"Expected {description} to be a JSON object");

    public static JsonArray AsArray(JsonNode node, string description)
        => node as JsonArray ?? throw new InvalidDataException($"Expected {description} to be a JSON array");

    public static string ConvertPropertyName(string propertyName, JsonSerializerOptions options)
        => options.PropertyNamingPolicy?.ConvertName(propertyName) ?? propertyName;
}
