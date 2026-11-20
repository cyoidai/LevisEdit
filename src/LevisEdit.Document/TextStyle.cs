using System.Drawing;
using System.Text.Json.Serialization;
using LevisEdit.Document.Converters;

namespace LevisEdit.Document;

public enum TextAlignment
{
    Left,
    Right,
    Center,
    Justify
}

/// <summary>
/// This class holds styling information for textual information.
/// </summary>
public class TextStyle : BaseStyle
{
    private string _fontFamily = "Arial, sans-serif";
    private double _fontSize = 12.0;
    private TextAlignment _textAlignment = TextAlignment.Left;
    private bool _isBold = false;
    private bool _isItalic = false;
    private bool _isUnderline = false;
    private bool _isStrikethrough = false;
    private bool _isSubscript = false;
    private bool _isSuperscript = false;
    private double _lineSpacing = 1.15;
    private double _spaceAbove = 4.0;
    private double _spaceBelow = 4.0;
    private Color _highlightColor = Color.Empty;
    private Color _textColor;

    public TextStyle()
        : base(string.Empty)
    {}

    public TextStyle(string name)
        : base(name)
    {}

    public TextStyle(TextStyle style)
    {
        Name = style.Name;
        FontFamily = style.FontFamily;
        FontSize = style.FontSize;
        TextAlignment = style.TextAlignment;
        IsBold = style.IsBold;
        IsItalic = style.IsItalic;
        IsUnderline = style.IsUnderline;
        IsSubscript = style.IsSubscript;
        IsSuperscript = style.IsSuperscript;
        IsStrikethrough = style.IsStrikethrough;
        HighlightColor = style.HighlightColor;
        TextColor = style.TextColor;
        SpaceAbove = style.SpaceAbove;
        SpaceBelow = style.SpaceBelow;
        HighlightColor = style.HighlightColor;
        LineSpacing = style.LineSpacing;
    }

    public string FontFamily
    {
        get => _fontFamily;
        set => SetProperty(ref _fontFamily, value);
    }

    public double FontSize
    {
        get => _fontSize;
        set
        {
            double fontSize = Math.Clamp(value, 8.0, 120.0);
            SetProperty(ref _fontSize, fontSize);
        }
    }

    public TextAlignment TextAlignment
    {
        get => _textAlignment;
        set => SetProperty(ref _textAlignment, value);
    }

    public bool IsBold
    {
        get => _isBold;
        set => SetProperty(ref _isBold, value);
    }

    public bool IsItalic
    {
        get => _isItalic;
        set => SetProperty(ref _isItalic, value);
    }

    public bool IsUnderline
    {
        get => _isUnderline;
        set => SetProperty(ref _isUnderline, value);
    }

    public bool IsSubscript
    {
        get => _isSubscript;
        set
        {
            if (value)
                IsSuperscript = false;
            SetProperty(ref _isSubscript, value);
        }
    }

    public bool IsSuperscript
    {
        get => _isSuperscript;
        set
        {
            if (value)
                IsSubscript = false;
            SetProperty(ref _isSuperscript, value);
        }
    }

    public bool IsStrikethrough
    {
        get => _isStrikethrough;
        set => SetProperty(ref _isStrikethrough, value);
    }

    [JsonConverter(typeof(ColorJsonConverter))]
    public Color HighlightColor
    {
        get => _highlightColor;
        set => SetProperty(ref _highlightColor, value);
    }

    [JsonConverter(typeof(ColorJsonConverter))]
    public Color TextColor
    {
        get => _textColor;
        set => SetProperty(ref _textColor, value);
    }

    public double LineSpacing
    {
        get => _lineSpacing;
        set => SetProperty(ref _lineSpacing, value);
    }

    public double SpaceAbove
    {
        get => _spaceAbove;
        set => SetProperty(ref _spaceAbove, Math.Max(0.0, value));
    }

    public double SpaceBelow
    {
        get => _spaceBelow;
        set => SetProperty(ref _spaceBelow, Math.Max(0.0, value));
    }

    public override TextStyle Copy() => new(this);
    
    public struct LevisColor(byte a, byte r, byte g, byte b, bool invertOnDark)
    {
        public byte A = a;
        public byte R = r;
        public byte G = g;
        public byte B = b;
        public bool InvertOnDark = invertOnDark;
    }
}
