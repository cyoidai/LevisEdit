using System.Drawing;
using System.Text.Json.Serialization;

namespace LevisEdit.Document;

/// <summary>
/// This class holds styling information for textual information.
/// </summary>
public class TextStyle : BaseStyle
{
    private string _fontFamily = "Arial, sans-serif";
    private double _fontSize = 12.0;
    private bool _isBold = false;
    private bool _isItalic = false;
    private bool _isUnderline = false;
    private bool _isStrikethrough = false;
    private bool _isSubscript = false;
    private bool _isSuperscript = false;
    private double _spaceAbove = 4.0;
    private double _spaceBelow = 4.0;
    private Color _highlightColor = Color.Transparent;
    private Color _textColor = Color.Black;

    public TextStyle(string name)
        : base(name)
    {}

    public double FontSize
    {
        get => _fontSize;
        set
        {
            double fontSize = Math.Max(8.0, Math.Min(value, 128.0));
            SetProperty(ref _fontSize, fontSize);
        }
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

    public string FontFamily
    {
        get => _fontFamily;
        set => SetProperty(ref _fontFamily, value);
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

    public static List<TextStyle> DefaultStyles()
    {
        return
        [
            new TextStyle("Paragraph"),
            new TextStyle("Title")
            {
                FontSize = 48.0,
                IsBold = true
            },
            new TextStyle("Subtitle")
            {
                FontSize = 16.0,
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
}
