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