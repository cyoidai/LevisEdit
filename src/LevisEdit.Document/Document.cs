using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.RegularExpressions;

namespace LevisEdit.Document;

/// <summary>
/// This class is a data transfer object that stores word and styling
/// information for a <see cref="LevisDocument"/>.
/// </summary>
public class LevisDocumentContent
{
    public PageStyle PageStyle { get; }
    public ObservableCollection<IStyle> Styles { get; }
    public Dictionary<uint, IStyle> StyleMap { get; }
    public uint NextStyleId { get; }
    public WordList Words { get; }

    public LevisDocumentContent(PageStyle pageStyle, ObservableCollection<IStyle> styles
        , Dictionary<uint, IStyle> styleMap, uint nextStyleId, WordList words)
    {
        PageStyle = pageStyle;
        Styles = styles;
        StyleMap = styleMap;
        NextStyleId = nextStyleId;
        Words = words;
    }
}

/// <summary>
/// This class is the in-memory representation of a Levis document.
/// </summary>
public class LevisDocument
{
    public const string UNTITLED_PATH = "/fake/path/Untitled.levis";
    private readonly int _ownerThreadId;
    private bool _isTemporary;
    private string _path;
    private bool _isDirty;
    private readonly WordList _words = new();
    private readonly ObservableCollection<IStyle> _styleList = new();
    private readonly Dictionary<uint, IStyle> _styleMap = new();
    private uint _nextStyleId = 0;
    private readonly PageStyle _pageStyle = new();

    /// <summary>
    /// Creates a new blank temporary Levis document.
    /// </summary>
    public LevisDocument(bool includeDefaultStyles = false)
    {
        _ownerThreadId = Environment.CurrentManagedThreadId;
        _isTemporary = true;
        _path = UNTITLED_PATH;
        _isDirty = true;
        RegisterHandlers();
        if (includeDefaultStyles)
            AddDefaultStyles();
    }

    /// <summary>
    /// Constructs a temporary levis document from its principle components.
    /// </summary>
    internal LevisDocument(LevisDocumentContent content)
    {
        _ownerThreadId = Environment.CurrentManagedThreadId;
        _isTemporary = true;
        _isDirty = false;
        _path = UNTITLED_PATH;
        _pageStyle = content.PageStyle;
        _styleList = content.Styles;
        _styleMap = content.StyleMap;
        _nextStyleId = content.NextStyleId;
        _words = content.Words;
        RegisterHandlers();
    }

    private void RegisterHandlers()
    {
        _words.Changed += (object? sender, EventArgs eventArgs) =>
        {
            IsDirty = true;
            ContentChanged?.Invoke(this, eventArgs);
        };
        _pageStyle.PropertyChanged += (object? sender, PropertyChangedEventArgs e) =>
        {
            IsDirty = true;
        };
        foreach (IStyle style in _styleList)
            style.PropertyChanged += OnStylePropertyChanged;
    }

#region DISK_IO

    public event EventHandler<bool>? IsDirtyChanged;
    public event EventHandler<string>? PathChanged;

    /// <summary>
    /// The document is "dirty" whenever its in-memory representation does not
    /// match its on-disk representation like when a modification is made to a
    /// document that is yet to be saved.
    /// <para>
    /// This value is automatically set to false when <see cref="Write"/> is
    /// called. However, this will not happen if alternate serialization methods
    /// are used to write the document to disk, like using
    /// <see cref="DocumentJsonConverter.Write"/>. As such, a setter is
    /// provided.
    /// </para>
    /// </summary>
    public bool IsDirty
    {
        get => _isDirty;
        set
        {
            VerifyThread();
            if (value != _isDirty)
            {
                _isDirty = value;
                IsDirtyChanged?.Invoke(this, _isDirty);
            }
        }
    }

    /// <summary>
    /// A temporary document describes an open document with an unset path. To
    /// mark a document no longer temporary, set a value for <see cref="Path"/>.
    /// </summary>
    public bool IsTemporary => _isTemporary;

    /// <summary>
    /// Gets or sets the absolute path of the file on disk. If the document is
    /// temporary, setting this value no longer marks the document temporary.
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
    /// calling <see cref="System.IO.Path.GetFileName(string)"/> on
    /// <see cref="Path"/>.
    /// </summary>
    public string FileName => System.IO.Path.GetFileName(_path);

    /// <summary>
    /// Opens a levis document from a path on disk.
    /// </summary>
    public static LevisDocument Read(string path)
    {
        using FileStream stream = File.OpenRead(path);
        LevisDocument document = Read(stream);
        document.Path = path;
        return document;
    }

    /// <summary>
    /// Opens a levis document from a stream.
    /// </summary>
    public static LevisDocument Read(Stream stream)
    {
        LevisDocumentContent content = DocumentJsonConverter.Read(stream);
        return new LevisDocument(content);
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
        if (_isTemporary) throw new InvalidOperationException("Cannot write to disk: document is temporary, try setting a path first");
        // we probably don't want an IsDirty check here as if the user requests
        // a save, we should always save regardless of whether the document
        // "thinks" it's dirty or not
        using FileStream stream = File.Create(_path);
        Write(stream);
    }

    /// <summary>
    /// Writes the current content of the document to a given stream.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown if the document is marked temporary.
    /// </exception>
    public void Write(Stream stream)
    {
        VerifyThread();
        // we probably don't want an IsDirty check here as if the user requests
        // a save, we should always save regardless of whether the document
        // "thinks" it's dirty or not
        using StreamWriter writer = new(stream, leaveOpen: true);
        LevisDocumentContent content = new(_pageStyle, _styleList, _styleMap, _nextStyleId, _words);
        DocumentJsonConverter.Write(content, writer);
        IsDirty = false;
    }

#endregion DISK_IO

#region DOCUMENT_STYLES

    /// <summary>Gets the styles possessed by this document.</summary>
    public ObservableCollection<IStyle> Styles => _styleList;
    public PageStyle PageStyle => _pageStyle;
    public event EventHandler<IStyle>? StyleAdded;
    public event EventHandler<IStyle>? StyleRemoved;
    /// <summary>
    /// This event is invoked whenever any property on a style is modified. The
    /// style that was modified is passed. This does not include the document's
    /// <see cref="PageStyle"/>.
    /// </summary>
    public event EventHandler<IStyle>? StyleModified;

    /// <summary>
    /// Adds a style to this document for future use.
    /// </summary>
    /// <param name="style">Style to add</param>
    public void AddStyle(IStyle style)
    {
        VerifyThread();
        uint styleId = _nextStyleId++;
        style.Id = styleId;
        _styleMap.Add(style.Id, style);
        _styleList.Add(style);
        style.PropertyChanged += OnStylePropertyChanged;
        IsDirty = true;
        StyleAdded?.Invoke(this, style);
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
        IsDirty = true;
        StyleRemoved?.Invoke(this, style);
    }

    /// <summary>
    /// Returns whether or not a given style is actively being used inside
    /// this document, meaning, there exists at least one word whose style is
    /// the given style.
    /// </summary>
    public bool IsStyleInUse(IStyle style) => _words.IsStyleInUse(style);

    /// <summary>
    /// Returns a list containing pre-made styles.
    /// </summary>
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

    private void OnStylePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        IsDirty = true;
        StyleModified?.Invoke(this, (IStyle)sender!);
    }

#endregion DOCUMENT_STYLES

#region DOCUMENT_BODY

    /// <summary>
    /// Gets the underlying data structure that maintains the document's words.
    /// While available, it's use should be discouraged in favor of the
    /// higher-level methods on this class, as they provide additional input
    /// validation.
    /// </summary>
    public WordList Words => _words;
    /// <inheritdoc cref="WordList.Length"/>
    public int Length => _words.Length;
    /// <inheritdoc cref="WordList.IsEmpty"/>
    public bool IsEmpty => _words.IsEmpty;
    /// <summary>
    /// This event is invoked whenever the content is the document is modified.
    /// </summary>
    public event EventHandler<EventArgs>? ContentChanged;

    /// <inheritdoc cref="WordList.Text"/>
    public string Text
    {
        get => _words.Text;
        set => _words.Text = value;
    }

    /// <inheritdoc cref="WordList.Add"/>
    public LevisDocument Add(IWord word)
    {
        VerifyThread();
        ValidateWord(word);
        _words.Add(word);
        return this;
    }

    /// <inheritdoc cref="WordList.Insert(int, IWord, bool)"/>
    public LevisDocument Insert(int index, IWord word)
    {
        VerifyThread();
        ValidateWord(word);
        _words.Insert(index, word.Copy(), true);
        return this;
    }

    /// <inheritdoc cref="WordList.Remove(int)"/>
    public LevisDocument Remove(int index) => Remove(index, 1);
    /// <inheritdoc cref="WordList.Remove(int, int, bool)"/>
    public LevisDocument Remove(int index, int length)
    {
        VerifyThread();
        _words.Remove(index, length, true);
        return this;
    }

    /// <inheritdoc cref="WordList.Replace(int, int, IWord, bool)"/>
    public LevisDocument Replace(int index, int length, IWord word)
    {
        VerifyThread();
        ValidateWord(word);
        _words.Replace(index, length, word, true);
        return this;
    }

    /// <inheritdoc cref="WordList.ApplyStyle(int, int, IStyle?, bool)"/>
    public LevisDocument ApplyStyle(int index, int length, IStyle? style)
    {
        VerifyThread();
        ValidateStyle(style);
        _words.ApplyStyle(index, length, style, true);
        return this;
    }

    /// <inheritdoc cref="WordList.ClearStyle(int, int)"/>
    public LevisDocument ClearStyle(int index, int length) => ApplyStyle(index, length, null);

    /// <inheritdoc cref="WordList.Slice(int, int)"/>
    public List<IWord> Slice(int index, int length) => _words.Slice(index, length);

    /// <inheritdoc cref="WordList.Undo"/>
    public IWordListEvent? Undo()
    {
        return _words.Undo();
    }

    /// <inheritdoc cref="WordList.Redo"/>
    public IWordListEvent? Redo()
    {
        return _words.Redo();
    }

    /// <inheritdoc cref="WordList.Text"/>
    public override string ToString() => _words.Text;

    private void ValidateWord(IWord word) => ValidateStyle(word.Style);

    private void ValidateStyle(IStyle? style)
    {
        if (style is not null && !_styleMap.ContainsKey(style.Id))
            throw new ArgumentException("Cannot modify this document: style was never added to this document");
    }

    public List<TextSpan> Search(string query)
    {
        return _words.Search(query);
    }

    public int WordCount
    {
        get
        {
            int words = 0;
            int index = 0;
            const int BUFFER_SIZE = 1024;
            while (index < _words.Length)
            {
                foreach (IWord word in _words.Slice(index, BUFFER_SIZE))
                    if (word is TextWord textWord)
                        words += Regex.Matches(textWord.Text, @"\b\w+\b").Count;
                index += Math.Min(BUFFER_SIZE, _words.Length);
            }
            return words;
        }
    }

#endregion DOCUMENT_BODY

    private void VerifyThread()
    {
        if (Environment.CurrentManagedThreadId != _ownerThreadId)
            throw new InvalidOperationException(
                "This object can only be accessed from its initializing thread.");
    }
}
