using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using MessagePack;
using static LevisEdit.Document.JsonUtils;

namespace LevisEdit.Document;


public static class DocumentJsonConverter
{
    private static readonly JsonSerializerOptions s_defaultSerializationOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };

    public static LevisDocument Read(string path, JsonSerializerOptions? options = null)
    {
        if (options is null)
            options = s_defaultSerializationOptions;
        LevisDocument.StorageFormat storageFormat;
        string json;
        if (Path.GetExtension(path) == ".json")
        {
            storageFormat = LevisDocument.StorageFormat.JSON;
            json = File.ReadAllText(path);
        }
        else
        {
            storageFormat = LevisDocument.StorageFormat.Binary;
            json = MessagePackSerializer.ConvertToJson(File.ReadAllBytes(path));
        }
        JsonObject root = AsObject(JsonNode.Parse(json), "document root");
        PageStyle pageStyle = JsonSerializer.Deserialize<PageStyle>(AsObject(GetRequired(root, "pageStyle"), "\"pageStyle\""), options)
            ?? throw new InvalidDataException("Missing or invalid page style information");
        ObservableCollection<IStyle> styles = GetJsonStyles(AsArray(GetRequired(root, "styles"), "\"styles\""), options);
        Dictionary<uint, IStyle> styleMap = new();
        foreach (IStyle style in styles)
            styleMap.Add(style.Id, style);
        // Ids of deleted styles must never be reused, so continue from the
        // largest id rather than from the number of styles.
        uint nextStyleId = styleMap.Count == 0 ? 0 : styleMap.Keys.Max() + 1;
        WordList words = GetJsonWords(AsArray(GetRequired(root, "words"), "\"words\""), styleMap);
        return new LevisDocument
        (
            path: path,
            storageFormat: storageFormat,
            pageStyle: pageStyle,
            styles: styles,
            styleMap: styleMap,
            nextStyleId: nextStyleId,
            words: words
        );
    }

    public static void Write(LevisDocument document, bool binaryJson = false, JsonSerializerOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(document, nameof(document));
        if (document.IsTemporary) throw new InvalidOperationException("Cannot write a temporary document to disk");
        if (options is null) options = s_defaultSerializationOptions;

        string json = new JsonObject()
        {
            ["pageStyle"] = JsonSerializer.SerializeToNode(document.PageStyle, options),
            ["styles"] = JsonSerializer.SerializeToNode(document.Styles, options),
            ["words"] = JsonifyWords(document)
        }.ToJsonString(options);

        if (binaryJson)
        {
            document.DiskStorageFormat = LevisDocument.StorageFormat.Binary;
            File.WriteAllBytes(document.Path, MessagePackSerializer.ConvertFromJson(json));
        }
        else
        {
            document.DiskStorageFormat = LevisDocument.StorageFormat.JSON;
            File.WriteAllText(document.Path, json);
        }
    }

    private static JsonArray JsonifyWords(LevisDocument document)
    {
        JsonArray words = [];
        foreach (IWord word in document.Words)
        {
            if (word is TextWord textWord)
            {
                long styleId;
                if (textWord.Style != null)
                    styleId = textWord.Style.Id;
                else
                    styleId = -1;
                words.Add(new JsonObject
                {
                    ["type"] = "text",
                    ["text"] = textWord.Text,
                    ["styleId"] = styleId
                });
            }
            else
                throw new NotSupportedException($"Cannot convert word of type {word.GetType().Name} to JSON");
        }
        return words;
    }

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

    private static WordList GetJsonWords(JsonArray jsonWords, Dictionary<uint, IStyle> styleMap)
    {
        WordList words = new();
        foreach (JsonNode? node in jsonWords)
        {
            JsonObject word = AsObject(node, "word");
            string type = GetRequired<string>(word, "type");
            if (type.Equals("text"))
            {
                if (word.Count != 3)
                    throw new InvalidDataException("Text word must have exactly the properties \"type\", \"text\" and \"styleId\"");
                string text = GetRequired<string>(word, "text");
                long styleId = GetRequired<long>(word, "styleId");
                if (styleId == -1)
                    words.Add(new TextWord(text));
                else if (styleId < 0 || styleId > uint.MaxValue || !styleMap.TryGetValue((uint)styleId, out IStyle? style))
                    throw new InvalidDataException($"Text word references unknown style id {styleId}");
                else if (style is not TextStyle textStyle)
                    throw new InvalidDataException($"Text word references style id {styleId} which is not a text style");
                else
                    words.Add(new TextWord(text, textStyle));
            }
            else
                throw new NotSupportedException($"Unknown word type: \"{type}\"");
        }
        return words;
    }
}
