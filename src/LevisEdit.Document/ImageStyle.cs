namespace LevisEdit.Document;

public class ImageStyle : BaseStyle
{
    private double _height;
    private double _width;
    private double _outlineWidth;
    private LevisColor _outlineColor;

    public ImageStyle()
        : base(string.Empty)
    {}

    public ImageStyle(string name)
        : base(name)
    {}

    public ImageStyle(ImageStyle style)
    {
        _height = style._height;
        _width = style._width;
        _outlineWidth = style._outlineWidth;
        _outlineColor = style._outlineColor;
    }

    public double Height
    {
        get => _height;
        set => SetProperty(ref _height, value);
    }

    public double Width
    {
        get => _width;
        set => SetProperty(ref _width, value);
    }

    public double OutlineWidth
    {
        get => _outlineWidth;
        set => SetProperty(ref _outlineWidth, value);
    }
    
    public LevisColor OutlineColor
    {
        get => _outlineColor;
        set => SetProperty(ref _outlineColor, value);
    }

    public override ImageStyle Copy() => new(this);
}