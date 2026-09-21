using System.Drawing;

namespace LevisEdit.Document;

public interface IStyle
{
    /// <summary>
    /// Gets or sets the unique identifier for this style within this document.
    /// </summary>
    public uint Id { get; set; }
    /// <summary>
    /// Gets or sets a user-defined name for this style.
    /// </summary>
    public string Name { get; set; }
}

public class BaseStyle : IStyle
{
    protected uint m_id = 0;
    protected string font_name;
    protected string m_name;
    protected double font_size;
    protected bool is_bold = false;
    protected bool is_italic = false;
    protected bool is_underline = false;
    protected bool is_strikethrough = false;
    protected bool is_subscript = false;
    protected bool is_superscript = false;
    protected double m_spaceBeneath = 0.5;
    protected Color background_color;
    protected Color text_color;
    public BaseStyle(string name)
    {
        m_name = name;
    }
    public uint Id
    {
        get => m_id;
        set => m_id = value;
    }
    public string Name
    {
        get => m_name;
        set => m_name = value;
    }

    public double FontSize
    {
        get => font_size;
        set
        {
            if (value < 8)
            {
                font_size = 8;
            }
            else
            {
                font_size = value;
            }
        }
    }

    public bool IsBold
    {
        get => is_bold;
        set => is_bold = value;
    }

    public bool IsItalic
    {
        get => is_italic;
        set => is_italic = value;
    }

    public bool IsUnderline
    {
        get => is_underline;
        set => is_underline = value;
    }

    public string FontName
    {
        get => font_name;
        set => font_name = value;
    }
    
    public bool IsSubscript
    {
        get => is_subscript;
        set => is_subscript = value;
    }

    public bool IsSuperscript
    {
        get => is_superscript;
        set => is_superscript = value;
    }

    public bool IsStrikethrough
    {
        get => is_strikethrough;
        set => is_strikethrough = value;
    }

    public Color BackgroundColor
    {
        get => background_color;
        set => background_color = value;
    }

    public Color TextColor
    {
        get => text_color;
        set => text_color = value;
    }

    public double SpaceBeneath
    {
        get => m_spaceBeneath;
        set => m_spaceBeneath = value;
    }

    /// <summary>Alias of <see cref="Name"/></summary>
    public override string ToString() => m_name;
}
