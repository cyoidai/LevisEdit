namespace LevisEdit.Document;

public class ImageWord : BaseWord<ImageStyle>
{
    private string _image;

    public ImageWord()
        : this(string.Empty, null)
    {}
    public ImageWord(string text)
        : this(text, null)
    {}
    public ImageWord(string text, ImageStyle? style)
        : base(style)
    {
        _image = text;
    }

    public override IWord Slice(int start)
    {
        return new ImageWord(_image, _style);
    }

    public override IWord Slice(int start, int length)
    {
        throw new NotImplementedException();
    }
    
    

    public override ImageWord Copy() => new(_image, _style);
}