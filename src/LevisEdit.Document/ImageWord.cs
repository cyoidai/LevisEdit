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
    { }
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
    public BinaryReader? Bytes => new BinaryReader(new MemoryStream(_data));
    public string MimeType => _mimeType;

    public override IWord Slice(int start)
        => throw new NotImplementedException();
    public override IWord Slice(int start, int length)
        => throw new NotImplementedException();

    public override TemporaryImageWord Copy() => new(_data, _mimeType, _style);
}
