namespace LevisEdit.Document;

public class ImageWord : BaseWord<ImageStyle>
{
    private string _imagePath;

    public ImageWord()
        : this(string.Empty, null)
    {}
    public ImageWord(string text)
        : this(text, null)
    {}
    public ImageWord(string imagePath, ImageStyle? style)
        : base(style)
    {
        _imagePath = imagePath;
    }

    public string ImagePath
    {
        get => _imagePath;
        set => _imagePath = value;
    }

    public override int Length => string.IsNullOrEmpty(_imagePath) ? 0 : 1;

    public override IWord Slice(int start)
    {
        return new ImageWord(_imagePath, _style);
    }

    public override IWord Slice(int start, int length)
    {
        if(length is 1) return new ImageWord(_imagePath, _style);
        throw new NotImplementedException();
    }

    public override ImageWord Copy() => new(_imagePath, _style);
}

public class TemporaryImageWord : BaseWord<ImageStyle>
{
    private byte[] _data;
    private string _mimeType;

    public TemporaryImageWord()
        : this([], string.Empty, null)
    {}
    public TemporaryImageWord(byte[] data, string mimeType)
        : this(data, mimeType, null)
    {}
    public TemporaryImageWord(byte[] data, string mimeType, ImageStyle? style)
        : base(style)
    {
        _data = data;
        _mimeType = mimeType;
    }

    /// <summary>
    /// Gets the raw bytes of this image. A value of null indicates this word
    /// is empty and thus contains no image.
    /// </summary>
    // Inside TemporaryImageWord:
    public BinaryReader? Bytes =>
        _data is { Length: > 0 }
            ? new BinaryReader(new MemoryStream(_data, writable: false))
            : null;
    public string MimeType => _mimeType;
    public override int Length => _data.Length == 0 ? 0 : 1;

    public override IWord Slice(int start)
    {
        return new TemporaryImageWord(_data, _mimeType, _style);
    }

    public override IWord Slice(int start, int length)
    {
        if(length is 1) return new TemporaryImageWord(_data, _mimeType, _style);
        throw new NotImplementedException();
    }

    public override TemporaryImageWord Copy() => new(_data, _mimeType, _style);
}
