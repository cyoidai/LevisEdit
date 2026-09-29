using System.Drawing;

namespace LevisEdit.Document;

/// <summary>
/// This class holds styling information for textual information.
/// </summary>
public class TextStyle : BaseStyle
{
    private string _fontName = "Arial";
    private double _fontSize = 12.0;
    private bool _isBold = false;
    private bool _isItalic = false;
    private bool _isUnderline = false;
    private bool _isStrikethrough = false;
    private bool _isSubscript = false;
    private bool _isSuperscript = false;
    private double _spaceBelow = 0.5;
    private Color _highlightColor = Color.Transparent;
    private Color _textColor = Color.Black;

    public TextStyle(string name)
        : base(name)
    {}

    public double FontSize
    {
        get => _fontSize;
        set => _fontSize = Math.Max(8d, Math.Min(value, 128d));
    }

    public bool IsBold
    {
        get => _isBold;
        set => _isBold = value;
    }

    public bool IsItalic
    {
        get => _isItalic;
        set => _isItalic = value;
    }

    public bool IsUnderline
    {
        get => _isUnderline;
        set => _isUnderline = value;
    }

    public string FontName
    {
        get => _fontName;
        set => _fontName = value;
    }

    public bool IsSubscript
    {
        get => _isSubscript;
        set
        {
            if (value)
                _isSuperscript = false;
            _isSubscript = value;
        }
    }

    public bool IsSuperscript
    {
        get => _isSuperscript;
        set
        {
            if (value)
                _isSubscript = false;
            _isSuperscript = value;
        }
    }

    public bool IsStrikethrough
    {
        get => _isStrikethrough;
        set => _isStrikethrough = value;
    }

    public Color HighlightColor
    {
        get => _highlightColor;
        set => _highlightColor = value;
    }

    public Color TextColor
    {
        get => _textColor;
        set => _textColor = value;
    }

    public double SpaceBelow
    {
        get => _spaceBelow;
        set => _spaceBelow = value;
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
