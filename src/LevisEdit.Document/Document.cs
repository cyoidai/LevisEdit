using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using MessagePack;

namespace LevisEdit.Document;

/// <summary>
/// This class is the in-memory representation of a Levis document.
/// </summary>
public class LevisDocument
{
    private bool _isTemporary;
    private string _path;
    private bool _isDirty;
    private readonly WordList _words = new();
    private readonly ObservableCollection<IStyle> _styleList = new();
    private readonly Dictionary<uint, IStyle> _styleMap = new();
    private uint _styleIdCounter = 0;
    public enum StorageFormat { Binary, JSON }
    private StorageFormat _storageFormat;

    /// <summary>
    /// Creates a new blank temporary Levis document.
    /// </summary>
    public LevisDocument(bool includeDefaultStyles = false)
    {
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

    public void AppendWord(IWord word)
    {
        _words.Add(word);
    }

    /// <summary>
    /// Adds a style to this document for future use.
    /// </summary>
    /// <param name="style">Style to add</param>
    public void AddStyle(IStyle style)
    {
        uint styleId = _styleIdCounter++;
        style.Id = styleId;
        _styleMap.Add(style.Id, style);
        _styleList.Add(style);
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
        if (!_styleMap.ContainsKey(style.Id))
            throw new ArgumentException($"Cannot remove style \"{style.Name}\": style is not managed by this document");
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

    /// <summary>
    /// Helper functions to turn a JSON string into a document
    /// </summary>
    private void GetJsonStyles(JsonArray styles)
    {
        _styleList.Clear();

        foreach (JsonNode? style in styles)
        {
            IStyle? result = style!.Deserialize<IStyle>();

            if (result != null)
            {
                if (!_styleMap.ContainsKey(result.Id))
                {
                    _styleMap.Add(result.Id, result);
                    _styleList.Add(result);
                    _styleIdCounter++;
                }
            }
        }
    }

    private void GetJsonWords(JsonArray words)
    {
        _words.Clear();

        foreach (JsonNode? word in words)
        {
            if (word!["type"]!.GetValue<string>().Equals("text"))
            {
                string text = word["text"]!.GetValue<string>();
                long styleId = word["styleId"]!.GetValue<long>();
                if (styleId < 0)
                    _words.Add(new TextWord(text));
                else
                    _words.Add(new TextWord(text,(TextStyle)_styleMap[(uint)styleId]));
            }
            else
                throw new NotSupportedException($"Unknown type: {word.GetType().Name}");
        }
    }

    private void DeJsonifyDocument(string json)
    {
        JsonObject root = JsonNode.Parse(json)!.AsObject();

        GetJsonStyles(root["styles"]!.AsArray());
        GetJsonWords(root["words"]!.AsArray());
    }
    /// <summary>
    /// Helper functions to turn the document object into a JSON string
    /// </summary>
    private void JsonifyStyles(JsonObject root, JsonSerializerOptions options)
    {
        root["styles"] = JsonSerializer.SerializeToNode(
            _styleList,
            options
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
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var root = new JsonObject();

        JsonifyStyles(root, options);
        JsonifyWords(root);
        return root.ToJsonString(options);
    }

    /// <summary>
    /// Writes the current content of the document to <see cref="Path"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown if the document is marked temporary.
    /// </exception>
    public void Write()
    {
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
            File.WriteAllBytes(_path,MessagePackSerializer.ConvertFromJson(JsonifyDocument()));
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
    /// This event is invoked whenever a redrawing of the document is required.
    /// </summary>
    public event EventHandler<EventArgs>? ContentChanged;

    private void AddDefaultStyles()
    {
        foreach (TextStyle style in TextStyle.DefaultStyles())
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
}
