namespace LevisEdit.Document;

/// <summary>
/// This class is the in-memory representation of a Levis document.
/// </summary>
public class LevisDocument
{
    private bool m_isTemporary;
    private string m_path;
    private bool m_isDirty;
    private readonly List<List<uint>> m_rows = [];
    private readonly Dictionary<uint, IWord> m_wordMap = new();
    private readonly Dictionary<uint, IStyle> m_styleMap = new();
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

    public void Append(TextWord word)
    {
        if (m_rows.Count == 0)
            m_rows.Add(new List<uint>());
        word.Id = ++m_wordIdCounter;
        m_rows.Last().Add(word.Id);
        m_wordMap.Add(word.Id, word);
    }

    public void AddStyle(IStyle style)
    {
        uint styleId = ++m_styleIdCounter;
        style.Id = styleId;
        m_styleMap.Add(style.Id, style);
    }

    public IReadOnlyCollection<IWord> Words => m_wordMap.Values;
    public IReadOnlyCollection<IStyle> Styles => m_styleMap.Values;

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
    /// Writes the current content of the document to <see cref="Path"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown if the document is marked temporary.
    /// </exception>
    public void Write()
    {
        if (m_isTemporary)
            throw new InvalidOperationException("Cannot write a temporary document to disk");
        throw new NotImplementedException();
        if (m_isDirty is true)
        {
            m_isDirty = false;
            IsDirtyChanged?.Invoke(this, m_isDirty);
        }
    }

    public event EventHandler<bool>? IsDirtyChanged;
    public event EventHandler<string>? PathChanged;
}
