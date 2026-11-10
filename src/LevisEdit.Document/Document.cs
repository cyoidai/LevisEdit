using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using MessagePack;

namespace LevisEdit.Document;

/// <summary>
/// This class is the in-memory representation of a Levis document.
/// </summary>
public class LevisDocument
{
    private readonly int _ownerThreadId;
    private bool _isTemporary;
    private string _path;
    private bool _isDirty;
    private readonly WordList _words = new();
    private readonly ObservableCollection<IStyle> _styleList = new();
    private readonly Dictionary<uint, IStyle> _styleMap = new();
    private uint _styleIdCounter = 0;
    public enum StorageFormat { Binary, JSON }
    private StorageFormat _storageFormat;
    private PageStyle _pageStyle = new();

    /// <summary>
    /// Creates a new blank temporary Levis document.
    /// </summary>
    public LevisDocument(bool includeDefaultStyles = false)
    {
        _ownerThreadId = Environment.CurrentManagedThreadId;
        _isTemporary = true;
        _path = $"/fake/path/Untitled.levis";
        _isDirty = true;
        _storageFormat = StorageFormat.Binary;
        RegisterHandlers();
        if (includeDefaultStyles)
            AddDefaultStyles();
    }

    /// <summary>
    /// Opens an existing Levis document from disk.
    /// </summary>
    /// <param name="path">Path to file</param>
    public LevisDocument(string path)
    {
        _ownerThreadId = Environment.CurrentManagedThreadId;
        _isTemporary = false;
        _path = path;
        _isDirty = false;
        if (System.IO.Path.GetExtension(_path) == ".json")
        {
            _storageFormat = StorageFormat.JSON;
            DeJsonifyDocument(File.ReadAllText(_path));
        }
        else
        {
            _storageFormat = StorageFormat.Binary;
            DeJsonifyDocument(MessagePackSerializer.ConvertToJson(File.ReadAllBytes(_path)));
        }
        RegisterHandlers();
    }

    private void RegisterHandlers()
    {
        _words.Changed += (object? sender, EventArgs eventArgs) =>
        {
            if (!_isDirty)
            {
                _isDirty = true;
                IsDirtyChanged?.Invoke(this, _isDirty);
            }
            ContentChanged?.Invoke(this, eventArgs);
        };
    }

    /// <summary>
    /// Adds a style to this document for future use.
    /// </summary>
    /// <param name="style">Style to add</param>
    public void AddStyle(IStyle style)
    {
        VerifyThread();
        uint styleId = _styleIdCounter++;
        style.Id = styleId;
        _styleMap.Add(style.Id, style);
        _styleList.Add(style);
        style.PropertyChanged += OnStylePropertyChanged;
    }

    /// <summary>
    /// Removes a style from the document. Existing words which use this style
    /// will have their style properties set to null.
    /// </summary>
    /// <param name="style">Style to remove</param>
    /// <exception cref="ArgumentException">
    /// Thrown if the given style is not managed by this document instance.
    /// </exception>
    public void RemoveStyle(IStyle style)
    {
        VerifyThread();
        if (!_styleMap.ContainsKey(style.Id))
            throw new ArgumentException($"Cannot remove style \"{style.Name}\": style is not managed by this document");
        style.PropertyChanged -= OnStylePropertyChanged;
        _words.RemoveStyle(style);
        _styleList.Remove(style);
        _styleMap.Remove(style.Id);
    }

    /// <summary>
    /// Gets the styles possessed by this document.
    /// </summary>
    public ObservableCollection<IStyle> Styles => _styleList;
    public WordList Words => _words;

    /// <summary>
    /// The document is "dirty" whenever modifications are made to the document.
    /// This is returned to false when <see cref="Write"/> is called. Temporary
    /// documents are always dirty.
    /// </summary>
    public bool IsDirty => _isDirty;

    /// <summary>
    /// A temporary document describes an open document with an unset path. To
    /// mark a document no longer temporary, set a value for <see cref="Path"/>.
    /// </summary>
    public bool IsTemporary => _isTemporary;

    /// <summary>
    /// Gets or sets the absolute path of the file on disk.
    /// <para>
    /// Temporary documents are given a dummy path so that document instances
    /// can still be compared with each other even if they don't actually exist.
    /// Additionally, upon setting a new path the document will no longer be
    /// marked temporary.
    /// </para>
    /// </summary>
    public string Path
    {
        get => _path;
        set
        {
            VerifyThread();
            if (value != _path)
            {
                _path = value;
                _isTemporary = false;
                PathChanged?.Invoke(this, _path);
            }
        }
    }
    /// <summary>
    /// Gets the filename for this document on disk. This is simply an alias of
    /// calling <see cref="System.IO.Path.GetFileName"/> on <see cref="Path"/>.
    /// </summary>
    public string FileName => System.IO.Path.GetFileName(_path);

    /// <summary>
    /// Gets or sets the storage format to use when reading and writing to disk.
    /// </summary>
    public StorageFormat DiskStorageFormat
    {
        get => _storageFormat;
        set => _storageFormat = value;
    }

    public PageStyle PageStyle
    {
        get => _pageStyle;
        set => _pageStyle = value;
    }

    /// <summary>
    /// Helper functions to turn a JSON string into a document
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };

    /// <summary>
    /// Gets a required property from a JSON object, throwing if it is missing
    /// or null.
    /// </summary>
    private static JsonNode GetRequired(JsonObject obj, string key)
        => obj[key] ?? throw new InvalidDataException($"Missing required property \"{key}\"");

    /// <summary>
    /// Gets a required property from a JSON object as a value of type
    /// <typeparamref name="T"/>, throwing if it is missing or of another type.
    /// </summary>
    private static T GetRequired<T>(JsonObject obj, string key)
    {
        if (GetRequired(obj, key) is JsonValue value && value.TryGetValue(out T? result))
            return result;
        throw new InvalidDataException($"Property \"{key}\" is not of type {typeof(T).Name}");
    }

    private static JsonObject AsObject(JsonNode? node, string description)
        => node as JsonObject ?? throw new InvalidDataException($"Expected {description} to be a JSON object");

    private static JsonArray AsArray(JsonNode node, string description)
        => node as JsonArray ?? throw new InvalidDataException($"Expected {description} to be a JSON array");

    private void GetJsonStyles(JsonArray styles)
    {
        foreach (JsonNode? style in styles)
        {
            IStyle result = AsObject(style, "style").Deserialize<IStyle>(JsonOptions)
                ?? throw new InvalidDataException("Style deserialized to null");

            if (!_styleMap.TryAdd(result.Id, result))
                throw new InvalidDataException($"Duplicate style id {result.Id}");
            _styleList.Add(result);
        }

        // Ids of deleted styles must never be reused, so continue from the
        // largest id rather than from the number of styles.
        _styleIdCounter = _styleMap.Count == 0 ? 0 : _styleMap.Keys.Max() + 1;
    }

    private void GetJsonWords(JsonArray words)
    {
        _words.Clear();

        foreach (JsonNode? node in words)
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
                    _words.Add(new TextWord(text));
                else if (styleId < 0 || styleId > uint.MaxValue || !_styleMap.TryGetValue((uint)styleId, out IStyle? style))
                    throw new InvalidDataException($"Text word references unknown style id {styleId}");
                else if (style is not TextStyle textStyle)
                    throw new InvalidDataException($"Text word references style id {styleId} which is not a text style");
                else
                    _words.Add(new TextWord(text, textStyle));
            }
            else
                throw new NotSupportedException($"Unknown word type: \"{type}\"");
        }
    }

    private void DeJsonifyDocument(string json)
    {
        JsonObject root = AsObject(JsonNode.Parse(json), "document root");
        _pageStyle =
            JsonSerializer.Deserialize<PageStyle>(AsObject(GetRequired(root, "pageStyle"), "\"pageStyle\""))
            ?? throw new InvalidDataException("Missing or invalid page style information");
        GetJsonStyles(AsArray(GetRequired(root, "styles"), "\"styles\""));
        GetJsonWords(AsArray(GetRequired(root, "words"), "\"words\""));
    }
    /// <summary>
    /// Helper functions to turn the document object into a JSON string
    /// </summary>
    private void JsonifyStyles(JsonObject root)
    {
        root["styles"] = JsonSerializer.SerializeToNode(
            _styleList,
            JsonOptions
        );
    }

    private void JsonifyWords(JsonObject root)
    {
        var words = new JsonArray();

        foreach (IWord word in _words)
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
                throw new NotSupportedException($"Unable to jsonify word of type {word.GetType().Name}");
        }
        root["words"] = words;
    }

    private string JsonifyDocument()
    {
        JsonObject root = new()
        {
            ["pageStyle"] = JsonSerializer.SerializeToNode(_pageStyle, JsonOptions)
        };
        JsonifyStyles(root);
        JsonifyWords(root);
        return root.ToJsonString(JsonOptions);
    }

    /// <summary>
    /// Writes the current content of the document to <see cref="Path"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown if the document is marked temporary.
    /// </exception>
    public void Write()
    {
        VerifyThread();
        if (_isTemporary)
            throw new InvalidOperationException("Cannot write a temporary document to disk");

        if (System.IO.Path.GetExtension(_path) == ".json")
        {
            _storageFormat = StorageFormat.JSON;
            File.WriteAllText(_path, JsonifyDocument());
        }
        else
        {
            _storageFormat = StorageFormat.Binary;
            File.WriteAllBytes(_path, MessagePackSerializer.ConvertFromJson(JsonifyDocument()));
        }
        if (_isDirty)
        {
            _isDirty = false;
            IsDirtyChanged?.Invoke(this, _isDirty);
        }
    }

    public event EventHandler<bool>? IsDirtyChanged;
    public event EventHandler<string>? PathChanged;
    /// <summary>
    /// This event is invoked whenever the content is the document is modified.
    /// </summary>
    public event EventHandler<EventArgs>? ContentChanged;
    public event EventHandler<IStyle>? StyleModified;

    private void OnStylePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        StyleModified?.Invoke(this, (IStyle)sender!);
    }

    /// <summary>
    /// Returns a list containing pre-made styles.
    /// </summary>
    /// <returns></returns>
    public static List<IStyle> GetDefaultStyles()
    {
        return
        [
            new TextStyle("Paragraph"),
            new TextStyle("Title")
            {
                FontSize = 48.0,
                TextAlignment = TextAlignment.Center,
                IsBold = true
            },
            new TextStyle("Subtitle")
            {
                FontSize = 24.0,
                TextAlignment = TextAlignment.Center,
                IsItalic = true
            },
            new TextStyle("Chapter")
            {
                FontSize = 32.0,
                IsBold = true
            },
            new TextStyle("Heading 1")
            {
                FontSize = 24.0,
                IsBold = true
            },
            new TextStyle("Heading 2")
            {
                FontSize = 16.0,
                IsBold = true
            },
            new TextStyle("Heading 3")
            {
                FontSize = 14.0
            }
        ];
    }

    private void AddDefaultStyles()
    {
        foreach (IStyle style in GetDefaultStyles())
            AddStyle(style);
    }

    /// <inheritdoc cref="WordList.Text"/>
    public string Text
    {
        get => _words.Text;
        set => _words.Text = value;
    }
    /// <inheritdoc cref="WordList.Text"/>
    public override string ToString() => _words.Text;

    private void VerifyThread()
    {
        if (Environment.CurrentManagedThreadId != _ownerThreadId)
            throw new InvalidOperationException(
                "This object can only be accessed from its initializing thread.");
    }
}
