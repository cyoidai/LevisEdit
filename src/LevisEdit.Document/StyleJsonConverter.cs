using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using MessagePack;
using static LevisEdit.Document.JsonUtils;

namespace LevisEdit.Document;

public class StyleJsonConverter
{
    private static readonly JsonSerializerOptions s_defaultSerializationOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };
    
    private static ObservableCollection<IStyle> GetJsonStyles(JsonArray jsonStyles, JsonSerializerOptions options)
    {
        ObservableCollection<IStyle> styles = [];
        foreach (JsonNode? style in jsonStyles)
        {
            styles.Add(AsObject(style, "style").Deserialize<IStyle>(options)
                       ?? throw new InvalidDataException("Style deserialized to null"));
        }
        return styles;
    }
    
    public static ObservableCollection<IStyle> Read(string path, JsonSerializerOptions? options = null)
    {
        if (options is null)
            options = s_defaultSerializationOptions;
        LevisDocument.StorageFormat storageFormat;
        string json;
        json = MessagePackSerializer.ConvertToJson(File.ReadAllBytes(path));
        
        JsonObject root = AsObject(JsonNode.Parse(json), "document root");
        
        return GetJsonStyles(AsArray(GetRequired(root, "styles"), "\"styles\""), options);
    }
    
    public static void Write(LevisDocument document, string path, JsonSerializerOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(document, nameof(document));
        if (options is null) options = s_defaultSerializationOptions;

        string json = new JsonObject()
        {
            ["styles"] = JsonSerializer.SerializeToNode(document.Styles, options)
        }.ToJsonString(options);
        
        File.WriteAllBytes(path+Path.GetFileNameWithoutExtension(document.FileName)+".style", MessagePackSerializer.ConvertFromJson(json));
        
    }
}