using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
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
        using FileStream fs = File.OpenRead(path);
        LevisDocument document = Read(fs, options);
        document.Path = path;
        document.IsDirty = false;
        return document;
    }

    public static LevisDocument Read(Stream stream, JsonSerializerOptions? options = null)
    {
        if (options is null) options = s_defaultSerializationOptions;

        JsonObject root = AsObject(JsonNode.Parse(stream), "document root");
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
            pageStyle: pageStyle,
            styles: styles,
            styleMap: styleMap,
            nextStyleId: nextStyleId,
            words: words
        );
    }

    public static void Write(LevisDocument document, JsonSerializerOptions? options = null)
    {
        if (document.IsTemporary) throw new InvalidOperationException("Cannot write a temporary document to disk");
        using FileStream fs = File.Create(document.Path);
        using StreamWriter writer = new(fs);
        Write(document, writer, options);
    }

    public static void Write(LevisDocument document, StreamWriter writer, JsonSerializerOptions? options = null)
    {
        if (options is null) options = s_defaultSerializationOptions;

        string json = new JsonObject()
        {
            ["pageStyle"] = JsonSerializer.SerializeToNode(document.PageStyle, options),
            ["styles"] = JsonSerializer.SerializeToNode(document.Styles, options),
            ["words"] = JsonifyWords(document)
        }.ToJsonString(options);
        writer.Write(json);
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
