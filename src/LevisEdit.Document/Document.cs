using System.Collections.ObjectModel;
using System.Text.Json;
using System.IO;

namespace LevisEdit.Document;

/// <summary>
/// This class is the in-memory representation of a Levis document.
/// </summary>
public class LevisDocument
{
    private string name;
    private bool m_isTemporary;
    private string m_path;
    private bool m_isDirty;
    private readonly List<IWord> m_WordList = new();
    private  readonly ObservableCollection<IStyle> m_StyleList = new();
    private uint m_wordIdCounter = 0;
    private uint m_styleIdCounter = 0;
    private static uint s_bufferCounter = 0;

    /// <summary>
    /// Creates a new blank temporary Levis document.
    /// </summary>
    public LevisDocument()
    {
        m_isTemporary = true;
        m_path = $"/fake/path/Untitled-{s_bufferCounter++}";
        m_isDirty = true;
    }

    /// <summary>
    /// Opens an existing Levis document from disk.
    /// </summary>
    /// <param name="path">Path to file</param>
    public LevisDocument(string path)
    {
        m_isTemporary = false;
        m_path = path;
        m_isDirty = false;
        Read();
    }

    public void Append(IWord word)
    {
        m_WordList.Add(word);
        m_isTemporary = false;
    }

    public void AddStyle(IStyle style)
    {
        m_StyleList.Add(style);
    }
    

    /// <summary>
    /// The document is "dirty" whenever modifications are made to the document.
    /// This is returned to false when <see cref="Write"/> is called. Temporary
    /// documents are always dirty.
    /// </summary>
    public bool IsDirty => m_isDirty;

    /// <summary>
    /// A temporary document describes an open document with an unset path. To
    /// mark a document no longer temporary, set a value for <see cref="Path"/>.
    /// </summary>
    public bool IsTemporary => m_isTemporary;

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
        get => m_path;
        set
        {
            if (value != m_path)
            {
                m_path = value;
                m_isTemporary = false;
                PathChanged?.Invoke(this, m_path);
            }
        }
    }
    public string FileName => System.IO.Path.GetFileName(m_path);

    /// <summary>
    /// Reads <see cref="Path"/> and loads its contents into this object.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown if the document is marked temporary.
    /// </exception>
    public void Read()
    {
        if (m_isTemporary)
            throw new InvalidOperationException("Cannot read a temporary document from disk");
        throw new NotImplementedException();
        if (m_isDirty is true)
        {
            m_isDirty = false;
            IsDirtyChanged?.Invoke(this, m_isDirty);
        }
    }
    
    
    
    /// <summary>
    /// Helper functions to turn the document object into a JSON string
    /// </summary>
    private static string JsonifyStyles(LevisDocument doc, JsonSerializerOptions options,Dictionary<IStyle,int> usedStyles)
    {
        int id = 0;
        string JsonString = "\"styles\":\n[\n";
        foreach (var s in doc.m_StyleList)
        {
            if (!usedStyles.ContainsKey(s))
            {
                usedStyles.Add(s,id++);
            }
            
            JsonString +=  JsonSerializer.Serialize(s,s.GetType(), options)+",\n";
        }
        return JsonString.Substring(0,JsonString.Length-2)+"\n]\n";
    }
    private static string JsonifyWords(LevisDocument doc, JsonSerializerOptions options,Dictionary<IStyle,int> usedStyles)
    {
        string JsonString = "\"words\":\n[\n";
        
        foreach (WordText s in doc.m_WordList)
        {
            JsonString += "{\n\t\"text\":\""+s.Text+"\",\n"
                          + "\t\"styleID\":"+ usedStyles[s.Style]+"\n},\n";
        }
        return JsonString.Substring(0,JsonString.Length-2)+"\n]";
    }

    private static string JsonifyDocument(LevisDocument doc)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        
        string JsonString = "{\n\"styleIDcount\":" + doc.m_StyleList.Count + ",\n";
        
        Dictionary<IStyle, int> usedStyles = new();
        
        JsonString += JsonifyStyles(doc, options,usedStyles) + ",\n";

        JsonString+=JsonifyWords(doc,options,usedStyles);
        
        return JsonString + "\n}";
    }
    /// <summary>
    /// Writes the current content of the document to <see cref="Path"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown if the document is marked temporary.
    /// </exception>
    public void Write()
    {
        if (m_isTemporary){
            m_isTemporary = false;
            //prompt user to name the file, and then create the file
        }
        if (m_isDirty is true)
        {
            m_isDirty = false;
            IsDirtyChanged?.Invoke(this, m_isDirty);
            
        }
    }

    public event EventHandler<bool>? IsDirtyChanged;
    public event EventHandler<string>? PathChanged;
}
