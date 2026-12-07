using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO.Compression;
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
public class LevisDocument : IDisposable
{
    public const string CONTENT_PATH = "content.json";
    private readonly int _ownerThreadId;
    private bool _isDisposed = false;
    private bool _isDirty;
    private Stream _sourceStream;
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
        _isDirty = false;
        _sourceStream = new MemoryStream();
        RegisterHandlers();
        if (includeDefaultStyles)
        {
            AddDefaultStyles();
            // adding a style causes the document to become dirty, here
            // we simply set it back to false again
            _isDirty = false;
        }
    }

    /// <summary>
    /// Constructs a temporary levis document from its principle components.
    /// </summary>
    internal LevisDocument(Stream sourceStream, LevisDocumentContent content)
    {
        _ownerThreadId = Environment.CurrentManagedThreadId;
        _isDirty = false;
        _sourceStream = sourceStream;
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
            ThrowIfDisposed();
            if (value != _isDirty)
            {
                _isDirty = value;
                IsDirtyChanged?.Invoke(this, _isDirty);
            }
        }
    }

    /// <summary>
    /// A temporary document is a document whose backing device is not a file on
    /// disk.
    /// </summary>
    public bool IsTemporary => _sourceStream is not FileStream;

    /// <summary>
    /// Gets the absolute path of the document on disk. To change the document's
    /// path, call <see cref="Write(Stream)"/> and pass in a
    /// <see cref="FileStream"/> object.
    /// </summary>
    public string? Path
    {
        get
        {
            if (_sourceStream is FileStream fs)
                return fs.Name;
            return null;
        }
    }

    /// <summary>
    /// Gets the filename for this document on disk. This is simply an alias of
    /// calling <see cref="System.IO.Path.GetFileName(string)"/> on
    /// <see cref="Path"/>.
    /// </summary>
    public string? FileName
    {
        get
        {
            if (Path is null)
                return null;
            return System.IO.Path.GetFileName(Path);
        }
    }

    /// <summary>
    /// Opens a levis document from a path on disk.
    /// </summary>
    public static LevisDocument Read(string path)
    {
        FileStream stream = File.Open(path, FileMode.Open, FileAccess.ReadWrite);
        return Read(stream);
    }

    /// <summary>
    /// Opens a levis document from a stream.
    /// <para>
    /// The resultant document will take ownership of <paramref name="stream"/>
    /// meaning its disposal is managed by the returned document.
    /// </para>
    /// </summary>
    public static LevisDocument Read(Stream stream)
    {
        ZipArchive archive = new(stream, ZipArchiveMode.Update);
        ZipArchiveEntry entry = archive.GetEntry(CONTENT_PATH)
            ?? throw new InvalidDataException($"Failed to read document: cannot find file \"{CONTENT_PATH}\" in archive");
        Stream dataStream = entry.Open();
        LevisDocumentContent data = DocumentJsonConverter.Read(dataStream);
        return new LevisDocument(stream, data);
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
        ThrowIfDisposed();
        if (IsTemporary) throw new InvalidOperationException("Cannot write to disk: document is temporary");
        Write(_sourceStream);
    }

    /// <summary>
    /// Writes the current content of the document to a given stream. The
    /// document will take ownership of the stream and will be used as the
    /// backing device for this document moving forward. If you want to simply
    /// copy the document to a new stream, use <see cref="WriteTo"/>.
    /// </summary>
    public void Write(Stream stream)
    {
        VerifyThread();
        ThrowIfDisposed();
        WriteTo(stream, leaveOpen: true);
        _sourceStream = stream;
        if (_sourceStream is FileStream fileStream)
            PathChanged?.Invoke(this, fileStream.Name);
        IsDirty = false;
    }

    /// <summary>
    /// Copies the document to the given stream.
    /// </summary>
    public void WriteTo(Stream stream, bool leaveOpen = false)
    {
        VerifyThread();
        ThrowIfDisposed();
        using ZipArchive archive = new(stream, ZipArchiveMode.Update, leaveOpen);
        ZipArchiveEntry dataEntry = archive.GetEntry(CONTENT_PATH) ?? archive.CreateEntry(CONTENT_PATH);
        using Stream dataEntryStream = dataEntry.Open();
        using StreamWriter writer = new(dataEntryStream);
        DocumentJsonConverter.Write(new LevisDocumentContent(_pageStyle, _styleList, _styleMap, _nextStyleId, _words), writer);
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
        ThrowIfDisposed();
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
        ThrowIfDisposed();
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
        ThrowIfDisposed();
        ValidateWord(word);
        _words.Add(word);
        return this;
    }

    /// <inheritdoc cref="WordList.Insert(int, IWord, bool)"/>
    public LevisDocument Insert(int index, IWord word)
    {
        VerifyThread();
        ThrowIfDisposed();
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
        ThrowIfDisposed();
        _words.Remove(index, length, true);
        return this;
    }

    /// <inheritdoc cref="WordList.Replace(int, int, IWord, bool)"/>
    public LevisDocument Replace(int index, int length, IWord word)
    {
        VerifyThread();
        ThrowIfDisposed();
        ValidateWord(word);
        _words.Replace(index, length, word, true);
        return this;
    }

    /// <inheritdoc cref="WordList.ApplyStyle(int, int, IStyle?, bool)"/>
    public LevisDocument ApplyStyle(int index, int length, IStyle? style)
    {
        VerifyThread();
        ThrowIfDisposed();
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
        VerifyThread();
        ThrowIfDisposed();
        var (lastEvent, undoCount) = _words.Undo();
        if (undoCount == 0) IsDirty = false;
        return lastEvent;
    }

    /// <inheritdoc cref="WordList.Redo"/>
    public IWordListEvent? Redo()
    {
        VerifyThread();
        ThrowIfDisposed();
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

    public List<TextSpan> Search(string query, bool matchCase)
    {
        VerifyThread();
        ThrowIfDisposed();
        return _words.Search(query, matchCase);
    }

    public int WordCount
    {
        get
        {
            VerifyThread();
            ThrowIfDisposed();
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

    public const string UNTITLED_DOCUMENT = "Untitled.levis";

    private void VerifyThread()
    {
        if (Environment.CurrentManagedThreadId != _ownerThreadId)
            throw new InvalidOperationException(
                "This object can only be accessed from its initializing thread.");
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _sourceStream.Dispose();
        _isDisposed = true;
    }
}
