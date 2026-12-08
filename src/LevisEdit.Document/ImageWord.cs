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

public class TemporaryImageWord(byte[] data, string mimeType, ImageStyle style)
    : BaseWord<ImageStyle>(style ?? throw new ArgumentNullException(nameof(style)))
{
    public TemporaryImageWord(ImageStyle style)
        : this([], string.Empty, style)
    {}

    public new ImageStyle Style => _style ?? throw new InvalidOperationException("ImageWord is missing an ImageStyle");

    /// <summary>
    /// Gets the raw bytes of this image. A value of null indicates this word
    /// is empty and thus contains no image.
    /// </summary>
    // Inside TemporaryImageWord:
    public BinaryReader? Bytes =>
        data is { Length: > 0 }
            ? new BinaryReader(new MemoryStream(data, writable: false))
            : null;
    public string MimeType => mimeType;
    public override int Length => data.Length == 0 ? 0 : 1;

    public override IWord Slice(int start) => Copy();

    public override IWord Slice(int start, int length)
    {
        if (start == 0 && length == 1) return Copy();
        return new TemporaryImageWord(Style);
    }

    public override TemporaryImageWord Copy() => new(data, mimeType, Style);
}
