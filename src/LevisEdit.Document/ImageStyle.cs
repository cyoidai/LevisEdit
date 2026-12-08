namespace LevisEdit.Document;

public class ImageStyle : BaseStyle
{
    private double _height = 5;
    private double _width = 5;
    private double _outlineWidth = 0;
    private LevisColor _outlineColor = new LevisColor();

    public ImageStyle()
        : base(string.Empty)
    {}

    public ImageStyle(string name)
        : base(name)
    {}

    public ImageStyle(ImageStyle style)
        :base(style._name)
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