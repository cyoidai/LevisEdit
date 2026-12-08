namespace LevisEdit.Document;

public class ImageWord : BaseWord<ImageStyle>
{
    public ImageWord(ImageStyle style)
        : this(string.Empty, style)
    {}
    public ImageWord(string imagePath, ImageStyle style)
        : base(style ?? throw new ArgumentNullException(nameof(style)))
    {
        ImagePath = imagePath;
    }

    public new ImageStyle Style => _style ?? throw new InvalidOperationException("ImageWord is missing an ImageStyle");
    public string ImagePath { get; }

    public override int Length => string.IsNullOrEmpty(ImagePath) ? 0 : 1;

    public override IWord Slice(int start) => Copy();

    public override IWord Slice(int start, int length)
    {
        if (start == 0 && length == 1) return Copy();
        return new ImageWord(Style);
    }

    public override ImageWord Copy() => new(ImagePath, Style);
}

public class TemporaryImageWord : BaseWord<ImageStyle>
{
    private byte[] _data;
    private string _mimeType;

    public TemporaryImageWord(ImageStyle? style)
        : this([], string.Empty, style)
    {}

    public TemporaryImageWord(byte[] data, string mimeType, ImageStyle? style)
    {
        _data = data;
        _mimeType = mimeType;
        if (style is null)
            throw new ArgumentException("style cannot be null");
        _style = style;
    }

    public new ImageStyle Style => _style ?? throw new InvalidOperationException("ImageWord is missing an ImageStyle");

    /// <summary>
    /// Gets the raw bytes of this image. A value of null indicates this word
    /// is empty and thus contains no image.
    /// </summary>
    public BinaryReader? Bytes
    {
        get
        {
            if (_data.Length == 0)
                return null;
            return new BinaryReader(new MemoryStream(_data, writable: false));
        }
    }
    public int Size => _data.Length;
    public string MimeType => _mimeType;
    public override int Length => _data.Length == 0 ? 0 : 1;

    public override IWord Slice(int start) => Copy();

    public override IWord Slice(int start, int length)
    {
        if (start == 0 && length == 1) return Copy();
        return new TemporaryImageWord(_style);
    }

    public override TemporaryImageWord Copy() => new(_data, _mimeType, _style);
}
