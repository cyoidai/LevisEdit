using System.Buffers.Text;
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
        string json;
        if (Path.GetExtension(path) == ".json")
        {
            json = File.ReadAllText(path);
        }
        else
        {
            json = MessagePackSerializer.ConvertToJson(File.ReadAllBytes(path));
        }
        JsonObject root = AsObject(JsonNode.Parse(json), "document root");
        if (root.Count != 3)
            throw new InvalidDataException("Document must have exactly the properties \"pageStyle\", \"styles\" and \"words\"");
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
            File.WriteAllBytes(document.Path, MessagePackSerializer.ConvertFromJson(json));
        else
            File.WriteAllText(document.Path, json);
    }

    private static JsonArray JsonifyWords(LevisDocument document)
    {
        JsonArray words = [];
        foreach (IWord word in document.Words)
        {
            long styleId;
            if (word.Style is null)
                styleId = -1;
            else
                styleId = word.Style.Id;

            if (word is TextWord textWord)
            {
                words.Add(new JsonObject
                {
                    ["type"] = "text",
                    ["text"] = textWord.Text,
                    ["styleId"] = styleId
                });
            }
            else if (word is TemporaryImageWord imageWord)
            {
                byte[] bytes;
                BinaryReader reader = imageWord.Bytes
                    ?? throw new NotSupportedException("Cannot serialize an empty image"); ;
                using (reader)
                {
                    bytes = reader.ReadBytes(imageWord.Size);
                }
                words.Add(new JsonObject
                {
                    ["type"] = "image",
                    ["data"] = Convert.ToBase64String(bytes),
                    ["mimeType"] = imageWord.MimeType,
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
            long styleId = GetRequired<long>(word, "styleId");

            // -1 means the word has no style
            IStyle? style = null;
            if (styleId != -1 && (styleId < 0 || styleId > uint.MaxValue || !styleMap.TryGetValue((uint)styleId, out style)))
                throw new InvalidDataException($"Found a word that references an unknown style id");

            if (type == "text")
            {
                if (word.Count != 3)
                    throw new InvalidDataException("Text word must have exactly the properties \"type\", \"text\" and \"styleId\"");
                string text = GetRequired<string>(word, "text");
                if (styleId == -1)
                    words.Add(new TextWord(text));
                else if (style is not TextStyle textStyle)
                    throw new InvalidDataException($"Text word references style id {styleId} which is not a text style");
                else
                    words.Add(new TextWord(text, textStyle));
            }
            else if (type == "image")
            {
                byte[] data = Convert.FromBase64String(GetRequired<string>(word, "data"));
                string mimeType = GetRequired<string>(word, "mimeType");
                if (style is null || style is not ImageStyle)
                    throw new InvalidDataException("Image words must reference a valid style");
                words.Add(new TemporaryImageWord(data, mimeType, (ImageStyle)style));
            }
            else
                throw new NotSupportedException($"Unknown word type: \"{type}\"");
        }
        return words;
    }
}
