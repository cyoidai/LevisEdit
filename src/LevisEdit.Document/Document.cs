using System.Collections.ObjectModel;
using System.ComponentModel;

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
    private uint _nextStyleId = 0;
    private List<int> _cachedSpacingChanges = new();
    private bool _dirtySpacing;
    public int Length => _words.Length;
    public bool IsEmpty => _words.IsEmpty;

    public enum StorageFormat
    {
        Binary,
        JSON
    }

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
        _dirtySpacing = true;
        RegisterHandlers();
        if (includeDefaultStyles)
            AddDefaultStyles();
    }

    internal LevisDocument
    (
        string path,
        StorageFormat storageFormat,
        PageStyle pageStyle,
        ObservableCollection<IStyle> styles,
        Dictionary<uint, IStyle> styleMap,
        uint nextStyleId,
        WordList words
    )
    {
        _ownerThreadId = Environment.CurrentManagedThreadId;
        _isTemporary = false;
        _isDirty = false;
        _path = path;
        _storageFormat = storageFormat;
        _pageStyle = pageStyle;
        _styleList = styles;
        _styleMap = styleMap;
        _nextStyleId = nextStyleId;
        _words = words;
        RegisterHandlers();
    }

    private void RegisterHandlers()
    {
        _words.Changed += (object? sender, EventArgs eventArgs) =>
        {
            MarkDirty();
            ContentChanged?.Invoke(this, eventArgs);
        };
        foreach (IStyle style in _styleList)
            style.PropertyChanged += OnStylePropertyChanged;
    }

    private void MarkDirty()
    {
        if (!_isDirty)
        {
            _isDirty = true;
            IsDirtyChanged?.Invoke(this, _isDirty);
        }
    }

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
        _dirtySpacing = true;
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
    /// calling <see cref="System.IO.Path.GetFileName(string)"/> on
    /// <see cref="Path"/>.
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

    public PageStyle PageStyle => _pageStyle;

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
        // no is dirty check as should always save regardless

        if (System.IO.Path.GetExtension(_path) == ".json")
        {
            _storageFormat = StorageFormat.JSON;
            DocumentJsonConverter.Write(this, binaryJson: false);
        }
        else
        {
            _storageFormat = StorageFormat.Binary;
            DocumentJsonConverter.Write(this, binaryJson: true);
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

    /// <summary>
    /// This event is invoked whenever any property on a style is modified. The
    /// style that was modified is passed.
    /// </summary>
    public event EventHandler<IStyle>? StyleModified;

    private void OnStylePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        MarkDirty();
        StyleModified?.Invoke(this, (IStyle)sender!);
    }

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

    public void Insert(int index, IWord word)
    {
        if (word.Style is not null && _styleList.All(style2 => word.Style.Id != style2.Id))
            throw new ArgumentException("Style does not exist in style list.", nameof(word));
        _words.Insert(index, word);
        if (word.Style is not null)
        {
            word.Style.IsInUse = true;
        }
        _dirtySpacing = true;
    }
    
    public void Remove(int index) => Remove(index, 1);

    public void Remove(int index, int length)
    {
        _words.Remove(index, length);
        _dirtySpacing = true;
    }

    public List<IWord> Slice(int index, int length)
    {
        return _words.Slice(index, length);
    }

    public void CheckStyleNotInUse(IStyle style)
    {
        if (!_words.CheckStyleExists(style)) style.IsInUse = false;
    }

    public List<int> FindSpacingChanges(double defaultSpacing)
    {
        if (!_dirtySpacing) return _cachedSpacingChanges;
        
        _cachedSpacingChanges.Clear();
        var currentIndex = 0;
        var currentLineSpacing = 0.0;
        foreach (TextWord word in _words)
        {
            var newLineSpacing = word.Style?.LineSpacing ?? defaultSpacing;
            if (Math.Abs(newLineSpacing - currentLineSpacing) > 0.00000001)
            {
                _cachedSpacingChanges.Add(currentIndex);
                currentLineSpacing = newLineSpacing;
            }

            currentIndex += word.Length;
        }

        _dirtySpacing = false;
        return _cachedSpacingChanges;
    }
}
