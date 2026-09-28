using System.Collections.ObjectModel;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LevisEdit.Document;

/// <summary>
/// This class is the in-memory representation of a Levis document.
/// </summary>
public class LevisDocument
{
    private bool _isTemporary;
    private string _path;
    private bool _isDirty;
    private readonly List<IWord> _words = new();
    private readonly ObservableCollection<IStyle> _styleList = new();
    private readonly Dictionary<uint, IStyle> _styleMap = new();
    private uint _styleIdCounter = 0;
    private static uint s_bufferCounter = 0;
    public enum StorageFormat { Binary, JSON }
    private StorageFormat _storageFormat;

    /// <summary>
    /// Creates a new blank temporary Levis document.
    /// </summary>
    public LevisDocument()
    {
        _isTemporary = true;
        _path = $"/fake/path/Untitled-{s_bufferCounter++}.levis";
        _isDirty = true;
        _storageFormat = StorageFormat.Binary;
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
        if (System.IO.Path.GetExtension(path) == ".json")
            _storageFormat = StorageFormat.JSON;
        else
            _storageFormat = StorageFormat.Binary;
        Read();
    }

    public void AppendWord(IWord word)
    {
        _words.Add(word);
        TextChanged?.Invoke(this, EventArgs.Empty);
    }

    public void AddStyle(IStyle style)
    {
        uint styleId = _styleIdCounter++;
        style.Id = styleId;
        _styleMap.Add(style.Id, style);
        _styleList.Add(style);
    }

    /// <summary>
    /// Gets the styles possessed by this document.
    /// </summary>
    public IReadOnlyCollection<IStyle> Styles => _styleMap.Values;

    public IReadOnlyCollection<IWord> Words => _words;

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
    private static ObservableCollection<IStyle> GetJsonStyles(string json)
    {
        ObservableCollection<IStyle> results = new();
        foreach (string s in Regex.Split(json,@"(?<=}),(?={)"))
        {
            results.Add(JsonSerializer.Deserialize<TextStyle>(s));
        }
        return results;
    }

    private static TextStyle GetStyleByName(string name, ObservableCollection<IStyle> styles)
    {
        foreach (TextStyle s in styles)
        {
            if (s.Name == name)
            {
                return s;
            }
        }
        return null;
    }

    private static List<IWord> GetJsonWords(string json,ObservableCollection<IStyle> styles)
    {
        List<IWord> results = new();
        foreach (string s in Regex.Split(json, @"(?<=}),(?={)"))
        {
            var temp=s.Replace("{","").Replace("}","");
            var temps = temp.Split(":");
            results.Add(new TextWord(temps[1].Substring(1, temps[1].Length - 2-",\"styleName\"".Length),GetStyleByName(temps[2].Replace("\"",""),styles)));
        }

        return results;
    }

    private static LevisDocument DeJsonifyDocument(string json)
    {
        json=json.Replace("\n", "").Replace("\r", "").Replace("\t", "");
        LevisDocument document = new LevisDocument();
        ObservableCollection<IStyle> styles = GetJsonStyles(json.Substring(json.IndexOf("\"styles\""),json.IndexOf("\"words\"")-json.IndexOf("\"styles\"")-2).Replace("\"styles\":","").Replace("[","").Replace("]",""));
        List<IWord> words = GetJsonWords(json.Substring(json.IndexOf("\"words\""),json.Length-json.IndexOf("\"words\"")-2).Replace("\"words\":[",""),styles);
        return document;
    }
    /// <summary>
    /// Helper functions to turn the document object into a JSON string
    /// </summary>
    private string JsonifyStyles(LevisDocument doc,Dictionary<IStyle,int> usedStyles)
    {
        int id = 0;
        foreach (IStyle style in _styleList)
        {
            if (!usedStyles.ContainsKey(style))
            {
                usedStyles.Add(style, id);
            }
        }

        return "\"styles\":\n"+JsonSerializer.Serialize(doc._styleList,typeof(ObservableCollection<TextStyle>));
    }
    private string JsonifyWords(LevisDocument doc,Dictionary<IStyle,int> usedStyles)
    {
        string JsonString = "\"words\":\n[\n";

        if (_words.Count == 0)
        {
            return JsonString+"\n]";
        }
        else
        {
            foreach (TextWord s in _words)
            {
                JsonString += "{\n\t\"text\":\""+s.Text+"\",\n"
                              + "\t\"styleName\":\""+ s.Style.Name+"\"\n},\n";
            }
            return JsonString.Substring(0,JsonString.Length-2)+"\n]";
        }
    }

    public string JsonifyDocument()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        string JsonString = "{";

        Dictionary<IStyle, int> usedStyles = new();

        JsonString += JsonifyStyles(this,usedStyles) + ",\n";

        JsonString+=JsonifyWords(this,usedStyles);
        return JsonString + "\n}";
    }

    /// <summary>
    /// Reads <see cref="Path"/> and loads its contents into this object.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown if the document is marked temporary.
    /// </exception>
    public void Read()
    {
        if (_isTemporary)
            throw new InvalidOperationException("Cannot read a temporary document from disk");
        throw new NotImplementedException();
        if (_isDirty is true)
        {
            _isDirty = false;
            IsDirtyChanged?.Invoke(this, _isDirty);
        }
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
        throw new NotImplementedException();
        if (_isDirty is true)
        {
            _isDirty = false;
            IsDirtyChanged?.Invoke(this, _isDirty);
        }
    }

    public event EventHandler<bool>? IsDirtyChanged;
    public event EventHandler<string>? PathChanged;
    public event EventHandler<EventArgs>? TextChanged;

    public override string ToString()
    {
        StringBuilder sb = new();
        foreach (IWord word in _words)
            if (word is TextWord textWord)
                sb.Append(textWord.Text);
        return sb.ToString();
    }
}
