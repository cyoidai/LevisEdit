namespace LevisEdit.Document;

/// <summary>
/// This class represents a word in a Levis document that contains textual
/// and styling information for that text.
/// </summary>
public partial class TextWord : BaseWord
{
    private string m_content;
    private uint m_styleId;

    public TextWord(TextStyle style)
        : this(string.Empty, style)
    {}
    public TextWord(string content, TextStyle style)
    {
        m_content = content;
        m_styleId = style.Id;
    }

    /// <summary>Gets or sets the text content of this word</summary>
    public string Content
    {
        get => m_content;
        set => m_content = value;
    }

    /// <summary>Gets or sets the style used by this word</summary>
    public uint StyleId
    {
        get => m_styleId;
        set => m_styleId = value;
    }

    /// <summary>Alias of <see cref="Content"/></summary>
    public override string ToString() => m_content;
}
